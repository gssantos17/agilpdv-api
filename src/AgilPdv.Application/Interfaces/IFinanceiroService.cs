using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

public interface IFinanceiroService
{
    // Contas a Receber
    Task<ContaReceberResponseDto> CriarContaReceberAsync(CriarContaReceberDto dto, long? usuarioId = null);
    Task<ContaReceberResponseDto> ObterContaReceberPorIdAsync(long id);
    Task<ListaPaginada<ContaReceberResponseDto>> ObterContasReceberAsync(FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaReceberResponseDto>> ObterContasReceberPorClienteAsync(long clienteId);
    Task<ContaReceberResponseDto> RegistrarPagamentoContaReceberAsync(long id, RegistrarPagamentoContaReceberDto dto, long? usuarioId = null);
    Task<IEnumerable<MovimentacaoFinanceiraResponseDto>> ObterHistoricoContaReceberAsync(long contaId);

    // Contas a Pagar
    Task<ContaPagarResponseDto> CriarContaPagarAsync(CriarContaPagarDto dto, long? usuarioId = null);
    Task<ContaPagarResponseDto> ObterContaPagarPorIdAsync(long id);
    Task<ListaPaginada<ContaPagarResponseDto>> ObterContasPagarAsync(FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaPagarResponseDto>> ObterContasPagarPendentesAsync();
    Task<ContaPagarResponseDto> BaixarContaPagarAsync(long id, BaixarContaPagarDto dto, long? usuarioId = null);
    Task<IEnumerable<MovimentacaoFinanceiraResponseDto>> ObterHistoricoContaPagarAsync(long contaId);
}