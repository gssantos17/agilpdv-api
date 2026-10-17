using System.Collections.Generic;

namespace AgilPdv.Application.Exportacao;

public sealed record ColunaExcel(
    string Titulo,
    int Largura = 18,
    string? Formato = null);

public sealed record AbaExcel(
    string Nome,
    IReadOnlyList<ColunaExcel> Colunas,
    IReadOnlyList<IReadOnlyList<object?>> Linhas);
