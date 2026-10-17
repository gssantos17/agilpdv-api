using System;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public class FinanceiroDomainService : IFinanceiroDomainService
{
    private readonly IClienteRepository _clienteRepository;
    private readonly IFornecedorRepository _fornecedorRepository;

    public FinanceiroDomainService(
        IClienteRepository clienteRepository,
        IFornecedorRepository fornecedorRepository)
    {
        _clienteRepository = clienteRepository;
        _fornecedorRepository = fornecedorRepository;
    }

    #region Contas a Receber

    public async Task ValidarCriacaoContaReceberAsync(ContaReceber conta)
    {
        if (conta.ValorTotal <= 0)
        {
            throw new RegraDeNegocioException("O valor total da conta a receber deve ser maior que zero.");
        }

        if (conta.ClienteId <= 0)
        {
            throw new RegraDeNegocioException("A conta a receber deve estar vinculada a um cliente válido.");
        }

        var cliente = await _clienteRepository.ObterPorIdAsync(conta.ClienteId);
        if (cliente is null)
        {
            throw new RegraDeNegocioException($"Cliente com ID {conta.ClienteId} não foi encontrado.");
        }

        if (cliente.LimiteCredito <= 0)
        {
            throw new RegraDeNegocioException(
                $"O cliente '{cliente.Nome}' não possui crédito habilitado. Defina um limite maior que zero para permitir contas a receber.");
        }

        if (cliente.SaldoDevedor + conta.ValorTotal > cliente.LimiteCredito)
        {
            throw new RegraDeNegocioException(
                $"A conta a receber excede o limite de crédito disponível do cliente '{cliente.Nome}'.");
        }

        if (conta.DataVencimento == default)
        {
            throw new RegraDeNegocioException("A data de vencimento da conta a receber é obrigatória.");
        }
    }

    public void ValidarPagamentoContaReceber(ContaReceber conta, decimal valorASerPago)
    {
        if (conta.Status == StatusContaReceber.Quitado)
        {
            throw new RegraDeNegocioException($"A conta a receber nº {conta.Id} já se encontra quitada.");
        }

        if (conta.Status == StatusContaReceber.Cancelada)
        {
            throw new RegraDeNegocioException($"A conta a receber nº {conta.Id} está cancelada e não pode receber pagamentos.");
        }

        if (valorASerPago <= 0)
        {
            throw new RegraDeNegocioException("O valor do pagamento deve ser maior que zero.");
        }

        var saldoRestante = conta.ValorTotal - conta.ValorPago;
        if (valorASerPago > saldoRestante)
        {
            throw new RegraDeNegocioException($"O valor do pagamento (R$ {valorASerPago:N2}) é superior ao saldo devedor restante (R$ {saldoRestante:N2}).");
        }
    }

    #endregion

    #region Contas a Pagar

    public async Task ValidarCriacaoContaPagarAsync(ContaPagar conta)
    {
        if (string.IsNullOrWhiteSpace(conta.Descricao))
        {
            throw new RegraDeNegocioException("A descrição da conta a pagar é obrigatória.");
        }

        if (conta.Valor <= 0)
        {
            throw new RegraDeNegocioException("O valor da conta a pagar deve ser maior que zero.");
        }

        if (conta.DataVencimento == default)
        {
            throw new RegraDeNegocioException("A data de vencimento da conta a pagar é obrigatória.");
        }

        if (conta.FornecedorId.HasValue)
        {
            var fornecedor = await _fornecedorRepository.ObterPorIdAsync(conta.FornecedorId.Value);
            if (fornecedor is null)
            {
                throw new RegraDeNegocioException($"Fornecedor com ID {conta.FornecedorId.Value} não foi encontrado.");
            }
        }
    }

    public void ValidarBaixaContaPagar(ContaPagar conta, Caixa? caixaAberto = null)
    {
        if (conta.Status == StatusContaPagar.Quitado)
        {
            throw new RegraDeNegocioException($"A conta a pagar nº {conta.Id} já se encontra quitada.");
        }

        if (conta.OrigemPagamento == OrigemPagamento.Caixa)
        {
            if (caixaAberto is null)
            {
                throw new RegraDeNegocioException("É necessário um caixa aberto para realizar o pagamento com origem no Caixa.");
            }
        }
    }

    #endregion
}
