using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Projections;

namespace AgilPdv.Domain.Interfaces;

public interface ICaixaRepository
{
    Task<Caixa?> ObterPorIdAsync(long id);
    Task<Caixa?> ObterAbertoPorUsuarioAsync(long usuarioId);
    Task<long> AbrirAsync(Caixa caixa);
    Task FecharAsync(Caixa caixa);
    Task<long> AdicionarMovimentacaoAsync(MovimentacaoCaixa movimentacao);
    Task<IEnumerable<MovimentacaoCaixa>> ObterMovimentacoesPorCaixaIdAsync(long caixaId);
    Task<ResumoFechamentoCaixa?> ObterResumoFechamentoAsync(long caixaId);
}
