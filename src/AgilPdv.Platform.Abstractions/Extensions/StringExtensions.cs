using System.Text.RegularExpressions;

namespace AgilPdv.Platform.Abstractions.Extensions;

public static class StringExtensions
{



    public static string? RemoverMascara(this string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return texto;

        return Regex.Replace(texto, @"[^\d]", string.Empty);
    }
}
