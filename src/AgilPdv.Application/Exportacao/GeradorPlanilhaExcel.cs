using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;

namespace AgilPdv.Application.Exportacao;

public static class GeradorPlanilhaExcel
{
    public static byte[] Gerar(IReadOnlyList<AbaExcel> abas)
    {
        ArgumentNullException.ThrowIfNull(abas);
        if (abas.Count == 0)
        {
            throw new ArgumentException("A planilha deve conter ao menos uma aba.", nameof(abas));
        }

        using var workbook = new XLWorkbook();
        foreach (var aba in abas)
        {
            AdicionarAba(workbook, aba);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void AdicionarAba(XLWorkbook workbook, AbaExcel aba)
    {
        var worksheet = workbook.Worksheets.Add(aba.Nome);

        for (var coluna = 0; coluna < aba.Colunas.Count; coluna++)
        {
            var definicao = aba.Colunas[coluna];
            worksheet.Cell(1, coluna + 1).Value = definicao.Titulo;
            worksheet.Column(coluna + 1).Width = definicao.Largura;

            if (!string.IsNullOrWhiteSpace(definicao.Formato))
            {
                worksheet.Column(coluna + 1).Style.NumberFormat.Format = definicao.Formato;
            }
        }

        if (aba.Colunas.Count > 0)
        {
            var cabecalho = worksheet.Range(1, 1, 1, aba.Colunas.Count);
            cabecalho.Style.Font.Bold = true;
            cabecalho.Style.Font.FontColor = XLColor.White;
            cabecalho.Style.Fill.BackgroundColor = XLColor.FromHtml("#334155");
            cabecalho.SetAutoFilter();
            worksheet.SheetView.FreezeRows(1);
        }

        for (var linha = 0; linha < aba.Linhas.Count; linha++)
        {
            var valores = aba.Linhas[linha];
            if (valores.Count != aba.Colunas.Count)
            {
                throw new InvalidOperationException(
                    $"A linha {linha + 1} da aba '{aba.Nome}' não corresponde às colunas definidas.");
            }

            for (var coluna = 0; coluna < valores.Count; coluna++)
            {
                DefinirValor(worksheet.Cell(linha + 2, coluna + 1), valores[coluna]);
            }
        }
    }

    private static void DefinirValor(IXLCell celula, object? valor)
    {
        switch (valor)
        {
            case null:
                celula.Clear();
                break;
            case string texto:
                celula.Value = texto;
                break;
            case bool booleano:
                celula.Value = booleano;
                break;
            case int inteiro:
                celula.Value = inteiro;
                break;
            case long inteiroLongo:
                celula.Value = inteiroLongo;
                break;
            case decimal decimalValue:
                celula.Value = decimalValue;
                break;
            case double doubleValue:
                celula.Value = doubleValue;
                break;
            case DateOnly data:
                celula.Value = data.ToDateTime(TimeOnly.MinValue);
                break;
            case DateTime dataHora:
                celula.Value = dataHora;
                break;
            default:
                throw new ArgumentException(
                    $"Tipo de valor não suportado pela planilha: {valor.GetType().Name}.",
                    nameof(valor));
        }
    }
}
