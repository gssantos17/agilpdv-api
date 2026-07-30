using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Application.DTOs.Vendas;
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

        // Converte a DataHora em UTC para a Hora Local ao gerar a resposta de Venda
        TypeAdapterConfig<Venda, VendaResponseDto>
            .NewConfig()
            .Map(dest => dest.DataHora, src => src.DataHora.ToLocalTime());
    }
}