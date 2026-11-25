using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

public interface IContasPagarService
{
    Task<ContaPagarResponseDto> CriarContaPagarAsync(
        CriarContaPagarDto dto,
        long? usuarioId = null);
    Task<ContaPagarResponseDto> ObterContaPagarPorIdAsync(long id);
    Task<ListaPaginada<ContaPagarResponseDto>> ObterContasPagarAsync(
        FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaPagarResponseDto>> ObterContasPagarPendentesAsync();
    Task<ContaPagarResponseDto> BaixarContaPagarAsync(
        long id,
        BaixarContaPagarDto dto,
        long? usuarioId = null);
    Task<IEnumerable<MovimentacaoFinanceiraResponseDto>> ObterHistoricoContaPagarAsync(
        long contaId);
}
