using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.DTOs.Produtos;

public class ProdutoListaResponseDto
{
    public ListaPaginada<ProdutoResponseDto> Paginacao { get; set; } = null!;
    public ProdutoResumoResponseDto Resumo { get; set; } = null!;
}
