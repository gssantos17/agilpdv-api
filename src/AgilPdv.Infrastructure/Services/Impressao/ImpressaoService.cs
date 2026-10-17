using ESCPOS_NET;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.Interfaces;
using AgilPdv.Infrastructure.Services.Impressao.Templates;
using Microsoft.AspNetCore.Hosting;
using System.IO;

// O namespace agora reflete o projeto de Infraestrutura
namespace AgilPdv.Infrastructure.Services.Impressao;

public class ImpressaoService : IImpressaoService
{
    private readonly IWebHostEnvironment _environment;

    public ImpressaoService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    // ---------------------------------------------------------
    // 1. M�todo espec�fico de Venda
    // ---------------------------------------------------------
    public void ImprimirComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao,
        string impressoraPathOuIp)
    {
        // 1. Gera os bytes usando o modelo/template separado
        byte[] dadosImpressao = ComprovanteVendaTemplate.Gerar(
            venda,
            configuracao,
            ObterLogo(configuracao.LogoUrl));

        // 2. Chama o m�todo de infraestrutura para efetuar a impress�o f�sica
        Imprimir(dadosImpressao, impressoraPathOuIp);
    }

    // ---------------------------------------------------------
    // 2. M�todo Gen�rico (Infraestrutura)
    // ---------------------------------------------------------
    public void Imprimir(byte[] dadosImpressao, string impressoraPathOuIp)
    {
        BasePrinter? printer = null;

        try
        {
            // Verifica se � um IP (Rede) ou Porta/Caminho (Serial/Driver)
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

    public byte[] GerarBytesComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao)
    {
        // Apenas chama o template e devolve os bytes, sem enviar para impressora
        return ComprovanteVendaTemplate.Gerar(
            venda,
            configuracao,
            ObterLogo(configuracao.LogoUrl));
    }

    private byte[]? ObterLogo(string? logoUrl)
    {
        if (string.IsNullOrWhiteSpace(logoUrl))
        {
            return null;
        }

        var nomeArquivo = Path.GetFileName(logoUrl);
        if (string.IsNullOrWhiteSpace(nomeArquivo))
        {
            return null;
        }

        var caminho = Path.Combine(
            _environment.ContentRootPath,
            "wwwroot",
            "assets",
            "empresa",
            nomeArquivo);
        return File.Exists(caminho) ? File.ReadAllBytes(caminho) : null;
    }
}