using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Categorias;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using Mapster;

namespace AgilPdv.Application.Services;

public class CategoriaService : ICategoriaService
{
    private readonly ICategoriaRepository _categoriaRepository;
    private readonly ICategoriaDomainService _categoriaDomainService;

    public CategoriaService(ICategoriaRepository categoriaRepository, ICategoriaDomainService categoriaDomainService)
    {
        _categoriaRepository = categoriaRepository;
        _categoriaDomainService = categoriaDomainService;
    }

    public async Task<IEnumerable<CategoriaResponseDto>> ObterTodasAsync()
    {
        var categorias = await _categoriaRepository.ObterTodasAsync();
        return categorias.Adapt<IEnumerable<CategoriaResponseDto>>();
    }

    public async Task<CategoriaResponseDto> ObterPorIdAsync(long id)
    {
        var categoria = await ObterObrigatoriaAsync(id);
        return categoria.Adapt<CategoriaResponseDto>();
    }

    public async Task<CategoriaResponseDto> CriarAsync(CategoriaRequestDto dto)
    {
        var descricao = await _categoriaDomainService.ValidarDescricaoAsync(dto.Descricao);

        var id = await _categoriaRepository.CriarAsync(new Categoria { Descricao = descricao });
        return (await ObterObrigatoriaAsync(id)).Adapt<CategoriaResponseDto>();
    }

    public async Task AtualizarAsync(long id, CategoriaRequestDto dto)
    {
        var categoria = await ObterObrigatoriaAsync(id);
        var descricao = await _categoriaDomainService.ValidarDescricaoAsync(dto.Descricao, id);

        categoria.Descricao = descricao;
        await _categoriaRepository.AtualizarAsync(categoria);
    }

    public async Task ExcluirAsync(long id)
    {
        await ObterObrigatoriaAsync(id);
        await _categoriaDomainService.ValidarExclusaoAsync(id);

        await _categoriaRepository.ExcluirAsync(id);
    }

    private async Task<Categoria> ObterObrigatoriaAsync(long id)
    {
        var categoria = await _categoriaRepository.ObterPorIdAsync(id);
        return categoria ?? throw new NaoEncontradoException($"Categoria com ID '{id}' não foi encontrada.");
    }

}
