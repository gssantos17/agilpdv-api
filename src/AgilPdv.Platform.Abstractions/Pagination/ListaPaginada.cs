using System;
using System.Collections.Generic;

namespace AgilPdv.Platform.Abstractions.Paginacao;

public class ListaPaginada<T>
{
    public IEnumerable<T> Itens { get; }
    public int PaginaAtual { get; }
    public int TotalPaginas { get; }
    public int TamanhoPagina { get; }
    public int TotalRegistros { get; }

    public bool TemPaginaAnterior => PaginaAtual > 1;
    public bool TemProximaPagina => PaginaAtual < TotalPaginas;

    public ListaPaginada(IEnumerable<T> itens, int totalRegistros, int paginaAtual, int tamanhoPagina)
    {
        PaginaAtual = paginaAtual;
        TamanhoPagina = tamanhoPagina;
        TotalRegistros = totalRegistros;
        TotalPaginas = (int)Math.Ceiling(totalRegistros / (double)tamanhoPagina);
        Itens = itens;
    }
}
