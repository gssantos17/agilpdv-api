using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IFornecedorRepository
{
    Task<long> CriarAsync(Fornecedor fornecedor, ITransactionContext? transaction = null);
    Task<Fornecedor?> ObterPorIdAsync(long id, ITransactionContext? transaction = null);
    Task<Fornecedor?> ObterPorCnpjAsync(string cnpj);
    Task<IEnumerable<Fornecedor>> ObterTodosAsync();
    Task AtualizarAsync(Fornecedor fornecedor, ITransactionContext? transaction = null);
}
