using System;

namespace AgilPdv.Platform.Abstractions.Results;

public class ApiErrorResponse
{
    public int CodigoStatus { get; }
    public bool Sucesso => false; // Sintaxe corrigida aqui
    public string CodigoErro { get; }
    public string Mensagem { get; }
    public DateTimeOffset DataHora { get; }
    public string? RastreioId { get; }

    public ApiErrorResponse(int codigoStatus, string codigoErro, string mensagem, string? rastreioId = null)
    {
        CodigoStatus = codigoStatus;
        CodigoErro = codigoErro;
        Mensagem = mensagem;
        DataHora = DateTimeOffset.Now;
        RastreioId = rastreioId;
    }
}