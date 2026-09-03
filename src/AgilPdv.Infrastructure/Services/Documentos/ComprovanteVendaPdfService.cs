using System;
using System.IO;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AgilPdv.Infrastructure.Services.Documentos;

public class ComprovanteVendaPdfService : IComprovanteVendaPdfService{
    public byte[] Gerar(VendaResponseDto venda)
    {
        QuestPDF.Settings.License = LicenseType.Community;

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
                            venda);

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
                            column);
                    });
            });
        }).GeneratePdf();
    }

    private static void AdicionarCabecalho(
        ColumnDescriptor column,
        VendaResponseDto venda)
    {
        column.Item()
            .AlignCenter()
            .Text("AGIL PDV")
            .Bold()
            .FontSize(20);

        column.Item()
            .AlignCenter()
            .Text("NOME DA EMPRESA")
            .FontSize(11);

        column.Item()
            .AlignCenter()
            .Text("CNPJ: 00.000.000/0001-00")
            .FontSize(9);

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
                        .Text(item.NomeProduto ?? "Produto");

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

                totais.Item()
                    .PaddingTop(5)
                    .Text(
                        $"TOTAL: R$ {venda.Total:F2}")
                    .Bold()
                    .FontSize(15);
            });
    }

    private static void AdicionarRodape(
        ColumnDescriptor column)
    {
        column.Item()
            .PaddingVertical(10)
            .LineHorizontal(1);

        column.Item()
            .AlignCenter()
            .Text("Obrigado e volte sempre!")
            .Bold();

        column.Item()
            .AlignCenter()
            .Text(
                "Comprovante de venda")
            .FontSize(8);
    }
}