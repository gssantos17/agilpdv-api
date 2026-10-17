using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;

namespace AgilPdv.Application.Interfaces;

public interface IComprovanteVendaPdfService
{
    byte[] Gerar(VendaResponseDto venda, ConfiguracaoEmpresaDto configuracao);
}
