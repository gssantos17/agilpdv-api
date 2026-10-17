using System.Threading.Tasks;

namespace AgilPdv.Domain.Interfaces;

public interface ICategoriaDomainService
{
    Task<string> ValidarDescricaoAsync(string descricao, long? categoriaIdIgnorado = null);
    Task ValidarExclusaoAsync(long categoriaId);
}
