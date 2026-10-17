using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;




public interface IClienteDomainService
{
    Task ValidarCriacaoAsync(Cliente cliente);
    Task ValidarAtualizacaoAsync(Cliente cliente);
    void ValidarAdicaoSaldoDevedor(Cliente cliente, decimal valor);
    void ValidarSubtraicaoSaldoDevedor(Cliente cliente, decimal valor);
    void ValidarNovoLimiteCredito(Cliente cliente, decimal novoLimite);
}
