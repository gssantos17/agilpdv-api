using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vouchers;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;

public sealed class VouchersController : ApiController
{
    private readonly IVoucherService _voucherService;

    public VouchersController(IVoucherService voucherService) => _voucherService = voucherService;

    [HttpGet]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<VoucherResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos()
    {
        var vouchers = await _voucherService.ObterTodosAsync();
        return TratarResultado(Result.Success(vouchers), "Vouchers obtidos com sucesso.");
    }

    [HttpGet("{id:long}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<VoucherResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterPorId(long id)
    {
        var voucher = await _voucherService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(voucher));
    }

    [HttpPost]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(typeof(ApiResponse<VoucherResponseDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Criar([FromBody] CriarVoucherDto dto)
    {
        var voucher = await _voucherService.CriarAsync(dto, UsuarioId);
        return TratarCriado(Result.Success(voucher), nameof(ObterPorId), new { id = voucher.Id }, "Voucher cadastrado com sucesso.");
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Administrador")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Atualizar(long id, [FromBody] AtualizarVoucherDto dto)
    {
        await _voucherService.AtualizarAsync(id, dto);
        return NoContent();
    }

    [HttpPost("validar")]
    [ProducesResponseType(typeof(ApiResponse<VoucherAplicacaoResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Validar([FromBody] ValidarVoucherDto dto)
    {
        var aplicacao = await _voucherService.ValidarAsync(dto);
        return TratarResultado(Result.Success(aplicacao), "Voucher válido.");
    }
}
