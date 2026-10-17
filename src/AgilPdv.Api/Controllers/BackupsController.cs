using AgilPdv.Application.DTOs.Backups;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

[Route("api/v1/backups")]
public sealed class BackupsController : ApiController
{
    private readonly IBackupService _backupService;

    public BackupsController(IBackupService backupService)
    {
        _backupService = backupService;
    }

    [HttpPost("manual")]
    [ProducesResponseType(typeof(ApiResponse<BackupManualDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> CriarManual()
    {
        var resultado = await _backupService.CriarManualAsync();
        return TratarResultado(resultado, "Backup manual concluído com sucesso.");
    }
}
