using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IClienteRepository
{
    Task<long> CriarAsync(Cliente cliente);
    Task<Cliente?> ObterPorIdAsync(long id);
    Task<Cliente?> ObterPorCpfCnpjAsync(string cpfCnpj);
    Task<IEnumerable<Cliente>> BuscarPorTermoAsync(string termo);
    Task AtualizarAsync(Cliente cliente);
    Task<bool> AdicionarSaldoDevedorAsync(long id, decimal valor, IDbTransaction? transaction = null);
    Task<bool> SubtrairSaldoDevedorAsync(long id, decimal valor, IDbTransaction? transaction = null);
}