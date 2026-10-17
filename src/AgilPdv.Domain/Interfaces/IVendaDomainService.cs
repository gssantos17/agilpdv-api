using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IVendaDomainService
{



    Task ValidarCriacaoVendaAsync(
        Venda venda,
        Caixa? caixa,
        IDictionary<long, Produto> produtos,
        Cliente? cliente = null);




    void ValidarCaixaAberto(Caixa? caixa);




    void ValidarEstoqueDisponivel(IEnumerable<ItemVenda> itens, IDictionary<long, Produto> produtos);




    void ValidarTotaisEPagamentos(Venda venda);




    void ValidarClienteEFiado(Venda venda, Cliente? cliente);




    void ValidarCancelamentoVenda(Venda venda, IEnumerable<ContaReceber> contasReceber);
}
