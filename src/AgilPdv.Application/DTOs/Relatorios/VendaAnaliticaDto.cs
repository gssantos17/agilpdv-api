using System;

namespace AgilPdv.Application.DTOs.Relatorios;

public sealed record VendaAnaliticaDto(
    long Id,
    long NumeroSequencial,
    DateTime DataHora,
    string NomeOperador,
    string NomeCliente,
    decimal Total,
    short Status,
    string Pagamentos,
    string? EnderecoEntrega = null);
