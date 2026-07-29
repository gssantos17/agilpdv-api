using AgilPdv.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgilPdv.Domain.Interfaces;

public interface ICategoriaRepository
{
    Task<IEnumerable<Categoria>> ObterTodasAsync();
    Task<bool> ExisteAsync(long id);
}