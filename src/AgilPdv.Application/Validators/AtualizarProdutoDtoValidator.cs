using AgilPdv.Application.DTOs.Produtos;
using FluentValidation;

namespace AgilPdv.Application.Validators.Produtos;

public class AtualizarProdutoDtoValidator : AbstractValidator<AtualizarProdutoDto>
{
    public AtualizarProdutoDtoValidator()
    {
        RuleFor(x => x.Nome)
            .NotEmpty().WithMessage("O nome do produto é obrigatório.")
            .Length(2, 150).WithMessage("O nome do produto deve ter entre 2 e 150 caracteres.");

        RuleFor(x => x.CodigoBarras)
            .MaximumLength(14).WithMessage("O código de barras deve ter no máximo 14 caracteres.")
            .Matches(@"^[0-9]+$").When(x => !string.IsNullOrEmpty(x.CodigoBarras))
            .WithMessage("O código de barras deve conter apenas números.");

        RuleFor(x => x.CategoriaId)
            .GreaterThan(0).WithMessage("A categoria informada é inválida.");

        RuleFor(x => x.PrecoCusto)
            .GreaterThanOrEqualTo(0).WithMessage("O preço de custo não pode ser negativo.");

        RuleFor(x => x.PrecoVenda)
            .GreaterThan(0).WithMessage("O preço de venda deve ser maior que zero.")
            .GreaterThanOrEqualTo(x => x.PrecoCusto)
            .WithMessage("O preço de venda não pode ser menor que o preço de custo.");

        RuleFor(x => x.UnidadeMedida)
            .IsInEnum().WithMessage("A unidade de medida informada é inválida.");

        RuleFor(x => x.EstoqueAtual)
            .GreaterThanOrEqualTo(0).WithMessage("O estoque não pode ser negativo.");

        RuleFor(x => x.EstoqueMinimo)
            .GreaterThanOrEqualTo(0).WithMessage("O estoque mínimo não pode ser negativo.");

        // Regras Fiscais
        RuleFor(x => x.Ncm)
            .Matches(@"^\d{8}$").When(x => !string.IsNullOrWhiteSpace(x.Ncm))
            .WithMessage("O NCM deve conter exatamente 8 dígitos numéricos.");

        RuleFor(x => x.Cest)
            .Matches(@"^\d{7}$").When(x => !string.IsNullOrWhiteSpace(x.Cest))
            .WithMessage("O CEST deve conter exatamente 7 dígitos numéricos.");

        RuleFor(x => x.CfopPadrao)
            .Matches(@"^\d{4}$").When(x => !string.IsNullOrWhiteSpace(x.CfopPadrao))
            .WithMessage("O CFOP padrão deve conter exatamente 4 dígitos numéricos.");

        RuleFor(x => x.Origem)
            .Matches(@"^[0-8]$").When(x => !string.IsNullOrWhiteSpace(x.Origem))
            .WithMessage("A origem deve ser um código numérico de 0 a 8.");
    }
}