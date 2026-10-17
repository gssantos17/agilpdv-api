using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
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

/// <summary>
/// Executa o dump usando as ferramentas oficiais do PostgreSQL e cifra o artefato
/// diretamente na API, no formato compatível com Backup-AgilPdv.ps1.
/// </summary>
public sealed class PostgresBackupExecutor : IDatabaseBackupExecutor
{
    private static readonly byte[] HeaderMagic = Encoding.ASCII.GetBytes("AGILPDV1");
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

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var stateDirectory = Path.Combine(localAppData, "AgilPdv", "BackupState");
        var keyPath = Path.Combine(stateDirectory, "backup-key.dpapi");
        if (!File.Exists(keyPath))
        {
            return Falha("BACKUP_CHAVE_NAO_INICIALIZADA",
                "A chave DPAPI ainda não foi inicializada para a conta Windows que executa a API. Consulte C:\\Caddy\\README.md.",
                ErrorType.Unavailable);
        }

        var stagingDirectory = Path.Combine(localAppData, "AgilPdv", "BackupStaging");
        try
        {
            Directory.CreateDirectory(backupDirectory);
            Directory.CreateDirectory(stagingDirectory);
            Directory.CreateDirectory(stateDirectory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Não foi possível preparar os diretórios do backup.");
            return Falha("BACKUP_DIRETORIO_INDISPONIVEL",
                "Não foi possível acessar os diretórios de backup. Confira as permissões configuradas.",
                ErrorType.Unavailable);
        }

        var lockPath = Path.Combine(stateDirectory, "backup-running.lock");
        FileStream backupLock;
        try
        {
            backupLock = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return Falha("BACKUP_EM_EXECUCAO",
                "Já existe um backup do Ágil PDV em execução. Aguarde a conclusão.", ErrorType.Conflict);
        }

        byte[]? keyMaterial = null;
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        var dumpPath = Path.Combine(stagingDirectory, $"AgilPdv_{timestamp}.dump");
        var encryptedPartialPath = Path.Combine(stagingDirectory, $"AgilPdv_{timestamp}.pgdump.aes.partial");
        var finalBackupPath = Path.Combine(backupDirectory, $"AgilPdv_{timestamp}.pgdump.aes");
        var timeout = TimeSpan.FromMinutes(timeoutMinutes);

        try
        {
            keyMaterial = UnprotectKey(keyPath);
            var dumpArguments = new[]
            {
                "--format=custom",
                "--no-owner",
                "--no-acl",
                "--host", databaseHost,
                "--port", databasePort,
                "--username", databaseUsername,
                "--dbname", databaseName,
                "--file", dumpPath
            };

            await RunPostgresToolAsync(
                pgDumpPath, dumpArguments, databasePassword, databaseSslMode,
                timeout, cancellationToken: CancellationToken.None);

            if (!File.Exists(dumpPath) || new FileInfo(dumpPath).Length == 0)
            {
                throw new InvalidDataException("pg_dump não produziu um arquivo válido.");
            }

            await RunPostgresToolAsync(
                pgRestorePath, new[] { "--list", dumpPath }, databasePassword, databaseSslMode,
                timeout, cancellationToken: CancellationToken.None);

            EncryptDump(dumpPath, encryptedPartialPath, keyMaterial);
            if (!File.Exists(encryptedPartialPath) || new FileInfo(encryptedPartialPath).Length <= 56)
            {
                throw new InvalidDataException("O arquivo criptografado gerado é inválido ou está vazio.");
            }

            File.Move(encryptedPartialPath, finalBackupPath);
            AppendBackupLog(backupDirectory, $"Backup manual criado pela API: {Path.GetFileName(finalBackupPath)}");

            return Result.Success(new BackupManualDto(
                Path.GetFileName(finalBackupPath),
                backupDirectory,
                DateTimeOffset.Now));
        }
        catch (TimeoutException exception)
        {
            _logger.LogError(exception, "O backup PostgreSQL excedeu o limite de {TimeoutMinutes} minutos.", timeoutMinutes);
            AppendBackupLog(backupDirectory, $"FALHA: limite de {timeoutMinutes} minutos excedido.");
            return Falha("BACKUP_TEMPO_LIMITE",
                $"O backup excedeu o limite de {timeoutMinutes} minutos. Confira C:\\Caddy\\backups\\backup.log.",
                ErrorType.Timeout);
        }
        catch (CryptographicException exception)
        {
            _logger.LogError(exception, "Não foi possível abrir a chave DPAPI do backup para a conta atual.");
            AppendBackupLog(backupDirectory, "FALHA: não foi possível abrir a chave DPAPI para a conta da API.");
            return Falha("BACKUP_CHAVE_INDISPONIVEL",
                "A chave DPAPI não pode ser aberta pela conta Windows da API. Inicialize-a usando essa mesma conta.",
                ErrorType.Unavailable);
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
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _logger.LogError(exception, "Falha ao criar ou salvar o backup PostgreSQL.");
            AppendBackupLog(backupDirectory, $"FALHA: {exception.GetType().Name} ao criar o backup manual pela API.");
            return Falha("BACKUP_FALHOU",
                "Não foi possível concluir o backup. Confira as permissões e C:\\Caddy\\backups\\backup.log.",
                ErrorType.Failure);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Falha inesperada durante o backup manual PostgreSQL.");
            AppendBackupLog(backupDirectory, $"FALHA: erro inesperado ({exception.GetType().Name}) no backup manual pela API.");
            return Falha("BACKUP_FALHOU",
                "Não foi possível concluir o backup. Confira os logs da API e C:\\Caddy\\backups\\backup.log.",
                ErrorType.Failure);
        }
        finally
        {
            if (keyMaterial is not null)
            {
                CryptographicOperations.ZeroMemory(keyMaterial);
            }

            TryDelete(dumpPath);
            TryDelete(encryptedPartialPath);
            backupLock.Dispose();
        }
    }

    private static byte[] UnprotectKey(string keyPath)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("A proteção DPAPI do backup está disponível apenas no Windows.");
        }

        var protectedBytes = File.ReadAllBytes(keyPath);
        var key = ProtectedData.Unprotect(protectedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        if (key.Length == 64)
        {
            CryptographicOperations.ZeroMemory(protectedBytes);
            return key;
        }

        CryptographicOperations.ZeroMemory(protectedBytes);
        CryptographicOperations.ZeroMemory(key);
        throw new CryptographicException("A chave de criptografia local tem tamanho inválido.");
    }

    private static void EncryptDump(string sourcePath, string destinationPath, byte[] keyMaterial)
    {
        var encryptionKey = keyMaterial.AsSpan(0, 32).ToArray();
        using var aes = Aes.Create();
        aes.KeySize = 256;
        aes.BlockSize = 128;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        try
        {
            aes.Key = encryptionKey;
            aes.GenerateIV();

            using var output = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            output.Write(HeaderMagic);
            output.Write(aes.IV);
            using var encryptor = aes.CreateEncryptor();
            using var cryptoStream = new CryptoStream(output, encryptor, CryptoStreamMode.Write, leaveOpen: true);
            using var input = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            input.CopyTo(cryptoStream);
            cryptoStream.FlushFinalBlock();
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encryptionKey);
        }

        var authenticationKey = keyMaterial.AsSpan(32, 32).ToArray();
        try
        {
            using var hmac = new HMACSHA256(authenticationKey);
            byte[] tag;
            using (var encrypted = new FileStream(destinationPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                tag = hmac.ComputeHash(encrypted);
            }

            try
            {
                using var append = new FileStream(destinationPath, FileMode.Append, FileAccess.Write, FileShare.None);
                append.Write(tag);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(tag);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(authenticationKey);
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

        var outputTask = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null);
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
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                await process.WaitForExitAsync(CancellationToken.None);
            }

            await outputTask;
            await errorTask;
            throw new TimeoutException("A ferramenta PostgreSQL excedeu o limite de tempo configurado.");
        }

        await outputTask;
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

    private static void AppendBackupLog(string directory, string message)
    {
        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}";
            File.AppendAllText(Path.Combine(directory, "backup.log"), line, Encoding.UTF8);
        }
        catch
        {
            // Falha ao gravar o log local não deve mascarar o resultado do backup.
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Os arquivos temporários ficam em BackupStaging para inspeção/limpeza posterior.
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
