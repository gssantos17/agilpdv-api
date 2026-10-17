using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IVoucherRepository
{
    Task<IReadOnlyList<Voucher>> ObterTodosAsync();
    Task<Voucher?> ObterPorIdAsync(long id);
    Task<Voucher?> ObterPorCodigoAsync(string codigo, IDbTransaction? transaction = null, bool bloquear = false);
    Task<int> ContarUsosAsync(long voucherId, IDbTransaction? transaction = null);
    Task<long> CriarAsync(Voucher voucher);
    Task AtualizarAsync(Voucher voucher);
    Task RegistrarUsoAsync(long voucherId, long vendaId, string codigo, long? categoriaId, string categoriaDescricao, decimal percentual, decimal subtotalElegivel, decimal valorDesconto, long usuarioId, IDbTransaction transaction);
}
