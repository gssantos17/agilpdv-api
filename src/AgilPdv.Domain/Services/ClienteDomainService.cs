using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public class ClienteDomainService : IClienteDomainService
{
    private readonly IClienteRepository _clienteRepository;

    public ClienteDomainService(IClienteRepository clienteRepository)
    {
        _clienteRepository = clienteRepository;
    }

    public async Task ValidarCriacaoAsync(Cliente cliente)
    {
        if (string.IsNullOrWhiteSpace(cliente.Nome))
        {
            throw new RegraDeNegocioException("O nome do cliente é obrigatório.");
        }

        if (cliente.LimiteCredito < 0)
        {
            throw new RegraDeNegocioException("O limite de crédito não pode ser negativo.");
        }

        if (cliente.SaldoDevedor < 0)
        {
            throw new RegraDeNegocioException("O saldo devedor inicial não pode ser negativo.");
        }

        if (!string.IsNullOrWhiteSpace(cliente.CpfCnpj))
        {
            var clienteExistente = await _clienteRepository.ObterPorCpfCnpjAsync(cliente.CpfCnpj);

            if (clienteExistente is not null)
            {
                throw new RegraDeNegocioException($"Já existe um cliente cadastrado com o CPF/CNPJ '{cliente.CpfCnpj}'.");
            }
        }
    }

    public async Task ValidarAtualizacaoAsync(Cliente cliente)
    {
        if (string.IsNullOrWhiteSpace(cliente.Nome))
        {
            throw new RegraDeNegocioException("O nome do cliente é obrigatório.");
        }

        if (cliente.LimiteCredito < 0)
        {
            throw new RegraDeNegocioException("O limite de crédito não pode ser negativo.");
        }

        if (!string.IsNullOrWhiteSpace(cliente.CpfCnpj))
        {
            var clienteExistente = await _clienteRepository.ObterPorCpfCnpjAsync(cliente.CpfCnpj);

            if (clienteExistente is not null && clienteExistente.Id != cliente.Id)
            {
                throw new RegraDeNegocioException($"Já existe outro cliente cadastrado com o CPF/CNPJ '{cliente.CpfCnpj}'.");
            }
        }
    }

    public void ValidarAdicaoSaldoDevedor(Cliente cliente, decimal valor)
    {
        if (valor <= 0)
        {
            throw new RegraDeNegocioException("O valor a ser adicionado ao saldo devedor deve ser maior que zero.");
        }

        var novoSaldoDevedor = cliente.SaldoDevedor + valor;

        if (cliente.LimiteCredito <= 0)
        {
            throw new RegraDeNegocioException(
                $"O cliente '{cliente.Nome}' não possui crédito habilitado. Defina um limite maior que zero para permitir vendas a prazo.");
        }

        if (novoSaldoDevedor > cliente.LimiteCredito)
        {
            throw new RegraDeNegocioException(
                $"A operação excede o limite de crédito do cliente '{cliente.Nome}'. " +
                $"Limite: {cliente.LimiteCredito:C}, Saldo Devedor Atual: {cliente.SaldoDevedor:C}, Valor Tentado: {valor:C}."
            );
        }
    }

    public void ValidarSubtraicaoSaldoDevedor(Cliente cliente, decimal valor)
    {
        if (valor <= 0)
        {
            throw new RegraDeNegocioException("O valor a ser subtraído do saldo devedor deve ser maior que zero.");
        }

        if (valor > cliente.SaldoDevedor)
        {
            throw new RegraDeNegocioException(
                $"O valor informado ({valor:C}) é maior do que o saldo devedor atual do cliente ({cliente.SaldoDevedor:C})."
            );
        }
    }

    public void ValidarNovoLimiteCredito(Cliente cliente, decimal novoLimite)
    {
        if (novoLimite < 0)
        {
            throw new RegraDeNegocioException("O limite de crédito não pode ser negativo.");
        }

        if (novoLimite > 0 && cliente.SaldoDevedor > novoLimite)
        {
            throw new RegraDeNegocioException(
                $"O novo limite ({novoLimite:C}) não pode ser inferior ao saldo devedor atual do cliente ({cliente.SaldoDevedor:C})."
            );
        }
    }
}
