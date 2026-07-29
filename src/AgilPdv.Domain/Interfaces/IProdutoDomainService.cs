using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Interfaces;

public interface IProdutoDomainService
{
    /// <summary>
    /// Valida as regras de negócio para a criação de um novo produto.
    /// </summary>
    Task ValidarCriacaoAsync(Produto produto);
    void ValidarEntradaEstoque(Produto produto, decimal quantidade, TipoMovimentacaoEstoque tipo, decimal? novoPrecoCusto, decimal? novoPrecoVenda);
    void ValidarSaidaEstoque(Produto produto, decimal quantidade, TipoMovimentacaoEstoque tipo);
}