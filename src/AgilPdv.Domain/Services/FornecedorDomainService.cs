using System.Threading.Tasks;
using AgilPdv.Domain.Exceptions;
using AgilPdv.Domain.Interfaces;

namespace AgilPdv.Domain.Services;

public sealed class FornecedorDomainService : IFornecedorDomainService
{
    private readonly IFornecedorRepository _fornecedorRepository;

    public FornecedorDomainService(IFornecedorRepository fornecedorRepository)
    {
        _fornecedorRepository = fornecedorRepository;
    }

    public async Task ValidarCnpjDisponivelAsync(string? cnpj, long? fornecedorIdIgnorado = null)
    {
        if (string.IsNullOrWhiteSpace(cnpj))
            return;

        var fornecedorExistente = await _fornecedorRepository.ObterPorCnpjAsync(cnpj);
        if (fornecedorExistente is not null && fornecedorExistente.Id != fornecedorIdIgnorado)
        {
            throw new RegraDeNegocioException(
                $"O CNPJ '{cnpj}' já está sendo utilizado por outro fornecedor.");
        }
    }
}
