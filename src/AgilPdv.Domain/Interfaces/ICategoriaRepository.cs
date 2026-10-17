using System.Collections.Generic;
using System.Threading.Tasks;
using AgilPdv.Domain.Entities;

namespace AgilPdv.Domain.Interfaces;

public interface ICategoriaRepository
{
    Task<IEnumerable<Categoria>> ObterTodasAsync();
    Task<bool> ExisteAsync(long id);
}
