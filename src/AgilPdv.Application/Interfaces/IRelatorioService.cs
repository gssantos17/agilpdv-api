using System;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

public interface IRelatorioService
{
    Task<RelatorioVendasDto> ObterVendasAsync(DateOnly dataInicio, DateOnly dataFim);

    Task<ListaPaginada<VendaAnaliticaDto>> ObterVendasAnaliticasAsync(
        DateOnly dataInicio,
        DateOnly dataFim,
        int pagina,
        int limite,
        bool incluirTodas = false);
}
