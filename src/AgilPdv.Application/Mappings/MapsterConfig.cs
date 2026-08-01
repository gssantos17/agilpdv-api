using AgilPdv.Application.DTOs.Financeiro;
using AgilPdv.Application.DTOs.Produtos;
using AgilPdv.Application.DTOs.Usuarios; // Import dos DTOs de Usuário
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Domain.Entities;
using Mapster;

namespace AgilPdv.Application.Mappings;

public static class MapsterConfig
{
    public static void RegistrarMapeamentos()
    {
        // ==========================================
        // PRODUTOS
        // ==========================================
        TypeAdapterConfig<Produto, ProdutoResponseDto>
            .NewConfig()
            .Map(dest => dest.CategoriaDescricao, src => src.CategoriaDescricao);

        // ==========================================
        // VENDAS
        // ==========================================
        // Converte a DataHora em UTC para a Hora Local ao gerar a resposta de Venda
        TypeAdapterConfig<Venda, VendaResponseDto>
            .NewConfig()
            .Map(dest => dest.DataHora, src => src.DataHora.ToLocalTime());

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

        // ==========================================
        // FINANCEIRO
        // ==========================================
        TypeAdapterConfig<ContaPagar, ContaPagarResponseDto>
            .NewConfig()
            .Map(dest => dest.NomeFornecedor, src => src.Fornecedor != null ? src.Fornecedor.NomeFantasia : null);

        // ==========================================
        // USUÁRIOS
        // ==========================================
        TypeAdapterConfig<Usuario, UsuarioResponseDto>
            .NewConfig();

        TypeAdapterConfig<CriarUsuarioDto, Usuario>
            .NewConfig()
            .Map(dest => dest.Ativo, src => true)
            .Map(dest => dest.CriadoEm, src => DateTime.UtcNow)
            .Ignore(dest => dest.SenhaHash); // A senha é gerada/criptografada no Service
    }
}