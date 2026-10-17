using System;

namespace AgilPdv.Platform.Abstractions.Results;

public class ApiResponse<T>
{
    public int CodigoStatus { get; }
    public bool Sucesso { get; }
    public string Mensagem { get; }
    public DateTimeOffset DataHora { get; }
    public T? Dados { get; }

    public ApiResponse(int codigoStatus, bool sucesso, string mensagem, T? dados)
    {
        CodigoStatus = codigoStatus;
        Sucesso = sucesso;
        Mensagem = mensagem;
        DataHora = DateTimeOffset.Now;
        Dados = dados;
    }

    public static ApiResponse<T> Ok(T dados, string mensagem = "Operação realizada com sucesso.") =>
        new(200, true, mensagem, dados);

    public static ApiResponse<T> Criado(T dados, string mensagem = "Recurso criado com sucesso.") =>
        new(201, true, mensagem, dados);
}
