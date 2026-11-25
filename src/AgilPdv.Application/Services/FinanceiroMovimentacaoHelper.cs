using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

internal static class FinanceiroMovimentacaoHelper
{
    public static Task RegistrarAsync(
        IFinanceiroRepository repository,
        TipoContaFinanceira tipoConta,
        long contaId,
        TipoEventoFinanceiro tipoEvento,
        decimal valor,
        string? observacao,
        long? usuarioId,
        decimal? saldoAnterior,
        decimal? saldoPosterior,
        short? statusAnterior,
        short? statusPosterior,
        ITransactionContext transaction)
    {
        return repository.RegistrarMovimentacaoFinanceiraAsync(
            new MovimentacaoFinanceira
            {
                TipoConta = (short)tipoConta,
                ContaId = contaId,
                TipoEvento = (short)tipoEvento,
                Valor = valor,
                Observacao = observacao,
                UsuarioId = usuarioId,
                SaldoAnterior = saldoAnterior,
                SaldoPosterior = saldoPosterior,
                StatusAnterior = statusAnterior,
                StatusPosterior = statusPosterior,
                DataHora = System.DateTime.UtcNow,
                Metadata = null
            },
            transaction);
    }
}
