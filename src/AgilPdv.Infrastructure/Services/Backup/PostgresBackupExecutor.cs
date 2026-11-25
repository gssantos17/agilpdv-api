using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Backups;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace AgilPdv.Infrastructure.Services.Backup;

public sealed class PostgresBackupExecutor : IDatabaseBackupExecutor
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<PostgresBackupExecutor> _logger;

    public PostgresBackupExecutor(
        IConfiguration configuration,
        ILogger<PostgresBackupExecutor> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<Result<BackupManualDto>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var timeoutMinutes = _configuration.GetValue<int?>("AgilPdv:BackupTimeoutMinutes") ?? 30;
        if (timeoutMinutes is < 1 or > 180)
        {
            return Falha("BACKUP_CONFIG_INVALIDA",
                "BackupTimeoutMinutes deve estar entre 1 e 180.", ErrorType.Validation);
        }

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Falha("BACKUP_NAO_CONFIGURADO",
                "A conexão PostgreSQL da API não está configurada.", ErrorType.Unavailable);
        }

        NpgsqlConnectionStringBuilder database;
        try
        {
            database = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException exception)
        {
            _logger.LogError(exception, "A connection string PostgreSQL não pôde ser interpretada para o backup.");
            return Falha("BACKUP_CONFIG_INVALIDA",
                "A configuração de conexão PostgreSQL não é válida.", ErrorType.Validation);
        }

        var databaseName = database.Database ?? string.Empty;
        var databaseUsername = database.Username ?? string.Empty;
        var databaseHost = string.IsNullOrWhiteSpace(database.Host) ? "localhost" : database.Host;
        var databasePassword = database.Password ?? string.Empty;
        var databasePort = database.Port.ToString();
        var databaseSslMode = database.SslMode;
        if (string.IsNullOrWhiteSpace(databaseName) || string.IsNullOrWhiteSpace(databaseUsername))
        {
            return Falha("BACKUP_CONFIG_INVALIDA",
                "A conexão PostgreSQL precisa informar Database e Username.", ErrorType.Validation);
        }

        var postgresBin = _configuration["AgilPdv:BackupPostgresBinPath"];
        if (string.IsNullOrWhiteSpace(postgresBin))
        {
            postgresBin = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "PostgreSQL", "bin");
        }

        var backupDirectory = _configuration["AgilPdv:BackupDirectory"];
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            backupDirectory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "backups"));
        }

        if (!Path.IsPathFullyQualified(postgresBin) || !Path.IsPathFullyQualified(backupDirectory))
        {
            return Falha("BACKUP_CONFIG_INVALIDA",
                "BackupPostgresBinPath e BackupDirectory devem ser caminhos absolutos.", ErrorType.Validation);
        }

        postgresBin = Path.GetFullPath(postgresBin);
        backupDirectory = Path.GetFullPath(backupDirectory);
        var pgDumpPath = Path.Combine(postgresBin, "pg_dump.exe");
        var pgRestorePath = Path.Combine(postgresBin, "pg_restore.exe");
        if (!File.Exists(pgDumpPath) || !File.Exists(pgRestorePath))
        {
            return Falha("BACKUP_FERRAMENTAS_NAO_ENCONTRADAS",
                "Não foram encontrados pg_dump.exe e pg_restore.exe no diretório configurado.",
                ErrorType.Unavailable);
        }

        try
        {
            Directory.CreateDirectory(backupDirectory);
        }
        catch (IOException exception)
        {
            _logger.LogError(exception, "Não foi possível preparar o diretório de backup.");
            return Falha("BACKUP_DIRETORIO_INDISPONIVEL",
                "Não foi possível acessar o diretório de backup. Confira as permissões configuradas.",
                ErrorType.Unavailable);
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogError(exception, "Não foi possível preparar o diretório de backup.");
            return Falha("BACKUP_DIRETORIO_INDISPONIVEL",
                "Não foi possível acessar o diretório de backup. Confira as permissões configuradas.",
                ErrorType.Unavailable);
        }

        var lockPath = Path.Combine(backupDirectory, "backup-running.lock");
        FileStream backupLock;
        try
        {
            backupLock = new FileStream(
                lockPath,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException)
        {
            return Falha("BACKUP_EM_EXECUCAO",
                "Já existe um backup do Ágil PDV em execução. Aguarde a conclusão.", ErrorType.Conflict);
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogError(exception, "Não foi possível criar o bloqueio do backup.");
            return Falha("BACKUP_DIRETORIO_INDISPONIVEL",
                "Não foi possível acessar o diretório de backup. Confira as permissões configuradas.",
                ErrorType.Unavailable);
        }

        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        var partialPath = Path.Combine(backupDirectory, $"AgilPdv_{timestamp}.dump.partial");
        var finalPath = Path.Combine(backupDirectory, $"AgilPdv_{timestamp}.dump");
        var timeout = TimeSpan.FromMinutes(timeoutMinutes);

        try
        {
            var dumpArguments = new[]
            {
                "--format=custom",
                "--no-owner",
                "--no-acl",
                "--host", databaseHost,
                "--port", databasePort,
                "--username", databaseUsername,
                "--dbname", databaseName,
                "--file", partialPath
            };

            await RunPostgresToolAsync(
                pgDumpPath, dumpArguments, databasePassword, databaseSslMode,
                timeout, cancellationToken);

            if (!File.Exists(partialPath) || new FileInfo(partialPath).Length == 0)
            {
                throw new InvalidDataException("pg_dump não produziu um arquivo válido.");
            }

            await RunPostgresToolAsync(
                pgRestorePath, new[] { "--list", partialPath }, databasePassword, databaseSslMode,
                timeout, cancellationToken);

            File.Move(partialPath, finalPath);
            AppendBackupLog(backupDirectory, $"Backup manual criado pela API: {Path.GetFileName(finalPath)}");

            return Result.Success(new BackupManualDto(
                Path.GetFileName(finalPath),
                backupDirectory,
                DateTimeOffset.Now));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TimeoutException exception)
        {
            _logger.LogError(exception, "O backup PostgreSQL excedeu o limite de {TimeoutMinutes} minutos.", timeoutMinutes);
            AppendBackupLog(backupDirectory, $"FALHA: limite de {timeoutMinutes} minutos excedido.");
            return Falha("BACKUP_TEMPO_LIMITE",
                $"O backup excedeu o limite de {timeoutMinutes} minutos. Confira C:\\Caddy\\backups\\backup.log.",
                ErrorType.Timeout);
        }
        catch (PostgresToolException exception)
        {
            _logger.LogError("A ferramenta PostgreSQL terminou com código {ExitCode}: {Details}",
                exception.ExitCode, SanitizarDetalhe(exception.StandardError, databasePassword));
            AppendBackupLog(backupDirectory, $"FALHA: ferramenta PostgreSQL terminou com código {exception.ExitCode}.");
            return Falha("BACKUP_FALHOU",
                "O PostgreSQL não conseguiu gerar ou validar o dump. Confira a conexão e os logs da API.",
                ErrorType.Failure);
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or InvalidDataException or Win32Exception)
        {
            _logger.LogError(exception, "Falha ao criar ou salvar o backup PostgreSQL.");
            AppendBackupLog(backupDirectory, $"FALHA: {exception.GetType().Name} ao criar o backup manual pela API.");
            return Falha("BACKUP_FALHOU",
                "Não foi possível concluir o backup. Confira as permissões e C:\\Caddy\\backups\\backup.log.",
                ErrorType.Failure);
        }
        finally
        {
            TryDelete(partialPath);
            backupLock.Dispose();
        }
    }

    private static async Task RunPostgresToolAsync(
        string executable,
        string[] arguments,
        string password,
        SslMode sslMode,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        if (string.IsNullOrEmpty(password))
        {
            startInfo.Environment.Remove("PGPASSWORD");
        }
        else
        {
            startInfo.Environment["PGPASSWORD"] = password;
        }

        startInfo.Environment["PGSSLMODE"] = ToLibpqSslMode(sslMode);

        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("Não foi possível iniciar a ferramenta PostgreSQL.");
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }

                await process.WaitForExitAsync(CancellationToken.None);
            }

            await Task.WhenAll(outputTask, errorTask);
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new TimeoutException("A ferramenta PostgreSQL excedeu o limite de tempo configurado.");
        }

        await Task.WhenAll(outputTask, errorTask);
        var standardError = await errorTask;
        if (process.ExitCode != 0)
        {
            throw new PostgresToolException(process.ExitCode, standardError);
        }
    }

    private static string ToLibpqSslMode(SslMode sslMode) => sslMode.ToString() switch
    {
        "VerifyCA" => "verify-ca",
        "VerifyFull" => "verify-full",
        var value => value.ToLowerInvariant()
    };

    private static string SanitizarDetalhe(string detail, string password) =>
        string.IsNullOrEmpty(password) ? detail : detail.Replace(password, "[REDACTED]", StringComparison.Ordinal);

    private void AppendBackupLog(string directory, string message)
    {
        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}";
            File.AppendAllText(Path.Combine(directory, "backup.log"), line);
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "Não foi possível atualizar o log local do backup.");
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(exception, "Não foi possível atualizar o log local do backup.");
        }
    }

    private void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "Não foi possível remover o arquivo temporário de backup {Path}.", path);
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(exception, "Não foi possível remover o arquivo temporário de backup {Path}.", path);
        }
    }

    private static Result<BackupManualDto> Falha(string code, string description, ErrorType type) =>
        Result.Failure<BackupManualDto>(new Error(code, description, type));

    private sealed class PostgresToolException : Exception
    {
        public PostgresToolException(int exitCode, string standardError)
        {
            ExitCode = exitCode;
            StandardError = standardError;
        }

        public int ExitCode { get; }
        public string StandardError { get; }
    }
}
