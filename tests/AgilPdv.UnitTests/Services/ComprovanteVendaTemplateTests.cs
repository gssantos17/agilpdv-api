using System.Text;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Infrastructure.Services.Impressao.Templates;
using FluentAssertions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace AgilPdv.UnitTests.Services;

public class ComprovanteVendaTemplateTests
{
    [Fact]
    public void Gerar_DeveUsarConfiguracaoDaEmpresaNoComprovanteTermico()
    {
        var venda = new VendaResponseDto
        {
            NumeroSequencial = 60,
            CaixaId = 21,
            Total = 12.50m
        };
        var configuracao = new ConfiguracaoEmpresaDto(
            "Mercado da Vila",
            "Mercado da Vila LTDA",
            "Mercado da Vila",
            "12.345.678/0001-90",
            "(11) 3333-4444",
            "contato@mercado.test",
            "01000-000",
            "Rua Central",
            "100",
            "",
            "Centro",
            "São Paulo",
            "SP",
            "Volte sempre!",
            null,
            null);

        var bytes = ComprovanteVendaTemplate.Gerar(venda, configuracao);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var texto = Encoding.GetEncoding("IBM850").GetString(bytes);

        texto.Should().Contain("Mercado da Vila");
        texto.Should().Contain("CNPJ: 12.345.678/0001-90");
        texto.Should().Contain("Volte sempre!");
        texto.Should().NotContain("NOME DA EMPRESA");
    }

    [Fact]
    public void Gerar_DeveIncluirLogoNoComprovanteTermico()
    {
        using var imagem = new Image<Rgba32>(100, 50);
        using var stream = new MemoryStream();
        imagem.SaveAsPng(stream);

        var resultado = ComprovanteVendaTemplate.Gerar(
            new VendaResponseDto(),
            new ConfiguracaoEmpresaDto(
                "Aplicativo",
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                "",
                "Obrigado!",
                "/api/v1/configuracoes/empresa/logo/logo.png",
                null),
            stream.ToArray());

        resultado.Should().NotBeEmpty();
    }
}
