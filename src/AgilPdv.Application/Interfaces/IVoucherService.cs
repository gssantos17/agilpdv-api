using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vouchers;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Interfaces;

public interface IVoucherService
{
    Task<IReadOnlyList<VoucherResponseDto>> ObterTodosAsync();
    Task<VoucherResponseDto> ObterPorIdAsync(long id);
    Task<VoucherResponseDto> CriarAsync(CriarVoucherDto dto, long usuarioId);
    Task AtualizarAsync(long id, AtualizarVoucherDto dto);
    Task<VoucherAplicacaoResponseDto> ValidarAsync(ValidarVoucherDto dto);
    Task<VoucherAplicacaoResponseDto> PrepararAplicacaoAsync(
        string codigo,
        IEnumerable<ItemVenda> itens,
        IDictionary<long, Produto> produtos,
        IEnumerable<FormaPagamento> formasPagamento,
        ITransactionContext transaction);
    Task RegistrarUsoAsync(VoucherAplicacaoResponseDto aplicacao, long vendaId, long usuarioId, ITransactionContext transaction);
}
