namespace PagoDigital.Services;

public static class ConversorFechas
{
    // Las fechas se guardan siempre en UTC, pero el usuario elige fechas en su hora local.
    // Devuelve el inicio de ese día local expresado en UTC.
    public static DateTime DiaLocalAUtc(DateTime fecha)
    {
        return DateTime.SpecifyKind(fecha.Date, DateTimeKind.Local).ToUniversalTime();
    }
}