using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;

namespace AgilPdv.Application.Interfaces;

public interface IVendaConsultaService
{
    Task<VendaResponseDto> ObterPorIdAsync(long id);
    Task<IEnumerable<VendaResponseDto>> ObterPorCaixaIdAsync(long caixaId);
}
