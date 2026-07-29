using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Caixas;

namespace AgilPdv.Application.Interfaces;

public interface ICaixaService
{
    Task<CaixaResponseDto> ObterPorIdAsync(long id);
    Task<CaixaResponseDto?> ObterAbertoPorUsuarioAsync(long usuarioId);
    Task<CaixaResponseDto> AbrirCaixaAsync(long usuarioId, AbrirCaixaDto dto);
    Task<CaixaResponseDto> FecharCaixaAsync(long id, FecharCaixaDto dto);
}