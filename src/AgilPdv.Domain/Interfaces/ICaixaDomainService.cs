using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Interfaces;

public interface ICaixaDomainService
{
    void ValidarAbertura(Caixa? caixaAbertoAtual, decimal valorAbertura);
    void ValidarFechamento(Caixa? caixaAtual, decimal valorFechamentoInformado);
    void ValidarMovimentacao(Caixa? caixaAtual, TipoMovimentacaoCaixa tipo, decimal valor);
}
