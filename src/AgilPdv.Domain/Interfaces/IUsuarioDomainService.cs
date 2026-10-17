using System.Threading.Tasks;

namespace AgilPdv.Domain.Interfaces;

public interface IUsuarioDomainService
{
    Task ValidarLoginDisponivelAsync(string login, long? usuarioIdIgnorado = null);
}
