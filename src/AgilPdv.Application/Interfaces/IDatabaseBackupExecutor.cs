using System.Threading;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Backups;
using AgilPdv.Platform.Abstractions.Results;

namespace AgilPdv.Application.Interfaces;

public interface IDatabaseBackupExecutor
{
    Task<Result<BackupManualDto>> ExecutarAsync(CancellationToken cancellationToken = default);
}
