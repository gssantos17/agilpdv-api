using AgilPdv.Application.DTOs.Estoques;
using AgilPdv.Domain.Enums;
using FluentValidation;

namespace AgilPdv.Application.Validators.Estoques;

public class SaidaEstoqueDtoValidator : AbstractValidator<SaidaEstoqueDto>
{
    private static readonly TipoMovimentacaoEstoque[] TiposSaidaPermitidos =
    [
        TipoMovimentacaoEstoque.SaidaPorVenda,
        TipoMovimentacaoEstoque.AjustePorPerdaAvaria
    ];

    public SaidaEstoqueDtoValidator()
    {
        RuleFor(x => x.Quantidade)
            .GreaterThan(0).WithMessage("A quantidade de saída deve ser maior que zero.");

        RuleFor(x => x.Tipo)
            .Must(tipo => TiposSaidaPermitidos.Contains(tipo))
            .WithMessage("O tipo de movimentação não é válido para saída de estoque.");

        RuleFor(x => x.Observacao)
            .MaximumLength(250).WithMessage("A observação deve ter no máximo 250 caracteres.");
    }
}
