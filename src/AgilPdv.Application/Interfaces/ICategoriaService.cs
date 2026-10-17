using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Categorias;

namespace AgilPdv.Application.Interfaces;

public interface ICategoriaService
{
    Task<IEnumerable<CategoriaResponseDto>> ObterTodasAsync();
    Task<CategoriaResponseDto> ObterPorIdAsync(long id);
    Task<CategoriaResponseDto> CriarAsync(CategoriaRequestDto dto);
    Task AtualizarAsync(long id, CategoriaRequestDto dto);
    Task ExcluirAsync(long id);
}
