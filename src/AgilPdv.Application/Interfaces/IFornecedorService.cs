using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Application.DTOs.Fornecedores;

namespace AgilPdv.Application.Interfaces;

public interface IFornecedorService
{
    Task<FornecedorResponseDto> ObterPorIdAsync(long id);
    Task<FornecedorResponseDto> ObterPorCnpjAsync(string cnpj);
    Task<IEnumerable<FornecedorResponseDto>> ObterTodosAsync();
    Task<FornecedorResponseDto> CriarAsync(CriarFornecedorDto dto);
    Task AtualizarAsync(long id, AtualizarFornecedorDto dto);
}
