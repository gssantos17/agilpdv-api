using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.DTOs.Vendas;

namespace AgilPdv.Application.Interfaces;

public interface IComprovanteVendaPdfService
{
    byte[] Gerar(VendaResponseDto venda, ConfiguracaoEmpresaDto configuracao);
}
