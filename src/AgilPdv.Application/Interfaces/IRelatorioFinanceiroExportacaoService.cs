using System;
using System.Threading.Tasks;

namespace AgilPdv.Application.Interfaces;

public interface IRelatorioFinanceiroExportacaoService
{
    Task<byte[]> ExportarFluxoExcelAsync(DateOnly dataInicio, DateOnly dataFim);
    Task<byte[]> ExportarContasExcelAsync(DateOnly dataInicio, DateOnly dataFim);
}
