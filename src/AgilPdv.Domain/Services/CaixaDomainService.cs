using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public class CaixaDomainService : ICaixaDomainService
{
    public void ValidarAbertura(Caixa? caixaAbertoAtual, decimal valorAbertura)
    {
        if (caixaAbertoAtual is not null)
        {
            throw new RegraDeNegocioException("Já existe um caixa aberto para este usuário.");
        }

        if (valorAbertura < 0)
        {
            throw new RegraDeNegocioException("O valor de abertura do caixa não pode ser negativo.");
        }
    }

    public void ValidarFechamento(Caixa? caixaAtual, decimal valorFechamentoInformado)
    {
        if (caixaAtual is null)
        {
            throw new NaoEncontradoException("Caixa não encontrado.");
        }

        if (caixaAtual.Status != StatusCaixa.Aberto)
        {
            throw new RegraDeNegocioException("Apenas caixas com status 'Aberto' podem ser fechados.");
        }

        if (valorFechamentoInformado < 0)
        {
            throw new RegraDeNegocioException("O valor informado no fechamento do caixa não pode ser negativo.");
        }
    }

    public void ValidarMovimentacao(Caixa? caixaAtual, TipoMovimentacaoCaixa tipo, decimal valor)
    {
        if (caixaAtual is null)
        {
            throw new NaoEncontradoException("Caixa não encontrado.");
        }

        if (caixaAtual.Status != StatusCaixa.Aberto)
        {
            throw new RegraDeNegocioException("Não é possível realizar movimentações em um caixa fechado.");
        }

        if (valor <= 0)
        {
            throw new RegraDeNegocioException("O valor da movimentação deve ser maior que zero.");
        }
    }
}
