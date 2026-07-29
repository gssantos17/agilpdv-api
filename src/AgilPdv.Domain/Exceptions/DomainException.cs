using System;

namespace AgilPdv.Domain.Exceptions;

/// <summary>
/// Exceção base para todas as violações de regras de negócio do domínio.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string mensagem) : base(mensagem)
    {
    }
}