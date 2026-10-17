using System.Threading.Tasks;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public sealed class UsuarioDomainService : IUsuarioDomainService
{
    private readonly IUsuarioRepository _usuarioRepository;

    public UsuarioDomainService(IUsuarioRepository usuarioRepository)
    {
        _usuarioRepository = usuarioRepository;
    }

    public async Task ValidarLoginDisponivelAsync(string login, long? usuarioIdIgnorado = null)
    {
        var usuarioExistente = await _usuarioRepository.ObterPorLoginAsync(login);
        if (usuarioExistente is not null && usuarioExistente.Id != usuarioIdIgnorado)
        {
            throw new RegraDeNegocioException(
                $"O login '{login}' já está sendo utilizado por outro usuário.");
        }
    }
}
