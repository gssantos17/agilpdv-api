using System.Collections.Generic;
using System.Linq;
using System.Text;
using AgilPdv.Application.DTOs.ConfiguracaoEmpresa;
using AgilPdv.Application.DTOs.Vendas;
using ESCPOS_NET;
using ESCPOS_NET.Emitters;

namespace AgilPdv.Infrastructure.Services.Impressao.Templates;

public static class ComprovanteVendaTemplate
{
    private const int COLUNAS_MAX = 48;

    public static byte[] Gerar(
        VendaResponseDto venda,
        ConfiguracaoEmpresaDto configuracao,
        byte[]? logo = null)
    {

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var enc850 = Encoding.GetEncoding("IBM850");

        var e = new EPSON();
        var cupom = new List<byte[]>();


        cupom.Add(e.Initialize());



        cupom.Add(new byte[] { 0x1B, 0x74, 0x02 });


        void ImprimirLinha(string texto)
        {
            byte[] bytesTexto = enc850.GetBytes(texto + "\n");
            cupom.Add(bytesTexto);
        }

        void ImprimirTextoQuebrado(string texto, int largura)
        {
            var restante = texto.Trim();
            while (restante.Length > largura)
            {
                var limite = restante.LastIndexOf(' ', largura - 1, largura);
                if (limite <= 0)
                    limite = largura;

                ImprimirLinha(restante.Substring(0, limite).TrimEnd());
                restante = restante.Substring(limite).TrimStart();
            }

            if (!string.IsNullOrWhiteSpace(restante))
                ImprimirLinha(restante);
        }


        cupom.Add(e.CenterAlign());
        if (logo is not null)
        {
            cupom.Add(e.PrintImage(logo, false, false, 576, 0));
        }

        ImprimirLinha("================================================");
        cupom.Add(e.SetStyles(PrintStyle.Bold | PrintStyle.DoubleHeight));
        ImprimirLinha(configuracao.NomeAplicacao);
        cupom.Add(e.SetStyles(PrintStyle.None));
        var nomeEmpresa = !string.IsNullOrWhiteSpace(configuracao.NomeFantasia)
            ? configuracao.NomeFantasia
            : configuracao.RazaoSocial;
        if (!string.IsNullOrWhiteSpace(nomeEmpresa))
            ImprimirLinha(nomeEmpresa);
        if (!string.IsNullOrWhiteSpace(configuracao.Cnpj))
            ImprimirLinha($"CNPJ: {configuracao.Cnpj}");
        if (!string.IsNullOrWhiteSpace(configuracao.Telefone))
            ImprimirLinha($"Telefone: {configuracao.Telefone}");
        var endereco = string.Join(", ", new[]
        {
            configuracao.Logradouro,
            configuracao.Numero,
            configuracao.Complemento,
            configuracao.Bairro,
            configuracao.Cidade,
            configuracao.Uf,
            configuracao.Cep
        }.Where(parte => !string.IsNullOrWhiteSpace(parte)));
        if (!string.IsNullOrWhiteSpace(endereco))
            ImprimirLinha(endereco);
        ImprimirLinha("================================================");


        cupom.Add(e.LeftAlign());
        ImprimirLinha($"Data/Hora: {venda.DataHora:dd/MM/yyyy HH:mm:ss}");
        ImprimirLinha($"Cupom: {venda.NumeroSequencial:D6}    Caixa: {venda.CaixaId}");
        if (!string.IsNullOrEmpty(venda.NomeCliente))
            ImprimirLinha($"Cliente: {venda.NomeCliente}");
        if (!string.IsNullOrWhiteSpace(venda.EnderecoEntrega))
        {
            ImprimirLinha("ENTREGA:");
            ImprimirTextoQuebrado(venda.EnderecoEntrega, COLUNAS_MAX);
        }

        ImprimirLinha("------------------------------------------------");


        cupom.Add(e.SetStyles(PrintStyle.Bold));
        ImprimirLinha(FormatarLinhaEsquerdaDireita("ITEM QTDxVL.UN", "SUBTOTAL"));
        cupom.Add(e.SetStyles(PrintStyle.None));

        foreach (var item in venda.Itens)
        {
            ImprimirLinha(item.NomeProduto ?? "Produto sem nome");
            string qtdValor = $"{item.Quantidade:F2} x R$ {item.PrecoUnitario:F2}";
            string subtotal = $"R$ {item.SubtotalItem:F2}";
            ImprimirLinha(FormatarLinhaEsquerdaDireita($"  {qtdValor}", subtotal));
            if (item.PercentualDescontoPromocional.HasValue)
                ImprimirLinha($"  Promocao: -{item.PercentualDescontoPromocional.Value:0.##}% (de R$ {item.PrecoUnitarioOriginal:F2})");
        }
        ImprimirLinha("------------------------------------------------");


        cupom.Add(e.RightAlign());
        ImprimirLinha($"Subtotal: R$ {venda.Subtotal:F2}");
        if (venda.Desconto > 0)
            ImprimirLinha($"Desconto: R$ {venda.Desconto:F2}");
        if (venda.Acrescimo > 0)
            ImprimirLinha($"Acréscimo por forma de pagamento: R$ {venda.Acrescimo:F2}");

        cupom.Add(e.SetStyles(PrintStyle.Bold | PrintStyle.DoubleWidth));
        ImprimirLinha($"TOTAL: R$ {venda.Total:F2}");
        cupom.Add(e.SetStyles(PrintStyle.None));

        ImprimirLinha("================================================");
        cupom.Add(e.CenterAlign());
        ImprimirLinha(configuracao.MensagemRodape);


        cupom.Add(e.FeedLines(3));
        cupom.Add(e.PartialCutAfterFeed(3));

        return cupom.SelectMany(x => x).ToArray();
    }

    private static string FormatarLinhaEsquerdaDireita(string esquerda, string direita)
    {
        int espacosVazios = COLUNAS_MAX - esquerda.Length - direita.Length;
        if (espacosVazios < 0)
        {
            esquerda = esquerda.Substring(0, COLUNAS_MAX - direita.Length - 1) + " ";
            espacosVazios = 0;
        }
        return esquerda + new string(' ', espacosVazios) + direita;
    }
}
