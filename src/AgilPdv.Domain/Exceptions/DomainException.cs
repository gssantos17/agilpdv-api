using System;

namespace AgilPdv.Domain.Exceptions;




public abstract class DomainException : Exception
{
    protected DomainException(string mensagem) : base(mensagem)
    {
    }
}
