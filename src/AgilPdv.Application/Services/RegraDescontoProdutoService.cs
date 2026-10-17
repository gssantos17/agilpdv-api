using AgilPdv.Application.DTOs.RegrasDescontoProduto;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Application.Services;

public sealed class RegraDescontoProdutoService : IRegraDescontoProdutoService
{
    private readonly IRegraDescontoProdutoRepository _repository;
    private readonly IRegraDescontoProdutoDomainService _domainService;
    public RegraDescontoProdutoService(IRegraDescontoProdutoRepository repository, IRegraDescontoProdutoDomainService domainService)
    { _repository = repository; _domainService = domainService; }

    public async Task<IReadOnlyList<RegraDescontoProdutoResponseDto>> ObterTodosAsync() => (await _repository.ObterTodosAsync()).Select(Mapear).ToArray();
    public async Task<IReadOnlyList<RegraDescontoProdutoResponseDto>> ObterAtivosAsync() => (await _repository.ObterAtivosAsync()).Select(Mapear).ToArray();

    public async Task<RegraDescontoProdutoResponseDto> CriarAsync(SalvarRegraDescontoProdutoDto dto, long usuarioId)
    {
        var regra = CriarEntidade(dto);
        regra.CriadoPorUsuarioId = usuarioId;
        await _domainService.ValidarAsync(regra);
        regra.Id = await _repository.CriarAsync(regra);
        return Mapear((await _repository.ObterPorIdAsync(regra.Id))!);
    }

    public async Task AtualizarAsync(long id, SalvarRegraDescontoProdutoDto dto)
    {
        var regra = await _repository.ObterPorIdAsync(id) ?? throw new NaoEncontradoException($"Promoção '{id}' não encontrada.");
        regra.Nome = dto.Nome;
        regra.PercentualDesconto = dto.PercentualDesconto;
        regra.Ativo = dto.Ativo;
        regra.ProdutoIds = dto.ProdutoIds;
        regra.AtualizadoEm = DateTime.UtcNow;
        await _domainService.ValidarAsync(regra, id);
        await _repository.AtualizarAsync(regra);
    }

    private static RegraDescontoProduto CriarEntidade(SalvarRegraDescontoProdutoDto dto) => new()
    { Nome = dto.Nome, PercentualDesconto = dto.PercentualDesconto, Ativo = dto.Ativo, ProdutoIds = dto.ProdutoIds };

    private static RegraDescontoProdutoResponseDto Mapear(RegraDescontoProduto regra) => new()
    { Id = regra.Id, Nome = regra.Nome, PercentualDesconto = regra.PercentualDesconto, Ativo = regra.Ativo,
      ProdutoIds = regra.ProdutoIds, ProdutosNomes = regra.ProdutosNomes, CriadoEm = regra.CriadoEm, AtualizadoEm = regra.AtualizadoEm };
}
