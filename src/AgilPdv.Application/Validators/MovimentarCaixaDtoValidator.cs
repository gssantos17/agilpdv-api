using AgilPdv.Application.DTOs.Caixas;
using FluentValidation;

namespace AgilPdv.Application.Validators.Caixas;

public class MovimentarCaixaDtoValidator : AbstractValidator<MovimentarCaixaDto>
{
    public MovimentarCaixaDtoValidator()
    {
        RuleFor(x => x.Tipo)
            .IsInEnum().WithMessage("O tipo de movimentação informado é inválido.");

        RuleFor(x => x.Valor)
            .GreaterThan(0).WithMessage("O valor da movimentação deve ser maior que zero.");

        RuleFor(x => x.FormaPagamento)
            .IsInEnum().WithMessage("A forma de pagamento informada é inválida.");

        RuleFor(x => x.Observacao)
            .MaximumLength(250).WithMessage("A observação deve ter no máximo 250 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.Observacao));
    }
}
