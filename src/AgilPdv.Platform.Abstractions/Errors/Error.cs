namespace AgilPdv.Platform.Abstractions.Errors;

public record Error(string Code, string Description, ErrorType Type)
{
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);
    public static readonly Error NullValue = new("Error.NullValue", "O valor fornecido é nulo.", ErrorType.Validation);
}
