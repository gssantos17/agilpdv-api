#requires -Version 5.1

[CmdletBinding()]
param(
    [ValidateSet('Menu', 'Backup', 'Restore', 'InstallSchedule')]
    [string]$Action = 'Menu',
    [string]$BackupPath
)

$ErrorActionPreference = 'Stop'
$deploymentRoot = $PSScriptRoot
$settingsPath = Join-Path $deploymentRoot 'AgilPdv.settings.json'
$script:BackupLogDirectory = Join-Path $deploymentRoot 'backups'

function Write-BackupLog {
    param([Parameter(Mandatory = $true)][string]$Message)

    try {
        New-Item -ItemType Directory -Path $script:BackupLogDirectory -Force | Out-Null
        $line = '{0} {1}{2}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message, [Environment]::NewLine
        [IO.File]::AppendAllText((Join-Path $script:BackupLogDirectory 'backup.log'), $line)
    }
    catch [IO.IOException] {
        Write-Warning "Não foi possível registrar backup.log: $($_.Exception.Message)"
    }
    catch [UnauthorizedAccessException] {
        Write-Warning "Não foi possível registrar backup.log: $($_.Exception.Message)"
    }
}

function Get-ConnectionValue {
    param(
        [Parameter(Mandatory = $true)][System.Data.Common.DbConnectionStringBuilder]$Builder,
        [Parameter(Mandatory = $true)][string[]]$Names,
        [string]$DefaultValue = ''
    )

    foreach ($name in $Names) {
        if ($Builder.ContainsKey($name)) {
            return [string]$Builder[$name]
        }
    }

    return $DefaultValue
}

function Get-BackupConfiguration {
    if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf)) {
        throw "Configuração não encontrada: $settingsPath"
    }

    $settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json
    if ([string]::IsNullOrWhiteSpace([string]$settings.ConnectionString)) {
        throw "ConnectionString não está configurada em $settingsPath."
    }

    $builder = New-Object System.Data.Common.DbConnectionStringBuilder
    $builder.ConnectionString = [string]$settings.ConnectionString
    $database = [PSCustomObject]@{
        Host = Get-ConnectionValue -Builder $builder -Names @('Host', 'Server') -DefaultValue 'localhost'
        Port = Get-ConnectionValue -Builder $builder -Names @('Port') -DefaultValue '5432'
        Name = Get-ConnectionValue -Builder $builder -Names @('Database', 'Initial Catalog')
        Username = Get-ConnectionValue -Builder $builder -Names @('Username', 'User ID', 'User')
        Password = Get-ConnectionValue -Builder $builder -Names @('Password')
        SslMode = Get-ConnectionValue -Builder $builder -Names @('SSL Mode') -DefaultValue 'Prefer'
    }

    if ([string]::IsNullOrWhiteSpace($database.Name) -or
        [string]::IsNullOrWhiteSpace($database.Username)) {
        throw 'ConnectionString precisa informar Database e Username.'
    }

    $postgresBin = [string]$settings.BackupPostgresBinPath
    if ([string]::IsNullOrWhiteSpace($postgresBin)) {
        $postgresBin = Join-Path $deploymentRoot 'PostgreSQL\bin'
    }

    $backupDirectory = [string]$settings.BackupDirectory
    if ([string]::IsNullOrWhiteSpace($backupDirectory)) {
        $backupDirectory = Join-Path $deploymentRoot 'backups'
    }
    elseif (-not [IO.Path]::IsPathRooted($backupDirectory)) {
        $backupDirectory = Join-Path $deploymentRoot $backupDirectory
    }

    $script:BackupLogDirectory = [IO.Path]::GetFullPath($backupDirectory)
    $database | Add-Member -NotePropertyName PostgresBin -NotePropertyValue ([IO.Path]::GetFullPath($postgresBin))
    $database | Add-Member -NotePropertyName BackupDirectory -NotePropertyValue ([IO.Path]::GetFullPath($backupDirectory))
    $database | Add-Member -NotePropertyName SslModeLibpq -NotePropertyValue (ConvertTo-LibpqSslMode $database.SslMode)
    return $database
}

function ConvertTo-LibpqSslMode {
    param([string]$SslMode)

    switch ($SslMode.Replace(' ', '').ToLowerInvariant()) {
        'verifyca' { return 'verify-ca' }
        'verifyfull' { return 'verify-full' }
        default { return $SslMode.Replace(' ', '').ToLowerInvariant() }
    }
}

function Invoke-PostgresTool {
    param(
        [Parameter(Mandatory = $true)][string]$Executable,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)]$Database
    )

    if (-not (Test-Path -LiteralPath $Executable -PathType Leaf)) {
        throw "Ferramenta PostgreSQL não encontrada: $Executable"
    }

    $oldPassword = [Environment]::GetEnvironmentVariable('PGPASSWORD', 'Process')
    $oldSslMode = [Environment]::GetEnvironmentVariable('PGSSLMODE', 'Process')
    try {
        [Environment]::SetEnvironmentVariable('PGPASSWORD', $Database.Password, 'Process')
        [Environment]::SetEnvironmentVariable('PGSSLMODE', $Database.SslModeLibpq, 'Process')
        $output = & $Executable @Arguments 2>&1
        $exitCode = $LASTEXITCODE
        if ($exitCode -ne 0) {
            $details = (($output | Select-Object -Last 8) -join ' ').Trim()
            if (-not [string]::IsNullOrEmpty($Database.Password)) {
                $details = $details.Replace($Database.Password, '[REDACTED]')
            }
            Write-BackupLog "Ferramenta PostgreSQL falhou com código $exitCode."
            throw "A ferramenta PostgreSQL falhou (código $exitCode). $details"
        }
    }
    finally {
        [Environment]::SetEnvironmentVariable('PGPASSWORD', $oldPassword, 'Process')
        [Environment]::SetEnvironmentVariable('PGSSLMODE', $oldSslMode, 'Process')
    }
}

function Open-BackupLock {
    param([Parameter(Mandatory = $true)][string]$BackupDirectory)

    New-Item -ItemType Directory -Path $BackupDirectory -Force | Out-Null
    $lockPath = Join-Path $BackupDirectory 'backup-running.lock'
    try {
        return [IO.File]::Open(
            $lockPath,
            [IO.FileMode]::OpenOrCreate,
            [IO.FileAccess]::ReadWrite,
            [IO.FileShare]::None)
    }
    catch [IO.IOException] {
        throw 'Já existe um backup ou uma restauração em execução.'
    }
}

function Invoke-DatabaseBackup {
    $database = Get-BackupConfiguration
    $lock = Open-BackupLock -BackupDirectory $database.BackupDirectory
    $timestamp = Get-Date -Format 'yyyyMMdd_HHmmss_fff'
    $partialPath = Join-Path $database.BackupDirectory "AgilPdv_$timestamp.dump.partial"
    $finalPath = Join-Path $database.BackupDirectory "AgilPdv_$timestamp.dump"

    try {
        $pgDump = Join-Path $database.PostgresBin 'pg_dump.exe'
        $pgRestore = Join-Path $database.PostgresBin 'pg_restore.exe'
        $arguments = @(
            '--format=custom', '--no-owner', '--no-acl',
            '--host', $database.Host, '--port', $database.Port,
            '--username', $database.Username, '--dbname', $database.Name,
            '--file', $partialPath
        )
        Invoke-PostgresTool -Executable $pgDump -Arguments $arguments -Database $database

        if (-not (Test-Path -LiteralPath $partialPath -PathType Leaf) -or
            (Get-Item -LiteralPath $partialPath).Length -eq 0) {
            throw 'pg_dump não produziu um arquivo válido.'
        }

        Invoke-PostgresTool -Executable $pgRestore -Arguments @('--list', $partialPath) -Database $database
        [IO.File]::Move($partialPath, $finalPath)
        Write-BackupLog "Backup criado: $([IO.Path]::GetFileName($finalPath))"
        Write-Host "Backup criado: $finalPath"
    }
    finally {
        if (Test-Path -LiteralPath $partialPath -PathType Leaf) {
            Remove-Item -LiteralPath $partialPath -Force
        }
        $lock.Dispose()
    }
}

function Invoke-DatabaseRestore {
    param([string]$Path)

    $database = Get-BackupConfiguration
    if ([string]::IsNullOrWhiteSpace($Path)) {
        $Path = Read-Host 'Caminho completo do arquivo .dump'
    }
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "Arquivo não encontrado: $Path"
    }

    $Path = (Get-Item -LiteralPath $Path).FullName
    if ([IO.Path]::GetExtension($Path) -ne '.dump') {
        throw 'Selecione um arquivo .dump criado pelo utilitário de backup.'
    }

    $lock = Open-BackupLock -BackupDirectory $database.BackupDirectory
    try {
        $pgRestore = Join-Path $database.PostgresBin 'pg_restore.exe'
        Invoke-PostgresTool -Executable $pgRestore -Arguments @('--list', $Path) -Database $database

        $confirmation = Read-Host "A restauração substitui objetos no banco '$($database.Name)'. Digite RESTAURAR $($database.Name) para confirmar"
        if ($confirmation -cne "RESTAURAR $($database.Name)") {
            Write-Host 'Restauração cancelada.'
            return
        }

        $arguments = @(
            '--exit-on-error', '--clean', '--if-exists', '--no-owner', '--no-acl',
            '--host', $database.Host, '--port', $database.Port,
            '--username', $database.Username, '--dbname', $database.Name,
            $Path
        )
        Invoke-PostgresTool -Executable $pgRestore -Arguments $arguments -Database $database
        Write-BackupLog "Restauração concluída no banco $($database.Name) a partir de $([IO.Path]::GetFileName($Path))."
        Write-Host 'Restauração concluída.'
    }
    finally {
        $lock.Dispose()
    }
}

function Install-BackupSchedule {
    $taskAction = New-ScheduledTaskAction `
        -Execute 'powershell.exe' `
        -Argument "-NoLogo -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Action Backup"
    $taskTrigger = New-ScheduledTaskTrigger -Daily -At '23:00'
    $taskPrincipal = New-ScheduledTaskPrincipal `
        -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) `
        -LogonType Interactive `
        -RunLevel Limited

    Register-ScheduledTask `
        -TaskName 'AgilPdv-Database-Backup' `
        -Action $taskAction `
        -Trigger $taskTrigger `
        -Principal $taskPrincipal `
        -Force | Out-Null

    Write-Host 'Backup diário agendado para 23:00 na conta Windows atual.'
}

function Show-BackupMenu {
    do {
        Write-Host ''
        Write-Host 'Backup do Ágil PDV'
        Write-Host 'Aviso: os arquivos .dump não são criptografados; proteja a pasta e as cópias externas.'
        Write-Host '1. Criar backup'
        Write-Host '2. Restaurar backup'
        Write-Host '3. Agendar backup diário (23:00)'
        Write-Host '4. Abrir pasta de backups'
        Write-Host '5. Sair'
        $choice = Read-Host 'Escolha'

        try {
            switch ($choice) {
                '1' { Invoke-DatabaseBackup }
                '2' { Invoke-DatabaseRestore }
                '3' { Install-BackupSchedule }
                '4' {
                    $database = Get-BackupConfiguration
                    New-Item -ItemType Directory -Path $database.BackupDirectory -Force | Out-Null
                    Start-Process explorer.exe -ArgumentList "`"$($database.BackupDirectory)`""
                }
                '5' { return }
                default { Write-Host 'Opção inválida.' }
            }
        }
        catch {
            Write-BackupLog "FALHA: $($_.Exception.Message)"
            Write-Error $_.Exception.Message
        }
    } while ($true)
}

switch ($Action) {
    'Menu' { Show-BackupMenu }
    'Backup' { Invoke-DatabaseBackup }
    'Restore' { Invoke-DatabaseRestore -Path $BackupPath }
    'InstallSchedule' { Install-BackupSchedule }
}
