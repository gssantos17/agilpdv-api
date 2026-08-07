using ESCPOS_NET;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Infrastructure.Services.Impressao.Templates; 

// O namespace agora reflete o projeto de Infraestrutura
namespace AgilPdv.Infrastructure.Services.Impressao;

public class ImpressaoService : IImpressaoService
{
    // ---------------------------------------------------------
    // 1. Método específico de Venda
    // ---------------------------------------------------------
    public void ImprimirComprovanteVenda(VendaResponseDto venda, string impressoraPathOuIp)
    {
        // 1. Gera os bytes usando o modelo/template separado
        byte[] dadosImpressao = ComprovanteVendaTemplate.Gerar(venda);

        // 2. Chama o método de infraestrutura para efetuar a impressão física
        Imprimir(dadosImpressao, impressoraPathOuIp);
    }

    // ---------------------------------------------------------
    // 2. Método Genérico (Infraestrutura)
    // ---------------------------------------------------------
    public void Imprimir(byte[] dadosImpressao, string impressoraPathOuIp)
    {
        BasePrinter? printer = null;

        try
        {
            // Verifica se é um IP (Rede) ou Porta/Caminho (Serial/Driver)
            if (impressoraPathOuIp.Contains("."))
            {
                printer = new NetworkPrinter(settings: new NetworkPrinterSettings()
                {
                    ConnectionString = $"{impressoraPathOuIp}:9100"
                });
            }
            else
            {
                printer = new SerialPrinter(portName: impressoraPathOuIp, baudRate: 9600);
            }

            printer.Write(dadosImpressao);
        }
        finally
        {
            printer?.Dispose();
        }
    }

    public byte[] GerarBytesComprovanteVenda(VendaResponseDto venda)
    {
        // Apenas chama o template e devolve os bytes, sem enviar para impressora
        return ComprovanteVendaTemplate.Gerar(venda);
    }
}