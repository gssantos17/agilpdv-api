using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IVendaDomainService
{
    /// <summary>
    /// Valida o conjunto completo de regras de negócio de domínio para a criação de uma nova venda.
    /// </summary>
    Task ValidarCriacaoVendaAsync(
        Venda venda,
        Caixa? caixa,
        IDictionary<long, Produto> produtos,
        Cliente? cliente = null);

    /// <summary>
    /// Valida se o caixa informado está aberto e apto a registrar operações.
    /// </summary>
    void ValidarCaixaAberto(Caixa? caixa);

    /// <summary>
    /// Valida se há saldo em estoque suficiente para cada item constante na venda.
    /// </summary>
    void ValidarEstoqueDisponivel(IEnumerable<ItemVenda> itens, IDictionary<long, Produto> produtos);

    /// <summary>
    /// Valida se o subtotal, desconto, total líquido e a soma das formas de pagamento conferem exatamente.
    /// </summary>
    void ValidarTotaisEPagamentos(Venda venda);

    /// <summary>
    /// Valida a obrigatoriedade do cliente e seu limite disponível se houver pagamento via Crediário (Fiado).
    /// </summary>
    void ValidarClienteEFiado(Venda venda, Cliente? cliente);

    /// <summary>
    /// Valida as condições necessárias para que uma venda possa ser cancelada.
    /// </summary>
    void ValidarCancelamentoVenda(Venda venda);
}