using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Domain.Interfaces;

public interface IVoucherDomainService
{
    Task ValidarConfiguracaoAsync(Voucher voucher, long? voucherIdIgnorado = null);
    void ValidarPercentualMaximo(Voucher voucher, decimal percentualMaximo);
    Task ValidarLimiteUsosAsync(long voucherId, int? limiteUsos);
    Task<Voucher> ObterVoucherValidoAsync(string codigo, IDbTransaction? transaction = null);
    void ValidarItens(IEnumerable<ItemVoucher> itens);
    void ValidarFormasPagamento(Voucher voucher, IEnumerable<FormaPagamento> formasPagamento);
    ResultadoCalculoVoucher CalcularAplicacao(
        Voucher voucher,
        IEnumerable<ItemVoucher> itens,
        IDictionary<long, Produto> produtos);
}
