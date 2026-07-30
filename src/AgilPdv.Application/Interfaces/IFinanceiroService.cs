using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;

namespace AgilPdv.Application.Interfaces;

public interface IFinanceiroService
{
    // Contas a Receber
    Task<ContaReceberResponseDto> CriarContaReceberAsync(CriarContaReceberDto dto);
    Task<ContaReceberResponseDto> ObterContaReceberPorIdAsync(long id);
    Task<IEnumerable<ContaReceberResponseDto>> ObterContasReceberPorClienteAsync(long clienteId);
    Task<ContaReceberResponseDto> RegistrarPagamentoContaReceberAsync(long id, RegistrarPagamentoContaReceberDto dto);

    // Contas a Pagar
    Task<ContaPagarResponseDto> CriarContaPagarAsync(CriarContaPagarDto dto);
    Task<ContaPagarResponseDto> ObterContaPagarPorIdAsync(long id);
    Task<IEnumerable<ContaPagarResponseDto>> ObterContasPagarPendentesAsync();
    Task<ContaPagarResponseDto> BaixarContaPagarAsync(long id, BaixarContaPagarDto dto);
}