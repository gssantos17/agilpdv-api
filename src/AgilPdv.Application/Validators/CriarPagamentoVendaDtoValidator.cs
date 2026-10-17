using AgilPdv.Application.DTOs.Vendas;
using FluentValidation;

namespace AgilPdv.Application.Validators.Vendas;

public class CriarPagamentoVendaDtoValidator : AbstractValidator<CriarPagamentoVendaDto>
{
    public CriarPagamentoVendaDtoValidator()
    {
        RuleFor(x => x.FormaPagamento)
            .IsInEnum().WithMessage("A forma de pagamento informada é inválida.");

        RuleFor(x => x.Valor)
            .GreaterThan(0).WithMessage("O valor do pagamento deve ser maior que zero.");
    }
}
