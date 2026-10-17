namespace AgilPdv.Domain.Exceptions;




public class RegraDeNegocioException : DomainException
{
    public RegraDeNegocioException(string mensagem) : base(mensagem)
    {
    }
}
