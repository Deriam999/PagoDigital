namespace PagoDigital.Models;

// Rango permitido para una recarga (RF-06).
public static class LimitesRecarga
{
    // double porque el atributo [Range] solo acepta constantes int o double
    public const double Minimo = 1;
    public const double Maximo = 500;
}