using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IRegraDescontoProdutoDomainService
{
    Task ValidarAsync(RegraDescontoProduto regra, long? idIgnorado = null);
}
