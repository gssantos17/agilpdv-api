namespace AgilPdv.Application.Interfaces;

using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Usuarios;

public interface IUsuarioService
{
    Task<UsuarioResponseDto> ObterPorIdAsync(long id);
    Task<IEnumerable<UsuarioResponseDto>> ObterTodosAsync();
    Task<UsuarioResponseDto> CriarAsync(CriarUsuarioDto dto);
    Task AtualizarAsync(long id, AtualizarUsuarioDto dto);
    Task AlterarSenhaAsync(long id, AlterarSenhaUsuarioDto dto);
    Task AlterarStatusAsync(long id, AlterarStatusUsuarioDto dto);
}
