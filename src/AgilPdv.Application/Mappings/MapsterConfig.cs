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

        // Mapeamento dos Itens (calcula o SubtotalItem automaticamente)
        TypeAdapterConfig<CriarItemVendaDto, ItemVenda>
            .NewConfig()
            .Map(dest => dest.SubtotalItem, src => src.Quantidade * src.PrecoUnitario);

        // Mapeamento da Venda (preenche status, data/hora e calcula subtotal e total)
        TypeAdapterConfig<CriarVendaDto, Venda>
            .NewConfig()
            .Map(dest => dest.Status, src => StatusVenda.Concluida)
            .Map(dest => dest.DataHora, src => DateTime.UtcNow)
            .AfterMapping(dest =>
            {
                dest.Subtotal = dest.Itens.Sum(i => i.SubtotalItem);
                dest.Total = dest.Subtotal - dest.Desconto;
            });
    }
}