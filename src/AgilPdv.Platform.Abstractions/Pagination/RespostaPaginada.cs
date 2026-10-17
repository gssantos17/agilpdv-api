using System.Collections.Generic;
using AgilPdv.Platform.Abstractions.Results;

namespace AgilPdv.Platform.Abstractions.Paginacao;

public class RespostaPaginada<T> : ApiResponse<IEnumerable<T>>
{
    public int PaginaAtual { get; }
    public int TotalPaginas { get; }
    public int TamanhoPagina { get; }
    public int TotalRegistros { get; }
    public bool TemPaginaAnterior { get; }
    public bool TemProximaPagina { get; }

    public RespostaPaginada(
        ListaPaginada<T> listaPaginada,
        int codigoStatus = 200,
        string mensagem = "Dados obtidos com sucesso.")
        : base(codigoStatus, true, mensagem, listaPaginada.Itens)
    {
        PaginaAtual = listaPaginada.PaginaAtual;
        TotalPaginas = listaPaginada.TotalPaginas;
        TamanhoPagina = listaPaginada.TamanhoPagina;
        TotalRegistros = listaPaginada.TotalRegistros;
        TemPaginaAnterior = listaPaginada.TemPaginaAnterior;
        TemProximaPagina = listaPaginada.TemProximaPagina;
    }
}
