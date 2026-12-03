using System.Text;
using System.Text.RegularExpressions;

namespace PagoDigital.Services;

public static class GeneradorCsv
{
    // Si Excel abre todo en una sola columna, cambie este separador por ';'
    private const char Separador = ',';

    public static byte[] Generar(IReadOnlyList<string> encabezados, IEnumerable<IReadOnlyList<string>> filas)
    {
        var texto = new StringBuilder();
        texto.AppendLine(string.Join(Separador, encabezados.Select(Escapar)));

        foreach (var fila in filas)
        {
            texto.AppendLine(string.Join(Separador, fila.Select(Escapar)));
        }

        // UTF-8 con BOM: Excel lo necesita para mostrar bien las tildes y las eñes
        var codificacion = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        return codificacion.GetPreamble().Concat(codificacion.GetBytes(texto.ToString())).ToArray();
    }

    // Convierte un código numérico en texto para que Excel no le quite los ceros (004821 -> 4821)
    public static string ComoTexto(string valor) => $"=\"{valor}\"";

    private static string Escapar(string? valor)
    {
        valor ??= string.Empty;

        // Protección contra inyección de fórmulas: Excel ejecuta como fórmula cualquier celda que
        // empiece con = + - @. Como el nombre del cliente lo escribe el usuario, se le antepone
        // un apóstrofe. (Se exceptúa el formato ="123456" que genera ComoTexto, que es solo dígitos.)
        var esTextoNumerico = Regex.IsMatch(valor, "^=\"\\d+\"$");
        if (!esTextoNumerico && valor.Length > 0 && "=+-@\t\r".Contains(valor[0]))
        {
            valor = "'" + valor;
        }

        // Si el valor tiene separador, comillas o saltos de línea, se encierra entre comillas
        if (valor.IndexOfAny(new[] { Separador, '"', '\n', '\r' }) >= 0)
        {
            valor = "\"" + valor.Replace("\"", "\"\"") + "\"";
        }

        return valor;
    }
}