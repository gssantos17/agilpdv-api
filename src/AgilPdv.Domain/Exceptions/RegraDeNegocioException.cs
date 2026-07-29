namespace AgilPdv.Domain.Exceptions;

/// <summary>
/// Lançada quando uma regra de negócio é violada (ex: código de barras duplicado, preço inválido).
/// </summary>
public class RegraDeNegocioException : DomainException
{
	public RegraDeNegocioException(string mensagem) : base(mensagem)
	{
	}
}