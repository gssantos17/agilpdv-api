using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vouchers;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class VoucherService : IVoucherService
{
    private static readonly Regex CodigoValido = new("^[A-Z0-9][A-Z0-9_-]{2,49}$", RegexOptions.Compiled);
    private readonly IVoucherRepository _voucherRepository;
    private readonly IProdutoRepository _produtoRepository;
    private readonly ICategoriaRepository _categoriaRepository;

    public VoucherService(
        IVoucherRepository voucherRepository,
        IProdutoRepository produtoRepository,
        ICategoriaRepository categoriaRepository)
    {
        _voucherRepository = voucherRepository;
        _produtoRepository = produtoRepository;
        _categoriaRepository = categoriaRepository;
    }

    public async Task<IReadOnlyList<VoucherResponseDto>> ObterTodosAsync() =>
        (await _voucherRepository.ObterTodosAsync()).Select(Mapear).ToList();

    public async Task<VoucherResponseDto> ObterPorIdAsync(long id)
    {
        var voucher = await _voucherRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Voucher com ID '{id}' não foi encontrado.");
        return Mapear(voucher);
    }

    public async Task<VoucherResponseDto> CriarAsync(CriarVoucherDto dto, long usuarioId)
    {
        await ValidarConfiguracaoAsync(dto.Codigo, dto.CategoriaId, dto.Percentual, dto.ValidoDe, dto.ValidoAte, dto.LimiteUsos, dto.FormasPagamento);
        var codigo = NormalizarCodigo(dto.Codigo);
        if (await _voucherRepository.ObterPorCodigoAsync(codigo) is not null)
            throw new RegraDeNegocioException($"Já existe um voucher cadastrado com o código '{codigo}'.");

        var voucher = new Voucher
        {
            Codigo = codigo,
            CategoriaId = dto.CategoriaId,
            Percentual = dto.Percentual,
            Ativo = true,
            ValidoDe = dto.ValidoDe,
            ValidoAte = dto.ValidoAte,
            LimiteUsos = dto.LimiteUsos,
            FormasPagamento = dto.FormasPagamento.Select(forma => (int)forma).Distinct().ToArray(),
            CriadoPorUsuarioId = usuarioId,
            CriadoEm = DateTime.UtcNow
        };

        voucher.Id = await _voucherRepository.CriarAsync(voucher);
        return await ObterPorIdAsync(voucher.Id);
    }

    public async Task AtualizarAsync(long id, AtualizarVoucherDto dto)
    {
        await ValidarConfiguracaoAsync(dto.Codigo, dto.CategoriaId, dto.Percentual, dto.ValidoDe, dto.ValidoAte, dto.LimiteUsos, dto.FormasPagamento);
        var voucher = await _voucherRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException($"Voucher com ID '{id}' não foi encontrado.");

        var codigo = NormalizarCodigo(dto.Codigo);
        var codigoExistente = await _voucherRepository.ObterPorCodigoAsync(codigo);
        if (codigoExistente is not null && codigoExistente.Id != id)
            throw new RegraDeNegocioException($"Já existe um voucher cadastrado com o código '{codigo}'.");

        var usos = await _voucherRepository.ContarUsosAsync(id);
        if (dto.LimiteUsos.HasValue && dto.LimiteUsos.Value < usos)
            throw new RegraDeNegocioException("O limite de usos não pode ser menor que a quantidade já utilizada.");

        voucher.Codigo = codigo;
        voucher.CategoriaId = dto.CategoriaId;
        voucher.Percentual = dto.Percentual;
        voucher.Ativo = dto.Ativo;
        voucher.ValidoDe = dto.ValidoDe;
        voucher.ValidoAte = dto.ValidoAte;
        voucher.LimiteUsos = dto.LimiteUsos;
        voucher.FormasPagamento = dto.FormasPagamento.Select(forma => (int)forma).Distinct().ToArray();
        voucher.AtualizadoEm = DateTime.UtcNow;
        await _voucherRepository.AtualizarAsync(voucher);
    }

    public async Task<VoucherAplicacaoResponseDto> ValidarAsync(ValidarVoucherDto dto)
    {
        if (dto.Itens.Count == 0)
            throw new RegraDeNegocioException("Adicione produtos à venda antes de validar o voucher.");

        if (dto.Itens.Any(item => item.ProdutoId <= 0 || item.Quantidade <= 0))
            throw new RegraDeNegocioException("Os itens informados para validar o voucher são inválidos.");

        var produtos = (await _produtoRepository.ObterPorIdsAsync(dto.Itens.Select(item => item.ProdutoId).Distinct()))
            .ToDictionary(produto => produto.Id);
        if (dto.Itens.Any(item => !produtos.ContainsKey(item.ProdutoId)))
            throw new RegraDeNegocioException("Um ou mais produtos da venda não foram encontrados.");

        var voucher = await ObterVoucherValidoAsync(dto.Codigo, null);
        return CalcularAplicacao(voucher, dto.Itens, produtos);
    }

    public async Task<VoucherAplicacaoResponseDto> PrepararAplicacaoAsync(
        string codigo,
        IEnumerable<ItemVenda> itens,
        IDictionary<long, Produto> produtos,
        IEnumerable<FormaPagamento> formasPagamento,
        IDbTransaction transaction)
    {
        var voucher = await ObterVoucherValidoAsync(codigo, transaction);
        ValidarFormasPagamento(voucher, formasPagamento);
        return CalcularAplicacao(
            voucher,
            itens.Select(item => new ItemValidacaoVoucherDto
            {
                ProdutoId = item.ProdutoId,
                Quantidade = item.Quantidade
            }),
            produtos);
    }

    public Task RegistrarUsoAsync(
        VoucherAplicacaoResponseDto aplicacao,
        long vendaId,
        long usuarioId,
        IDbTransaction transaction) =>
        _voucherRepository.RegistrarUsoAsync(
            aplicacao.VoucherId,
            vendaId,
            aplicacao.Codigo,
            aplicacao.CategoriaId,
            aplicacao.CategoriaDescricao,
            aplicacao.Percentual,
            aplicacao.SubtotalElegivel,
            aplicacao.ValorDesconto,
            usuarioId,
            transaction);

    private async Task<Voucher> ObterVoucherValidoAsync(string codigoInformado, IDbTransaction? transaction)
    {
        var codigo = NormalizarCodigo(codigoInformado);
        var voucher = await _voucherRepository.ObterPorCodigoAsync(codigo, transaction, bloquear: transaction is not null)
            ?? throw new RegraDeNegocioException("Voucher não encontrado ou indisponível.");

        var agora = DateTime.UtcNow;
        if (!voucher.Ativo ||
            (voucher.ValidoDe.HasValue && agora < NormalizarUtc(voucher.ValidoDe.Value)) ||
            (voucher.ValidoAte.HasValue && agora > NormalizarUtc(voucher.ValidoAte.Value)))
            throw new RegraDeNegocioException("Este voucher está fora do período de validade ou inativo.");

        var usos = await _voucherRepository.ContarUsosAsync(voucher.Id, transaction);
        if (voucher.LimiteUsos.HasValue && usos >= voucher.LimiteUsos.Value)
            throw new RegraDeNegocioException("Este voucher atingiu o limite máximo de utilizações.");

        return voucher;
    }

    private static VoucherAplicacaoResponseDto CalcularAplicacao(
        Voucher voucher,
        IEnumerable<ItemValidacaoVoucherDto> itens,
        IDictionary<long, Produto> produtos)
    {
        decimal subtotalElegivel = 0;
        foreach (var item in itens)
        {
            if (!produtos.TryGetValue(item.ProdutoId, out var produto))
                throw new RegraDeNegocioException($"Produto com ID '{item.ProdutoId}' não encontrado.");
            if (!voucher.CategoriaId.HasValue || produto.CategoriaId == voucher.CategoriaId.Value)
                subtotalElegivel += decimal.Round(item.Quantidade * produto.PrecoVenda, 2, MidpointRounding.AwayFromZero);
        }

        subtotalElegivel = decimal.Round(subtotalElegivel, 2, MidpointRounding.AwayFromZero);
        if (subtotalElegivel <= 0)
            throw new RegraDeNegocioException("O carrinho não possui produtos elegíveis para este voucher.");

        return new VoucherAplicacaoResponseDto
        {
            VoucherId = voucher.Id,
            Codigo = voucher.Codigo,
            CategoriaId = voucher.CategoriaId,
            CategoriaDescricao = voucher.CategoriaDescricao ?? "Todas as categorias",
            Percentual = voucher.Percentual,
            SubtotalElegivel = subtotalElegivel,
            ValorDesconto = decimal.Round(subtotalElegivel * voucher.Percentual / 100m, 2, MidpointRounding.AwayFromZero),
            FormasPagamento = voucher.FormasPagamento.Select(forma => (FormaPagamento)forma).ToList()
        };
    }

    private async Task ValidarConfiguracaoAsync(string codigo, long? categoriaId, decimal percentual, DateTime? validoDe, DateTime? validoAte, int? limiteUsos, IEnumerable<FormaPagamento> formasPagamento)
    {
        _ = NormalizarCodigo(codigo);
        if (categoriaId.HasValue &&
            (categoriaId.Value <= 0 || !await _categoriaRepository.ExisteAsync(categoriaId.Value)))
            throw new RegraDeNegocioException("Selecione uma categoria válida para o voucher.");
        if (percentual <= 0 || percentual > 100)
            throw new RegraDeNegocioException("O percentual do voucher deve ser maior que 0 e menor ou igual a 100.");
        if (validoDe.HasValue && validoAte.HasValue && NormalizarUtc(validoDe.Value) > NormalizarUtc(validoAte.Value))
            throw new RegraDeNegocioException("O início da validade não pode ser posterior ao fim.");
        if (limiteUsos.HasValue && limiteUsos.Value <= 0)
            throw new RegraDeNegocioException("O limite máximo de utilizações deve ser maior que zero ou ficar vazio para ilimitado.");
        var formas = formasPagamento?.Distinct().ToArray() ?? Array.Empty<FormaPagamento>();
        if (formas.Length == 0 || formas.Any(forma => !Enum.IsDefined(forma)))
            throw new RegraDeNegocioException("Selecione ao menos uma forma de pagamento válida para o voucher.");
    }

    private static void ValidarFormasPagamento(Voucher voucher, IEnumerable<FormaPagamento> informadas)
    {
        var permitidas = voucher.FormasPagamento.ToHashSet();
        var utilizadas = informadas.Select(forma => (int)forma).Distinct().ToArray();
        if (utilizadas.Length == 0 || utilizadas.Any(forma => !permitidas.Contains(forma)))
            throw new RegraDeNegocioException("Este voucher exige que todos os pagamentos da venda usem uma das formas permitidas: " + string.Join(", ", voucher.FormasPagamento.Select(forma => ((FormaPagamento)forma).ToString())) + ".");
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

    private static VoucherResponseDto Mapear(Voucher voucher) => new()
    {
        Id = voucher.Id,
        Codigo = voucher.Codigo,
        CategoriaId = voucher.CategoriaId,
        CategoriaDescricao = voucher.CategoriaDescricao ?? "Todas as categorias",
        Percentual = voucher.Percentual,
        Ativo = voucher.Ativo,
        ValidoDe = voucher.ValidoDe,
        ValidoAte = voucher.ValidoAte,
        LimiteUsos = voucher.LimiteUsos,
        QuantidadeUsos = voucher.QuantidadeUsos,
        FormasPagamento = voucher.FormasPagamento.Select(value => (FormaPagamento)value).ToList(),
        CriadoEm = voucher.CriadoEm
    };
}
