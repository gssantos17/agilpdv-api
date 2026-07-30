using AgilPdv.Application.DTOs.Vendas;
using FluentValidation;

namespace AgilPdv.Application.Validators.Vendas;

public class CriarItemVendaDtoValidator : AbstractValidator<CriarItemVendaDto>
{
    public CriarItemVendaDtoValidator()
    {
        RuleFor(x => x.ProdutoId)
            .GreaterThan(0).WithMessage("O produto informado é inválido.");

        RuleFor(x => x.Quantidade)
            .GreaterThan(0).WithMessage("A quantidade do item deve ser maior que zero.");

        RuleFor(x => x.PrecoUnitario)
            .GreaterThan(0).WithMessage("O preço unitário do item deve ser maior que zero.");
    }
}