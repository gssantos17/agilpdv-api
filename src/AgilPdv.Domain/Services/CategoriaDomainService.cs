using System.Threading.Tasks;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public class CategoriaDomainService : ICategoriaDomainService
{
    private readonly ICategoriaRepository _categoriaRepository;

    public CategoriaDomainService(ICategoriaRepository categoriaRepository)
    {
        _categoriaRepository = categoriaRepository;
    }

    public async Task<string> ValidarDescricaoAsync(string descricao, long? categoriaIdIgnorado = null)
    {
        var descricaoNormalizada = descricao?.Trim() ?? string.Empty;
        if (descricaoNormalizada.Length == 0)
            throw new RegraDeNegocioException("A descrição da categoria é obrigatória.");
        if (descricaoNormalizada.Length > 100)
            throw new RegraDeNegocioException("A descrição não pode exceder 100 caracteres.");
        if (await _categoriaRepository.ExisteDescricaoAsync(descricaoNormalizada, categoriaIdIgnorado))
            throw new RegraDeNegocioException($"Já existe uma categoria cadastrada com a descrição '{descricaoNormalizada}'.");

        return descricaoNormalizada;
    }

    public async Task ValidarExclusaoAsync(long categoriaId)
    {
        if (await _categoriaRepository.EstaEmUsoAsync(categoriaId))
            throw new RegraDeNegocioException("Esta categoria está vinculada a produtos ou vouchers e não pode ser excluída.");
    }
}
