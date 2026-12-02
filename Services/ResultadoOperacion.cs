namespace PagoDigital.Services;

// Resultado simple de una operación de negocio: éxito o fallo con un mensaje para el usuario
public class ResultadoOperacion
{
    public bool Exito { get; private set; }
    public string Mensaje { get; private set; } = string.Empty;

    public static ResultadoOperacion Correcto(string mensaje) =>
        new() { Exito = true, Mensaje = mensaje };

    public static ResultadoOperacion Fallo(string mensaje) =>
        new() { Exito = false, Mensaje = mensaje };
}