using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

public interface IProdutoService
{
    Task<ProdutoResponseDto> ObterPorIdAsync(long id);
    Task<ProdutoResponseDto> ObterPorCodigoBarrasAsync(string codigoBarras);
    Task<ListaPaginada<ProdutoResponseDto>> ObterTodosAsync(ProdutoQueryParams queryParams);
    Task<IEnumerable<ProdutoResponseDto>> BuscarPorNomeAsync(string termo);
    Task<IEnumerable<ProdutoPdvDto>> BuscarParaPdvAsync(string termo);
    Task<ProdutoResponseDto> CriarAsync(CriarProdutoDto dto);
    Task AtualizarAsync(long id, AtualizarProdutoDto dto);
    Task AlterarStatusAsync(long id, AlterarStatusProdutoDto dto);
    Task<ProdutoResponseDto> RegistrarEntradaEstoqueAsync(long produtoId, long usuarioId, EntradaEstoqueDto dto);
    Task<ProdutoResponseDto> RegistrarSaidaEstoqueAsync(long produtoId, long usuarioId, SaidaEstoqueDto dto);
}