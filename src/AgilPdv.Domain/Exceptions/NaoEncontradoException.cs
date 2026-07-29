namespace AgilPdv.Domain.Exceptions;

/// <summary>
/// Lançada quando uma entidade solicitada não existe no sistema (ex: CategoriaId não encontrada).
/// </summary>
public class NaoEncontradoException : DomainException
{
    public NaoEncontradoException(string mensagem) : base(mensagem)
    {
    }
}