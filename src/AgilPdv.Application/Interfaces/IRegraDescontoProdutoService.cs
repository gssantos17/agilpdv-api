using AgilPdv.Application.DTOs.RegrasDescontoProduto;

namespace AgilPdv.Application.Interfaces;

public interface IRegraDescontoProdutoService
{
    Task<IReadOnlyList<RegraDescontoProdutoResponseDto>> ObterTodosAsync();
    Task<IReadOnlyList<RegraDescontoProdutoResponseDto>> ObterAtivosAsync();
    Task<RegraDescontoProdutoResponseDto> CriarAsync(SalvarRegraDescontoProdutoDto dto, long usuarioId);
    Task AtualizarAsync(long id, SalvarRegraDescontoProdutoDto dto);
}
