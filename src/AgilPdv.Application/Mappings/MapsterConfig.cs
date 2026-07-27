using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Domain.Entities;
using Mapster;

namespace AgilPdv.Application.Mappings;

public static class MapsterConfig
{
    public static void RegistrarMapeamentos()
    {
        TypeAdapterConfig<Produto, ProdutoResponseDto>
            .NewConfig()
            .Map(dest => dest.CategoriaDescricao, src => src.CategoriaDescricao);
    }
}