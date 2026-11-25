using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;

namespace AgilPdv.Application.Interfaces;

public interface IVendaService
{
    Task<VendaResponseDto> CriarAsync(CriarVendaDto dto);
    Task CancelarAsync(long id, long usuarioId);
    Task ImprimirComprovanteAsync(long id, string impressoraPathOuIp);
    Task<byte[]> GerarComprovantePdfAsync(long id);
}
