using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.QueryParams;

namespace AgilPdv.Domain.Interfaces;

public interface IClienteRepository
{
    Task<Cliente?> ObterPorIdAsync(long id, ITransactionContext? transaction = null);
    Task<Cliente?> ObterPorCpfCnpjAsync(string cpfCnpj, ITransactionContext? transaction = null);
    Task<IEnumerable<Cliente>> ObterPorIdsAsync(IEnumerable<long> ids, ITransactionContext? transaction = null);
    Task<IEnumerable<Cliente>> ObterTodosAsync();
    Task<(IEnumerable<Cliente> Itens, int TotalRegistros)> ObterTodosAsync(ClienteQueryParams queryParams);
    Task<IEnumerable<Cliente>> BuscarPorTermoAsync(string termo);
    Task<(IEnumerable<MovimentacaoSaldoCliente> Itens, int TotalRegistros)> ObterMovimentacoesSaldoAsync(long clienteId, int pagina = 1, int limite = 20);
    Task<(IEnumerable<MovimentacaoSaldoCliente> Itens, int TotalRegistros)> ObterMovimentacoesAsync(AgilPdv.Domain.QueryParams.MovimentacaoQueryParams queryParams);
    Task<long> CriarAsync(Cliente cliente, ITransactionContext? transaction = null);
    Task<bool> AtualizarAsync(Cliente cliente, ITransactionContext? transaction = null);
    Task<bool> AtualizarSaldoDevedorAsync(long clienteId, decimal novoSaldo, ITransactionContext? transaction = null);
    Task<bool> AdicionarSaldoDevedorAsync(long clienteId, decimal valor, ITransactionContext? transaction = null);
    Task<bool> SubtrairSaldoDevedorAsync(long clienteId, decimal valor, ITransactionContext? transaction = null);
    Task RegistrarMovimentacaoSaldoAsync(
        long clienteId,
        long usuarioId,
        decimal valor,
        TipoMovimentacaoSaldo tipo,
        string? observacao,
        decimal saldoAnterior,
        decimal saldoPosterior,
        ITransactionContext? transaction = null);
}
