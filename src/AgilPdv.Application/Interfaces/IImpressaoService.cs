using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;

namespace AgilPdv.Application.Interfaces;

public interface IImpressaoService
{
    // M�todo de infraestrutura puro (recebe qualquer array de bytes)
    void Imprimir(byte[] dadosImpressao, string impressoraPathOuIp);

    // M�todo espec�fico e expressivo para o caso de uso da venda
    void ImprimirComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao,
        string impressoraPathOuIp);

    byte[] GerarBytesComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao);
}