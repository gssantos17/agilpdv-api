using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Clientes;
using AgilPdv.Application.Interfaces;
using AgilPdv.Domain.Entities;
using AgilPdv.Domain.Enums;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;
using Mapster;

namespace AgilPdv.Application.Services;

public class ClienteService : IClienteService
{
    private readonly IClienteRepository _clienteRepository;
    private readonly IClienteDomainService _clienteDomainService;
    private readonly IDbConnectionFactory _connectionFactory;

    public ClienteService(
        IClienteRepository clienteRepository,
        IClienteDomainService clienteDomainService,
        IDbConnectionFactory connectionFactory)
    {
        _clienteRepository = clienteRepository;
        _clienteDomainService = clienteDomainService;
        _connectionFactory = connectionFactory;
    }

    public async Task<ClienteResponseDto> ObterPorIdAsync(long id)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(id);

        if (cliente == null)
            throw new NaoEncontradoException($"Cliente com ID '{id}' n�o foi encontrado.");

        return cliente.Adapt<ClienteResponseDto>();
    }

    public async Task<ClienteResponseDto> ObterPorCpfCnpjAsync(string cpfCnpj)
    {
        var cliente = await _clienteRepository.ObterPorCpfCnpjAsync(cpfCnpj);

        if (cliente == null)
            throw new NaoEncontradoException($"Cliente com CPF/CNPJ '{cpfCnpj}' n�o foi encontrado.");

        return cliente.Adapt<ClienteResponseDto>();
    }

    public async Task<ListaPaginada<ClienteResponseDto>> ObterTodosAsync(ClienteQueryParams queryParams)
    {
        var (itens, totalRegistros) = await _clienteRepository.ObterTodosAsync(queryParams);
        var dtos = itens.Adapt<IEnumerable<ClienteResponseDto>>();

        return new ListaPaginada<ClienteResponseDto>(
            dtos,
            totalRegistros,
            queryParams.Pagina,
            queryParams.Limite
        );
    }

    public async Task<IEnumerable<ClienteResponseDto>> BuscarPorTermoAsync(string termo)
    {
        var clientes = await _clienteRepository.BuscarPorTermoAsync(termo);
        return clientes.Adapt<IEnumerable<ClienteResponseDto>>();
    }

    public async Task<ListaPaginada<MovimentacaoSaldoClienteResponseDto>> ObterHistoricoSaldoAsync(long clienteId, int pagina = 1, int limite = 20)
    {
        var (itens, totalRegistros) = await _clienteRepository.ObterMovimentacoesSaldoAsync(clienteId, pagina, limite);
        var dtos = itens.Adapt<IEnumerable<MovimentacaoSaldoClienteResponseDto>>();

        return new ListaPaginada<MovimentacaoSaldoClienteResponseDto>(
            dtos,
            totalRegistros,
            pagina,
            limite
        );
    }

    public async Task<ListaPaginada<MovimentacaoSaldoClienteResponseDto>> ObterMovimentacoesAsync(AgilPdv.Domain.QueryParams.MovimentacaoQueryParams queryParams)
    {
        var (itens, totalRegistros) = await _clienteRepository.ObterMovimentacoesAsync(queryParams);
        var dtos = itens.Adapt<IEnumerable<MovimentacaoSaldoClienteResponseDto>>();

        return new ListaPaginada<MovimentacaoSaldoClienteResponseDto>(
            dtos,
            totalRegistros,
            queryParams.Pagina,
            queryParams.Limite
        );
    }

    public async Task<ClienteResponseDto> CriarAsync(CriarClienteDto dto)
    {
        var cliente = dto.Adapt<Cliente>();

        await _clienteDomainService.ValidarCriacaoAsync(cliente);

        var id = await _clienteRepository.CriarAsync(cliente);

        var clienteCriado = await _clienteRepository.ObterPorIdAsync(id);

        return clienteCriado!.Adapt<ClienteResponseDto>();
    }

    public async Task<ClienteResponseDto> CriarSimplificadoAsync(CriarClienteSimplificadoDto dto)
    {
        var cliente = dto.Adapt<Cliente>();

        await _clienteDomainService.ValidarCriacaoAsync(cliente);

        var id = await _clienteRepository.CriarAsync(cliente);

        var clienteCriado = await _clienteRepository.ObterPorIdAsync(id);

        return clienteCriado!.Adapt<ClienteResponseDto>();
    }

    public async Task AtualizarAsync(long id, AtualizarClienteDto dto)
    {
        var clienteExistente = await _clienteRepository.ObterPorIdAsync(id);

        if (clienteExistente is null)
        {
            throw new NaoEncontradoException($"Cliente com ID '{id}' n�o foi encontrado.");
        }

        dto.Adapt(clienteExistente);

        await _clienteDomainService.ValidarAtualizacaoAsync(clienteExistente);

        await _clienteRepository.AtualizarAsync(clienteExistente);
    }

    public async Task MovimentarSaldoDevedorAsync(long id, long usuarioId, MovimentarSaldoClienteDto dto)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(id);

        if (cliente is null)
        {
            throw new NaoEncontradoException($"Cliente com ID '{id}' n�o foi encontrado.");
        }

        if (dto.Tipo == TipoMovimentacaoSaldo.Debito)
        {
            _clienteDomainService.ValidarAdicaoSaldoDevedor(cliente, dto.Valor);
        }
        else
        {
            _clienteDomainService.ValidarSubtraicaoSaldoDevedor(cliente, dto.Valor);
        }

        var saldoAnterior = cliente.SaldoDevedor;
        var saldoPosterior = dto.Tipo == TipoMovimentacaoSaldo.Debito
            ? saldoAnterior + dto.Valor
            : saldoAnterior - dto.Valor;

        using var connection = _connectionFactory.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var atualizado = dto.Tipo == TipoMovimentacaoSaldo.Debito
                ? await _clienteRepository.AdicionarSaldoDevedorAsync(id, dto.Valor, transaction)
                : await _clienteRepository.SubtrairSaldoDevedorAsync(id, dto.Valor, transaction);

            if (!atualizado)
            {
                if (dto.Tipo == TipoMovimentacaoSaldo.Debito)
                {
                    throw new RegraDeNegocioException(
                        "O limite de credito do cliente foi excedido ou o cliente nao esta disponivel.");
                }

                throw new NaoEncontradoException($"Cliente com ID '{id}' n�o foi encontrado ao atualizar o saldo.");
            }

            await _clienteRepository.RegistrarMovimentacaoSaldoAsync(
                id,
                usuarioId,
                dto.Valor,
                dto.Tipo,
                dto.Observacao,
                saldoAnterior,
                saldoPosterior,
                transaction);

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task AtualizarLimiteCreditoAsync(long id, decimal novoLimite)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(id);

        if (cliente is null)
        {
            throw new NaoEncontradoException($"Cliente com ID '{id}' n�o foi encontrado.");
        }

        _clienteDomainService.ValidarNovoLimiteCredito(cliente, novoLimite);

        cliente.LimiteCredito = novoLimite;

        await _clienteRepository.AtualizarAsync(cliente);
    }
}