namespace AgilPdv.Domain.Exceptions;




public class NaoEncontradoException : DomainException
{
    public NaoEncontradoException(string mensagem) : base(mensagem)
    {
    }
}
