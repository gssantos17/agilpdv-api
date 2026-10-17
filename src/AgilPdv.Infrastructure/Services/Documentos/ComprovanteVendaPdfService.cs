using System;
using System.IO;
using System.Linq;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AgilPdv.Infrastructure.Services.Documentos;

public class ComprovanteVendaPdfService : IComprovanteVendaPdfService
{
    private readonly IWebHostEnvironment _environment;

    public ComprovanteVendaPdfService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public byte[] Gerar(VendaResponseDto venda, ConfiguracaoEmpresaDto configuracao)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var logo = ObterLogo(configuracao.LogoUrl);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);

                page.DefaultTextStyle(style =>
                    style.FontSize(10));

                page.Content()
                    .Column(column =>
                    {
                        column.Spacing(8);

                        AdicionarCabecalho(
                            column,
                            configuracao,
                            logo);

                        AdicionarDadosVenda(
                            column,
                            venda);

                        AdicionarItens(
                            column,
                            venda);

                        AdicionarTotais(
                            column,
                            venda);

                        AdicionarRodape(
                            column,
                            configuracao);
                    });
            });
        }).GeneratePdf();
    }

    private static void AdicionarCabecalho(
        ColumnDescriptor column,
        ConfiguracaoEmpresaDto configuracao,
        byte[]? logo)
    {
        if (logo is not null)
        {
            column.Item()
                .AlignCenter()
                .Height(70)
                .Image(logo)
                .FitArea();
        }

        column.Item()
            .AlignCenter()
            .Text(configuracao.NomeAplicacao)
            .Bold()
            .FontSize(20);

        var nomeEmpresa = !string.IsNullOrWhiteSpace(configuracao.NomeFantasia)
            ? configuracao.NomeFantasia
            : configuracao.RazaoSocial;
        if (!string.IsNullOrWhiteSpace(nomeEmpresa))
        {
            column.Item()
                .AlignCenter()
                .Text(nomeEmpresa)
                .FontSize(11);
        }

        if (!string.IsNullOrWhiteSpace(configuracao.Cnpj))
        {
            column.Item()
                .AlignCenter()
                .Text($"CNPJ: {configuracao.Cnpj}")
                .FontSize(9);
        }

        var contato = string.Join(" · ", new[]
        {
            configuracao.Telefone,
            configuracao.Email
        }.Where(valor => !string.IsNullOrWhiteSpace(valor)));
        if (!string.IsNullOrWhiteSpace(contato))
        {
            column.Item()
                .AlignCenter()
                .Text(contato)
                .FontSize(9);
        }

        var endereco = string.Join(", ", new[]
        {
            configuracao.Logradouro,
            configuracao.Numero,
            configuracao.Complemento,
            configuracao.Bairro,
            configuracao.Cidade,
            configuracao.Uf,
            configuracao.Cep
        }.Where(valor => !string.IsNullOrWhiteSpace(valor)));
        if (!string.IsNullOrWhiteSpace(endereco))
        {
            column.Item()
                .AlignCenter()
                .Text(endereco)
                .FontSize(9);
        }

        column.Item()
            .PaddingVertical(5)
            .LineHorizontal(1);
    }

    private static void AdicionarDadosVenda(
        ColumnDescriptor column,
        VendaResponseDto venda)
    {
        column.Item().Column(dados =>
        {
            dados.Spacing(3);

            dados.Item().Text(
                $"Venda: {venda.NumeroSequencial:D6}");

            dados.Item().Text(
                $"Caixa: {venda.CaixaId}");

            dados.Item().Text(
                $"Data/Hora: {venda.DataHora:dd/MM/yyyy HH:mm:ss}");

            if (!string.IsNullOrWhiteSpace(
                    venda.NomeCliente))
            {
                dados.Item().Text(
                    $"Cliente: {venda.NomeCliente}");
            }

            if (!string.IsNullOrWhiteSpace(
                    venda.EnderecoEntrega))
            {
                dados.Item().Text(
                    $"Entrega: {venda.EnderecoEntrega}");
            }
        });

        column.Item()
            .PaddingVertical(5)
            .LineHorizontal(1);
    }

    private static void AdicionarItens(
        ColumnDescriptor column,
        VendaResponseDto venda)
    {
        column.Item().Text("ITENS")
            .Bold();

        column.Item()
            .Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Text("Produto").Bold();
                    header.Cell()
                        .AlignRight()
                        .Text("Qtd.").Bold();
                    header.Cell()
                        .AlignRight()
                        .Text("Unit.").Bold();
                    header.Cell()
                        .AlignRight()
                        .Text("Subtotal").Bold();
                });

                foreach (var item in venda.Itens)
                {
                    table.Cell()
                        .Text(item.PercentualDescontoPromocional.HasValue
                            ? $"{item.NomeProduto ?? "Produto"} (promoção -{item.PercentualDescontoPromocional.Value:0.##}%; normal R$ {item.PrecoUnitarioOriginal:F2})"
                            : item.NomeProduto ?? "Produto");

                    table.Cell()
                        .AlignRight()
                        .Text(item.Quantidade.ToString("0.###"));

                    table.Cell()
                        .AlignRight()
                        .Text(
                            $"R$ {item.PrecoUnitario:F2}");

                    table.Cell()
                        .AlignRight()
                        .Text(
                            $"R$ {item.SubtotalItem:F2}");
                }
            });

        column.Item()
            .PaddingVertical(5)
            .LineHorizontal(1);
    }

    private static void AdicionarTotais(
        ColumnDescriptor column,
        VendaResponseDto venda)
    {
        column.Item()
            .AlignRight()
            .Column(totais =>
            {
                totais.Spacing(3);

                totais.Item().Text(
                    $"Subtotal: R$ {venda.Subtotal:F2}");

                if (venda.Desconto > 0)
                {
                    totais.Item().Text(
                        $"Desconto: R$ {venda.Desconto:F2}");
                }

                if (venda.Acrescimo > 0)
                {
                    totais.Item().Text(
                        $"Acréscimo por forma de pagamento: R$ {venda.Acrescimo:F2}");
                }

                totais.Item()
                    .PaddingTop(5)
                    .Text(
                        $"TOTAL: R$ {venda.Total:F2}")
                    .Bold()
                    .FontSize(15);
            });
    }

    private static void AdicionarRodape(
        ColumnDescriptor column,
        ConfiguracaoEmpresaDto configuracao)
    {
        column.Item()
            .PaddingVertical(10)
            .LineHorizontal(1);

        column.Item()
            .AlignCenter()
            .Text(configuracao.MensagemRodape)
            .Bold();

        column.Item()
            .AlignCenter()
            .Text(
                "Comprovante de venda")
            .FontSize(8);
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
