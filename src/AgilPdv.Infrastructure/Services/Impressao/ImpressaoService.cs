using System.IO;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Infrastructure.Services.Impressao.Templates;
using ESCPOS_NET;
using Microsoft.AspNetCore.Hosting;


namespace AgilPdv.Infrastructure.Services.Impressao;

public class ImpressaoService : IImpressaoService
{
    private readonly IWebHostEnvironment _environment;

    public ImpressaoService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }




    public void ImprimirComprovanteVenda(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao,
        string impressoraPathOuIp)
    {

        byte[] dadosImpressao = ComprovanteVendaTemplate.Gerar(
            venda,
            configuracao,
            ObterLogo(configuracao.LogoUrl));


        Imprimir(dadosImpressao, impressoraPathOuIp);
    }




    public void Imprimir(byte[] dadosImpressao, string impressoraPathOuIp)
    {
        BasePrinter? printer = null;

        try
        {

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
