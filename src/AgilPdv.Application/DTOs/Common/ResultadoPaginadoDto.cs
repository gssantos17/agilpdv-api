using System;
using System.Collections.Generic;

namespace AgilPdv.Application.DTOs.Common;

public class ResultadoPaginadoDto<T>
{
    public IEnumerable<T> Itens { get; set; } = [];
    public int TotalRegistros { get; set; }
    public int Pagina { get; set; }
    public int Limite { get; set; }
    public int TotalPaginas => Limite > 0 ? (int)Math.Ceiling((double)TotalRegistros / Limite) : 0;
    public bool TemPaginaAnterior => Pagina > 1;
    public bool TemProximaPagina => Pagina < TotalPaginas;

    public ResultadoPaginadoDto() { }

    public ResultadoPaginadoDto(IEnumerable<T> itens, int totalRegistros, int pagina, int limite)
    {
        Itens = itens;
        TotalRegistros = totalRegistros;
        Pagina = pagina;
        Limite = limite;
    }
}
