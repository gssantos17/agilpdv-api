using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

public interface IContasReceberService
{
    Task<ContaReceberResponseDto> CriarContaReceberAsync(
        CriarContaReceberDto dto,
        long? usuarioId = null);
    Task<ContaReceberResponseDto> ObterContaReceberPorIdAsync(long id);
    Task<ListaPaginada<ContaReceberResponseDto>> ObterContasReceberAsync(
        FinanceiroQueryParams queryParams);
    Task<IEnumerable<ContaReceberResponseDto>> ObterContasReceberPorClienteAsync(
        long clienteId);
    Task<ContaReceberResponseDto> RegistrarPagamentoContaReceberAsync(
        long id,
        RegistrarPagamentoContaReceberDto dto,
        long? usuarioId = null);
    Task<IEnumerable<MovimentacaoFinanceiraResponseDto>> ObterHistoricoContaReceberAsync(
        long contaId);
}
