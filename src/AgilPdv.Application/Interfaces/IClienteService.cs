using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Clientes;
using AgilPdv.Domain.QueryParams;
using AgilPdv.Platform.Abstractions.Paginacao;

namespace AgilPdv.Application.Interfaces;

/// <summary>
/// Interface para os serviços de aplicação do módulo de Clientes.
/// </summary>
public interface IClienteService
{
    Task<ClienteResponseDto> ObterPorIdAsync(long id);
    Task<ClienteResponseDto> ObterPorCpfCnpjAsync(string cpfCnpj);
    Task<ListaPaginada<ClienteResponseDto>> ObterTodosAsync(ClienteQueryParams queryParams);
    Task<IEnumerable<ClienteResponseDto>> BuscarPorTermoAsync(string termo);
    Task<ListaPaginada<MovimentacaoSaldoClienteResponseDto>> ObterHistoricoSaldoAsync(long clienteId, int pagina = 1, int limite = 20);
    Task<ListaPaginada<MovimentacaoSaldoClienteResponseDto>> ObterMovimentacoesAsync(AgilPdv.Domain.QueryParams.MovimentacaoQueryParams queryParams);
    Task<ClienteResponseDto> CriarAsync(CriarClienteDto dto);
    Task<ClienteResponseDto> CriarSimplificadoAsync(CriarClienteSimplificadoDto dto);
    Task AtualizarAsync(long id, AtualizarClienteDto dto);
    Task MovimentarSaldoDevedorAsync(long id, long usuarioId, MovimentarSaldoClienteDto dto);
    Task AtualizarLimiteCreditoAsync(long id, decimal novoLimite);
}