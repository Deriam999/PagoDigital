namespace PagoDigital.Models;

// Reglas de los cobros, definidas en un solo lugar
public static class ReglasCobro
{
    // El código vence a los 5 minutos (RF-09)
    public const int MinutosVigencia = 5;

    // double porque el atributo [Range] solo acepta constantes int o double
    public const double MontoMinimo = 0.01;
    public const double MontoMaximo = 10000;
}