using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Helpers;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public class VendaDomainService : IVendaDomainService
{
    public Task ValidarCriacaoVendaAsync(
        Venda venda,
        Caixa? caixa,
        IDictionary<long, Produto> produtos,
        Cliente? cliente = null)
    {
        ValidarCaixaAberto(caixa);
        ValidarEstoqueDisponivel(venda.Itens, produtos);
        ValidarTotaisEPagamentos(venda);
        ValidarClienteEFiado(venda, cliente);

        return Task.CompletedTask;
    }

    public void ValidarCaixaAberto(Caixa? caixa)
    {
        if (caixa is null)
        {
            throw new RegraDeNegocioException("Caixa não encontrado.");
        }

        if (caixa.DataFechamento.HasValue)
        {
            throw new RegraDeNegocioException("Não é possível realizar vendas em um caixa que já está fechado.");
        }
    }

    public void ValidarEstoqueDisponivel(IEnumerable<ItemVenda> itens, IDictionary<long, Produto> produtos)
    {
        var listaItens = itens?.ToList();

        if (listaItens is null || !listaItens.Any())
        {
            throw new RegraDeNegocioException("A venda deve conter pelo menos um item.");
        }

        foreach (var item in listaItens)
        {
            if (item.Quantidade <= 0)
            {
                throw new RegraDeNegocioException("A quantidade de cada item na venda deve ser maior que zero.");
            }

            if (!produtos.TryGetValue(item.ProdutoId, out var produto))
            {
                throw new RegraDeNegocioException($"O produto com ID {item.ProdutoId} não foi encontrado no cadastro.");
            }

            if (!produto.Ativo)
            {
                throw new RegraDeNegocioException($"Não é possível vender o produto '{produto.Nome}', pois ele está inativo.");
            }

            if (produto.EstoqueAtual < item.Quantidade)
            {
                throw new RegraDeNegocioException(
                    $"Saldo insuficiente em estoque para o produto '{produto.Nome}'. Estoque disponível: {produto.EstoqueAtual}, quantidade solicitada: {item.Quantidade}.");
            }
        }
    }


    public void ValidarTotaisEPagamentos(Venda venda)
    {

        var listaItens = venda.Itens?.ToList();
        var listaPagamentos = venda.Pagamentos?.ToList();

        if (listaItens is null || !listaItens.Any())
        {
            throw new RegraDeNegocioException(
                "A venda não possui itens para calcular o valor total.");
        }

        if (listaPagamentos is null || !listaPagamentos.Any())
        {
            throw new RegraDeNegocioException(
                "Informe ao menos uma forma de pagamento para finalizar a venda.");
        }

        if (venda.Desconto < 0)
        {
            throw new RegraDeNegocioException(
                "O valor do desconto não pode ser negativo.");
        }


        decimal subtotalCalculado = 0;

        foreach (var item in listaItens)
        {
            var subtotalEsperadoItem = CalculosVendaHelper.CalcularSubtotalItem(
                item.Quantidade,
                item.PrecoUnitario);

            if (Math.Round(item.SubtotalItem, 2) != subtotalEsperadoItem)
            {
                throw new RegraDeNegocioException(
                    $"O subtotal do item (ID Produto: {item.ProdutoId}) está incorreto.");
            }

            subtotalCalculado += item.SubtotalItem;
        }

        subtotalCalculado = Math.Round(
            subtotalCalculado,
            2);

        if (Math.Round(venda.Subtotal, 2) != subtotalCalculado)
        {
            throw new RegraDeNegocioException(
                "O subtotal informado da venda não confere com a soma dos itens.");
        }

        if (venda.Desconto > venda.Subtotal)
        {
            throw new RegraDeNegocioException(
                "O valor do desconto não pode ser maior do que o subtotal da venda.");
        }

        var totalEsperado = Math.Round(
            venda.Subtotal - venda.Desconto + venda.Acrescimo,
            2);

        if (Math.Round(venda.Total, 2) != totalEsperado)
        {
            throw new RegraDeNegocioException(
                "O valor total final da venda não confere com o cálculo de (Subtotal - Desconto + Acréscimo).");
        }


        foreach (var pagto in listaPagamentos)
        {
            if (pagto.Valor <= 0)
            {
                throw new RegraDeNegocioException(
                    "Cada lançamento de pagamento deve possuir um valor maior que zero.");
            }
        }

        var totalPagamentos = Math.Round(
            listaPagamentos.Sum(p => p.Valor),
            2);

        var totalVenda = Math.Round(
            venda.Total,
            2);

        if (totalPagamentos != totalVenda)
        {
            throw new RegraDeNegocioException(
                $"A soma dos pagamentos (R$ {totalPagamentos:F2}) " +
                $"não corresponde ao valor total da venda (R$ {totalVenda:F2}).");
        }
    }


    public void ValidarClienteEFiado(Venda venda, Cliente? cliente)
    {
        var pagamentosCrediario = venda.Pagamentos
            ?.Where(p => p.FormaPagamento == FormaPagamento.Crediario)
            .ToList();

        var valorFiado = pagamentosCrediario?.Sum(p => p.Valor) ?? 0;

        if (valorFiado > 0)
        {
            if (!venda.ClienteId.HasValue || cliente is null)
            {
                throw new RegraDeNegocioException("É obrigatório informar um cliente para vendas na modalidade Crediário/Fiado.");
            }

            if (cliente.SaldoDisponivel < valorFiado)
            {
                throw new RegraDeNegocioException(
                    $"O cliente '{cliente.Nome}' não possui limite disponível suficiente para esta venda no Fiado. Saldo disponível: R$ {cliente.SaldoDisponivel:F2}, Valor do Fiado: R$ {valorFiado:F2}.");
            }
        }
    }

    public void ValidarCancelamentoVenda(Venda venda, IEnumerable<ContaReceber> contasReceber)
    {
        if (venda.Status == StatusVenda.Cancelada)
        {
            throw new RegraDeNegocioException("A venda já se encontra cancelada.");
        }

        if (contasReceber.Any(conta =>
                conta.Status == StatusContaReceber.Parcial ||
                (conta.ValorPago > 0 && conta.ValorPago < conta.ValorTotal)))
        {
            throw new RegraDeNegocioException(
                "A venda possui uma conta de crediário parcialmente paga. Quite a conta antes de cancelar a venda.");
        }
    }
}
