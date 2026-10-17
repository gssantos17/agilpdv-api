using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.RegrasPrecoPagamento;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Application.Interfaces;

public interface IRegraPrecoPagamentoService
{
    Task<IReadOnlyList<RegraPrecoPagamentoResponseDto>> ObterTodosAsync();
    Task<IReadOnlyList<RegraPrecoPagamentoResponseDto>> ObterAtivosAsync();
    Task<RegraPrecoPagamentoResponseDto> ObterPorIdAsync(long id);
    Task<RegraPrecoPagamentoResponseDto> CriarAsync(CriarRegraPrecoPagamentoDto dto, long usuarioId);
    Task AtualizarAsync(long id, AtualizarRegraPrecoPagamentoDto dto);
    Task<decimal> AplicarAcrescimosAsync(IEnumerable<PagamentoVenda> pagamentos);
}
