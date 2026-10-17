using System;
using System.Threading.Tasks;

namespace AgilPdv.Application.Interfaces;

public interface IRelatorioExportacaoService
{
    Task<byte[]> ExportarVendasExcelAsync(DateOnly dataInicio, DateOnly dataFim);
}
