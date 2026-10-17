using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Application.DTOs.Usuarios;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using Mapster;

namespace AgilPdv.Application.Mappings;

public static class ConfiguracaoMapster
{
    public static void RegistrarMapeamentos()
    {



        TypeAdapterConfig<Produto, ProdutoResponseDto>
            .NewConfig()
            .Map(dest => dest.CategoriaDescricao, src => src.CategoriaDescricao);





        TypeAdapterConfig<Venda, VendaResponseDto>
            .NewConfig()
            .Map(dest => dest.DataHora, src => src.DataHora.ToLocalTime());


        TypeAdapterConfig<CriarVendaDto, Venda>
            .NewConfig()
            .Map(dest => dest.Status, src => StatusVenda.Concluida)
            .Map(dest => dest.DataHora, src => DateTime.UtcNow)
            .AfterMapping(dest =>
            {
                dest.Subtotal = dest.Itens.Sum(i => i.SubtotalItem);
                dest.Total = dest.Subtotal - dest.Desconto;
            });




        TypeAdapterConfig<ContaPagar, ContaPagarResponseDto>
            .NewConfig()
            .Map(dest => dest.NomeFornecedor, src => src.Fornecedor != null ? src.Fornecedor.NomeFantasia : null);




        TypeAdapterConfig<Usuario, UsuarioResponseDto>
            .NewConfig();

        TypeAdapterConfig<CriarUsuarioDto, Usuario>
            .NewConfig()
            .Map(dest => dest.Ativo, src => true)
            .Map(dest => dest.CriadoEm, src => DateTime.UtcNow)
            .Ignore(dest => dest.SenhaHash);
    }
}
