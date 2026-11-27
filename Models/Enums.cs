namespace PagoDigital.Models;

public enum EstadoCobro
{
    Pendiente,
    Pagado,
    Validado,
    Expirado,
    Cancelado
}

public enum EstadoRecarga
{
    Exitosa,
    Rechazada
}

public enum TipoMovimiento
{
    Recarga,
    PagoRealizado,
    CobroRecibido
}