using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IFornecedorRepository
{
    Task<long> CriarAsync(Fornecedor fornecedor, IDbTransaction? transaction = null);
    Task<Fornecedor?> ObterPorIdAsync(long id, IDbTransaction? transaction = null);
    Task<Fornecedor?> ObterPorCnpjAsync(string cnpj);
    Task<IEnumerable<Fornecedor>> ObterTodosAsync();
    Task AtualizarAsync(Fornecedor fornecedor, IDbTransaction? transaction = null);
}
