using System.Threading;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Backups;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;

namespace AgilPdv.Application.Services;

public sealed class BackupService : IBackupService
{
    private static readonly SemaphoreSlim ExecucaoManual = new(1, 1);
    private readonly IDatabaseBackupExecutor _backupExecutor;

    public BackupService(IDatabaseBackupExecutor backupExecutor)
    {
        _backupExecutor = backupExecutor;
    }

    public async Task<Result<BackupManualDto>> CriarManualAsync(
        CancellationToken cancellationToken = default)
    {
        if (!await ExecucaoManual.WaitAsync(0, cancellationToken))
        {
            return Result.Failure<BackupManualDto>(new Error(
                "BACKUP_EM_EXECUCAO",
                "Já existe um backup manual em execução. Aguarde a conclusão.",
                ErrorType.Conflict));
        }

        try
        {
            return await _backupExecutor.ExecutarAsync(cancellationToken);
        }
        finally
        {
            ExecucaoManual.Release();
        }
    }
}
