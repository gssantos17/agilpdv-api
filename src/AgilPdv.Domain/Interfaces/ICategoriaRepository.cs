using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface ICategoriaRepository
{
    Task<IEnumerable<Categoria>> ObterTodasAsync();
    Task<Categoria?> ObterPorIdAsync(long id);
    Task<bool> ExisteAsync(long id);
    Task<bool> ExisteDescricaoAsync(string descricao, long? ignorarId = null);
    Task<bool> EstaEmUsoAsync(long id);
    Task<long> CriarAsync(Categoria categoria);
    Task AtualizarAsync(Categoria categoria);
    Task ExcluirAsync(long id);
}
