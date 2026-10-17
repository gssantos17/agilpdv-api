using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface IUsuarioRepository
{
    Task<long> CriarAsync(Usuario usuario);
    Task<Usuario?> ObterPorIdAsync(long id);
    Task<Usuario?> ObterPorLoginAsync(string login);
    Task<IEnumerable<Usuario>> ObterTodosAsync();
    Task AtualizarAsync(Usuario usuario);
    Task<bool> AlterarSenhaAsync(long id, string novaSenhaHash);
    Task<bool> AlterarStatusAsync(long id, bool ativo);
}
