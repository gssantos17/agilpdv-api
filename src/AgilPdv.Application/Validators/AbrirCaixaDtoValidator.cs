using AgilPdv.Application.DTOs.Caixas;
using FluentValidation;

namespace AgilPdv.Application.Validators.Caixas;

public class AbrirCaixaDtoValidator : AbstractValidator<AbrirCaixaDto>
{
    public AbrirCaixaDtoValidator()
    {
        RuleFor(x => x.ValorAbertura)
            .GreaterThanOrEqualTo(0)
            .WithMessage("O valor de abertura de caixa não pode ser negativo.");
    }
}
