using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Caixas;

namespace AgilPdv.Application.Interfaces;

public interface ICaixaService
{
    Task<CaixaResponseDto> ObterPorIdAsync(long id);
    Task<CaixaResponseDto?> ObterAbertoPorUsuarioAsync(long usuarioId);
    Task<CaixaResponseDto> AbrirCaixaAsync(long usuarioId, AbrirCaixaDto dto);
    Task<CaixaResponseDto> FecharCaixaAsync(long id, FecharCaixaDto dto);
    Task<MovimentacaoCaixaResponseDto> AdicionarMovimentacaoAsync(long caixaId, long usuarioId, MovimentarCaixaDto dto);
    Task<IEnumerable<MovimentacaoCaixaResponseDto>> ObterMovimentacoesPorCaixaIdAsync(long caixaId);
    Task<ResumoFechamentoCaixaResponseDto> ObterResumoFechamentoAsync(long usuarioId);
}
