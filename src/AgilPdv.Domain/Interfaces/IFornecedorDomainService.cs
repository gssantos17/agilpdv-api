using System.Threading.Tasks;

namespace AgilPdv.Domain.Interfaces;

public interface IFornecedorDomainService
{
    Task ValidarCnpjDisponivelAsync(string? cnpj, long? fornecedorIdIgnorado = null);
}
