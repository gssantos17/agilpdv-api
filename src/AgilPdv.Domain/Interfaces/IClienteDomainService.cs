using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

/// <summary>
/// Interface para o serviço de domínio de Clientes, contendo regras de negócio e validações.
/// </summary>
public interface IClienteDomainService
{
    Task ValidarCriacaoAsync(Cliente cliente);
    Task ValidarAtualizacaoAsync(Cliente cliente);
    void ValidarAdicaoSaldoDevedor(Cliente cliente, decimal valor);
    void ValidarSubtraicaoSaldoDevedor(Cliente cliente, decimal valor);
    void ValidarNovoLimiteCredito(Cliente cliente, decimal novoLimite);
}