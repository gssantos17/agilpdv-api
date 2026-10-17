using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Api.Controllers;
using AgilPdv.Application.DTOs.Fornecedores;
using AgilPdv.Application.Interfaces;
using AgilPdv.Platform.Abstractions.Errors;
using AgilPdv.Platform.Abstractions.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AgilPdv.Api.Controllers;




[ApiController]
[Authorize(Roles = "Administrador")]
[Route("api/v1/[controller]")]
public class FornecedoresController : ApiController
{
    private readonly IFornecedorService _fornecedorService;

    public FornecedoresController(IFornecedorService fornecedorService)
    {
        _fornecedorService = fornecedorService;
    }




    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<FornecedorResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterTodos()
    {
        var fornecedores = await _fornecedorService.ObterTodosAsync();
        return TratarResultado(Result.Success(fornecedores), "Fornecedores obtidos com sucesso.");
    }





    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(ApiResponse<FornecedorResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId([FromRoute] long id)
    {
        var fornecedor = await _fornecedorService.ObterPorIdAsync(id);
        return TratarResultado(Result.Success(fornecedor), "Fornecedor obtido com sucesso.");
    }





    [HttpGet("cnpj/{cnpj}")]
    [ProducesResponseType(typeof(ApiResponse<FornecedorResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorCnpj([FromRoute] string cnpj)
    {
        var fornecedor = await _fornecedorService.ObterPorCnpjAsync(cnpj);
        return TratarResultado(Result.Success(fornecedor), "Fornecedor obtido com sucesso.");
    }






    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<FornecedorResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar([FromBody] CriarFornecedorDto dto)
    {
        var fornecedorCriado = await _fornecedorService.CriarAsync(dto);

        return TratarCriado(
            Result.Success(fornecedorCriado),
            nameof(ObterPorId),
            new { id = fornecedorCriado.Id },
            "Fornecedor cadastrado com sucesso."
        );
    }






    [HttpPut("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar([FromRoute] long id, [FromBody] AtualizarFornecedorDto dto)
    {
        await _fornecedorService.AtualizarAsync(id, dto);
        return NoContent();
    }
}
