using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Helpers;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public sealed class VoucherDomainService : IVoucherDomainService
{
    private static readonly Regex CodigoValido = new("^[A-Z0-9][A-Z0-9_-]{2,49}$", RegexOptions.Compiled);
    private readonly IVoucherRepository _voucherRepository;
    private readonly ICategoriaRepository _categoriaRepository;

    public VoucherDomainService(
        IVoucherRepository voucherRepository,
        ICategoriaRepository categoriaRepository)
    {
        _voucherRepository = voucherRepository;
        _categoriaRepository = categoriaRepository;
    }

    public async Task ValidarConfiguracaoAsync(Voucher voucher, long? voucherIdIgnorado = null)
    {
        voucher.Codigo = NormalizarCodigo(voucher.Codigo);

        if (voucher.CategoriaId.HasValue &&
            (voucher.CategoriaId.Value <= 0 || !await _categoriaRepository.ExisteAsync(voucher.CategoriaId.Value)))
            throw new RegraDeNegocioException("Selecione uma categoria válida para o voucher.");

        if (voucher.Percentual <= 0 || voucher.Percentual > 100)
            throw new RegraDeNegocioException("O percentual do voucher deve ser maior que 0 e menor ou igual a 100.");

        if (voucher.ValidoDe.HasValue && voucher.ValidoAte.HasValue &&
            NormalizarUtc(voucher.ValidoDe.Value) > NormalizarUtc(voucher.ValidoAte.Value))
            throw new RegraDeNegocioException("O início da validade não pode ser posterior ao fim.");

        if (voucher.LimiteUsos.HasValue && voucher.LimiteUsos.Value <= 0)
            throw new RegraDeNegocioException("O limite máximo de utilizações deve ser maior que zero ou ficar vazio para ilimitado.");

        var formasPagamento = voucher.FormasPagamento ?? Array.Empty<int>();
        if (formasPagamento.Length == 0 || formasPagamento.Any(forma => !Enum.IsDefined((FormaPagamento)forma)))
            throw new RegraDeNegocioException("Selecione ao menos uma forma de pagamento válida para o voucher.");

        var voucherComCodigo = await _voucherRepository.ObterPorCodigoAsync(voucher.Codigo);
        if (voucherComCodigo is not null && voucherComCodigo.Id != voucherIdIgnorado)
            throw new RegraDeNegocioException($"Já existe um voucher cadastrado com o código '{voucher.Codigo}'.");
    }

    public void ValidarPercentualMaximo(Voucher voucher, decimal percentualMaximo)
    {
        if (voucher.Percentual > percentualMaximo)
            throw new RegraDeNegocioException($"O desconto do voucher excede o limite configurado de {percentualMaximo:0.##}%.");
    }

    public async Task ValidarLimiteUsosAsync(long voucherId, int? limiteUsos)
    {
        if (!limiteUsos.HasValue)
            return;

        var quantidadeUsos = await _voucherRepository.ContarUsosAsync(voucherId);
        if (limiteUsos.Value < quantidadeUsos)
            throw new RegraDeNegocioException("O limite de usos não pode ser menor que a quantidade já utilizada.");
    }

    public async Task<Voucher> ObterVoucherValidoAsync(string codigo, IDbTransaction? transaction = null)
    {
        var codigoNormalizado = NormalizarCodigo(codigo);
        var voucher = await _voucherRepository.ObterPorCodigoAsync(
                codigoNormalizado,
                transaction,
                bloquear: transaction is not null)
            ?? throw new RegraDeNegocioException("Voucher não encontrado ou indisponível.");

        var agora = DateTime.UtcNow;
        if (!voucher.Ativo ||
            (voucher.ValidoDe.HasValue && agora < NormalizarUtc(voucher.ValidoDe.Value)) ||
            (voucher.ValidoAte.HasValue && agora > NormalizarUtc(voucher.ValidoAte.Value)))
            throw new RegraDeNegocioException("Este voucher está fora do período de validade ou inativo.");

        var quantidadeUsos = await _voucherRepository.ContarUsosAsync(voucher.Id, transaction);
        if (voucher.LimiteUsos.HasValue && quantidadeUsos >= voucher.LimiteUsos.Value)
            throw new RegraDeNegocioException("Este voucher atingiu o limite máximo de utilizações.");

        return voucher;
    }

    public void ValidarItens(IEnumerable<ItemVoucher> itens)
    {
        var lista = itens?.ToList() ?? new List<ItemVoucher>();
        if (lista.Count == 0)
            throw new RegraDeNegocioException("Adicione produtos à venda antes de validar o voucher.");
        if (lista.Any(item => item.ProdutoId <= 0 || item.Quantidade <= 0))
            throw new RegraDeNegocioException("Os itens informados para validar o voucher são inválidos.");
    }

    public void ValidarFormasPagamento(Voucher voucher, IEnumerable<FormaPagamento> formasPagamento)
    {
        var permitidas = (voucher.FormasPagamento ?? Array.Empty<int>()).ToHashSet();
        var utilizadas = formasPagamento.Select(forma => (int)forma).Distinct().ToArray();
        if (utilizadas.Length == 0 || utilizadas.Any(forma => !permitidas.Contains(forma)))
            throw new RegraDeNegocioException(
                "Este voucher exige que todos os pagamentos da venda usem uma das formas permitidas: " +
                string.Join(", ", permitidas.Select(forma => ((FormaPagamento)forma).ToString())) + ".");
    }

    public ResultadoCalculoVoucher CalcularAplicacao(
        Voucher voucher,
        IEnumerable<ItemVoucher> itens,
        IDictionary<long, Produto> produtos)
    {
        var lista = itens.ToList();
        ValidarItens(lista);

        decimal subtotalElegivel = 0;
        foreach (var item in lista)
        {
            if (!produtos.TryGetValue(item.ProdutoId, out var produto))
                throw new RegraDeNegocioException($"Produto com ID '{item.ProdutoId}' não encontrado.");
            if (!voucher.CategoriaId.HasValue || produto.CategoriaId == voucher.CategoriaId.Value)
                subtotalElegivel += CalculosVendaHelper.CalcularSubtotalItem(
                    item.Quantidade,
                    produto.PrecoVenda);
        }

        subtotalElegivel = decimal.Round(subtotalElegivel, 2, MidpointRounding.AwayFromZero);
        if (subtotalElegivel <= 0)
            throw new RegraDeNegocioException("O carrinho não possui produtos elegíveis para este voucher.");

        var desconto = decimal.Round(subtotalElegivel * voucher.Percentual / 100m, 2, MidpointRounding.AwayFromZero);
        return new ResultadoCalculoVoucher(voucher, subtotalElegivel, desconto);
    }

    private static string NormalizarCodigo(string? codigo)
    {
        var normalizado = codigo?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!CodigoValido.IsMatch(normalizado))
            throw new RegraDeNegocioException("Use um código de 3 a 50 caracteres: letras, números, hífen ou sublinhado.");
        return normalizado;
    }

    private static DateTime NormalizarUtc(DateTime valor) => valor.Kind switch
    {
        DateTimeKind.Utc => valor,
        DateTimeKind.Local => valor.ToUniversalTime(),
        _ => DateTime.SpecifyKind(valor, DateTimeKind.Utc)
    };
}
