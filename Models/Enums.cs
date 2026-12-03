namespace PagoDigital.Models;

public enum EstadoCobro
{
    Pendiente,
    Pagado,
    Validado,
    Expirado,
    Cancelado
}

// Solo se guardan recargas exitosas: una recarga inválida no cambia nada, así que no deja
// registro (queda en el log). Si en el futuro hubiera una pasarela real, aquí irían más estados.
public enum EstadoRecarga
{
    Exitosa
}

public enum TipoMovimiento
{
    Recarga,
    PagoRealizado,
    CobroRecibido
}