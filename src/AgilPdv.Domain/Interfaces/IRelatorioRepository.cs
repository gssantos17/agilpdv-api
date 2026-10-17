using System;
using System.Threading.Tasks;
using AgilPdv.Domain.Relatorios;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Domain.Interfaces;

public interface IRelatorioRepository
{
    Task<DadosRelatorioVendas> ObterVendasAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        string fusoHorario);

    Task<ListaPaginada<VendaAnaliticaRelatorio>> ObterVendasAnaliticasAsync(
        DateTime inicioUtc,
        DateTime fimUtc,
        string fusoHorario,
        int pagina,
        int limite,
        bool incluirTodas = false);
}
