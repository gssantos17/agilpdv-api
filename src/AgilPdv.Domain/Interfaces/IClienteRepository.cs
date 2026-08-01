using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IClienteRepository
{
    Task<Cliente?> ObterPorIdAsync(long id, IDbTransaction? transaction = null);
    Task<Cliente?> ObterPorCpfCnpjAsync(string cpfCnpj, IDbTransaction? transaction = null);
    Task<IEnumerable<Cliente>> ObterPorIdsAsync(IEnumerable<long> ids, IDbTransaction? transaction = null);
    Task<IEnumerable<Cliente>> ObterTodosAsync();
    Task<IEnumerable<Cliente>> BuscarPorTermoAsync(string termo);
    Task<long> CriarAsync(Cliente cliente, IDbTransaction? transaction = null);
    Task<bool> AtualizarAsync(Cliente cliente, IDbTransaction? transaction = null);
    Task<bool> AtualizarSaldoDevedorAsync(long clienteId, decimal novoSaldo, IDbTransaction? transaction = null);
    Task<bool> AdicionarSaldoDevedorAsync(long clienteId, decimal valor, IDbTransaction? transaction = null);
    Task<bool> SubtrairSaldoDevedorAsync(long clienteId, decimal valor, IDbTransaction? transaction = null);
}