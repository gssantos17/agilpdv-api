using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Domain.Enums;
using FluentValidation;

namespace AgilPdv.Application.Validators.Estoques;

public class EntradaEstoqueDtoValidator : AbstractValidator<EntradaEstoqueDto>
{
    private static readonly TipoMovimentacaoEstoque[] TiposEntradaPermitidos =
    [
        TipoMovimentacaoEstoque.EntradaPorCompra,
        TipoMovimentacaoEstoque.EntradaPorCancelamentoVenda
    ];

    public EntradaEstoqueDtoValidator()
    {
        RuleFor(x => x.Quantidade)
            .GreaterThan(0).WithMessage("A quantidade de entrada deve ser maior que zero.");

        RuleFor(x => x.Tipo)
            .Must(tipo => TiposEntradaPermitidos.Contains(tipo))
            .WithMessage("O tipo de movimentação não é válido para entrada de estoque.");

        RuleFor(x => x.NovoPrecoCusto)
            .GreaterThanOrEqualTo(0).When(x => x.NovoPrecoCusto.HasValue)
            .WithMessage("O novo preço de custo não pode ser negativo.");

        RuleFor(x => x.NovoPrecoVenda)
            .GreaterThan(0).When(x => x.NovoPrecoVenda.HasValue)
            .WithMessage("O novo preço de venda deve ser maior que zero.");

        RuleFor(x => x)
            .Must(x => x.NovoPrecoVenda >= x.NovoPrecoCusto)
            .When(x => x.NovoPrecoVenda.HasValue && x.NovoPrecoCusto.HasValue)
            .WithMessage("O novo preço de venda não pode ser menor que o novo preço de custo.")
            .WithName("NovoPrecoVenda");

        RuleFor(x => x.Observacao)
            .MaximumLength(250).WithMessage("A observação deve ter no máximo 250 caracteres.");
    }
}
