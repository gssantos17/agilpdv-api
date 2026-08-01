using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Clientes;
using AgilPdv.Domain.Enums;

namespace AgilPdv.Application.Interfaces;

/// <summary>
/// Interface para os serviços de aplicação do módulo de Clientes.
/// </summary>
public interface IClienteService
{
	Task<ClienteResponseDto> ObterPorIdAsync(long id);
	Task<ClienteResponseDto> ObterPorCpfCnpjAsync(string cpfCnpj);
	Task<IEnumerable<ClienteResponseDto>> BuscarPorTermoAsync(string termo);
	Task<ClienteResponseDto> CriarAsync(CriarClienteDto dto);
	Task<ClienteResponseDto> CriarSimplificadoAsync(CriarClienteSimplificadoDto dto);
	Task AtualizarAsync(long id, AtualizarClienteDto dto);
	Task MovimentarSaldoDevedorAsync(long id, MovimentarSaldoClienteDto dto);
	Task AtualizarLimiteCreditoAsync(long id, decimal novoLimite);
}