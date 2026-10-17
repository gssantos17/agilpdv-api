using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.DTOs.Vendas;

namespace AgilPdv.Application.Interfaces;

public interface IImpressaoService
{

    void Imprimir(byte[] dadosImpressao, string impressoraPathOuIp);


    void ImprimirComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao,
        string impressoraPathOuIp);

    byte[] GerarBytesComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao);
}
