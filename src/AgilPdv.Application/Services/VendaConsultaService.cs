using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Vendas;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using Mapster;

namespace AgilPdv.Application.Services;

public sealed class VendaConsultaService : IVendaConsultaService
{
    private readonly IVendaRepository _vendaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IProdutoRepository _produtoRepository;

    public VendaConsultaService(
        IVendaRepository vendaRepository,
        IClienteRepository clienteRepository,
        IProdutoRepository produtoRepository)
    {
        _vendaRepository = vendaRepository;
        _clienteRepository = clienteRepository;
        _produtoRepository = produtoRepository;
    }

    public async Task<VendaResponseDto> ObterPorIdAsync(long id)
    {
        var venda = await _vendaRepository.ObterPorIdAsync(id)
            ?? throw new NaoEncontradoException(
                $"Venda com ID '{id}' não foi encontrada.");

        var dto = venda.Adapt<VendaResponseDto>();

        if (venda.ClienteId.HasValue)
        {
            var cliente = await _clienteRepository.ObterPorIdAsync(
                venda.ClienteId.Value);
            dto.NomeCliente = cliente?.Nome;
        }

        var produtos = await _produtoRepository.ObterPorIdsAsync(
            dto.Itens.Select(item => item.ProdutoId).Distinct());
        var nomesProdutos = produtos.ToDictionary(
            produto => produto.Id,
            produto => produto.Nome);

        foreach (var item in dto.Itens)
        {
            if (nomesProdutos.TryGetValue(item.ProdutoId, out var nomeProduto))
            {
                item.NomeProduto = nomeProduto;
            }
        }

        return dto;
    }

    public async Task<IEnumerable<VendaResponseDto>> ObterPorCaixaIdAsync(
        long caixaId)
    {
        var vendas = await _vendaRepository.ObterPorCaixaIdAsync(caixaId);
        if (!vendas.Any())
        {
            return Enumerable.Empty<VendaResponseDto>();
        }

        var dtos = vendas.Adapt<List<VendaResponseDto>>();
        var clienteIds = dtos
            .Where(venda => venda.ClienteId.HasValue)
            .Select(venda => venda.ClienteId!.Value)
            .Distinct()
            .ToList();

        if (clienteIds.Count > 0)
        {
            var clientes = await _clienteRepository.ObterPorIdsAsync(clienteIds);
            var nomesClientes = clientes.ToDictionary(
                cliente => cliente.Id,
                cliente => cliente.Nome);

            foreach (var dto in dtos.Where(venda => venda.ClienteId.HasValue))
            {
                if (nomesClientes.TryGetValue(
                        dto.ClienteId!.Value,
                        out var nomeCliente))
                {
                    dto.NomeCliente = nomeCliente;
                }
            }
        }

        var produtoIds = dtos
            .SelectMany(venda => venda.Itens)
            .Select(item => item.ProdutoId)
            .Distinct()
            .ToList();

        if (produtoIds.Count > 0)
        {
            var produtos = await _produtoRepository.ObterPorIdsAsync(produtoIds);
            var nomesProdutos = produtos.ToDictionary(
                produto => produto.Id,
                produto => produto.Nome);

            foreach (var item in dtos.SelectMany(venda => venda.Itens))
            {
                if (nomesProdutos.TryGetValue(item.ProdutoId, out var nomeProduto))
                {
                    item.NomeProduto = nomeProduto;
                }
            }
        }

        return dtos;
    }
}
