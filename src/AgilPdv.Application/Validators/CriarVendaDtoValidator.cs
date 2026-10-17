using AgilPdv.Application.DTOs.Vendas;
using FluentValidation;

namespace AgilPdv.Application.Validators.Vendas;

public class CriarVendaDtoValidator : AbstractValidator<CriarVendaDto>
{
    public CriarVendaDtoValidator()
    {
        RuleFor(x => x.CaixaId)
            .GreaterThan(0).WithMessage("O caixa informado é inválido.");

        RuleFor(x => x.UsuarioId)
            .GreaterThan(0).WithMessage("O usuário informado é inválido.");

        RuleFor(x => x.ClienteId)
            .GreaterThan(0).When(x => x.ClienteId.HasValue)
            .WithMessage("O cliente informado é inválido.");

        RuleFor(x => x.VoucherCodigo)
            .MaximumLength(50).WithMessage("O código do voucher deve ter no máximo 50 caracteres.");

        RuleFor(x => x.Itens)
            .NotEmpty().WithMessage("A venda deve conter pelo menos um item.");

        RuleForEach(x => x.Itens)
            .SetValidator(new CriarItemVendaDtoValidator());

        RuleFor(x => x.Pagamentos)
            .NotEmpty().WithMessage("A venda deve conter pelo menos um pagamento.");

        RuleForEach(x => x.Pagamentos)
            .SetValidator(new CriarPagamentoVendaDtoValidator());
    }
}
