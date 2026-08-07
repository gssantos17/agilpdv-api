using AgilPdv.Application.DTOs.Vendas;

namespace AgilPdv.Application.Interfaces;

public interface IImpressaoService
{
    // Método de infraestrutura puro (recebe qualquer array de bytes)
    void Imprimir(byte[] dadosImpressao, string impressoraPathOuIp);

    // Método específico e expressivo para o caso de uso da venda
    void ImprimirComprovanteVenda(VendaResponseDto venda, string impressoraPathOuIp);

    byte[] GerarBytesComprovanteVenda(VendaResponseDto venda);
}