using System.Collections.Concurrent;

namespace PagoDigital.Services;

// Cuenta los códigos incorrectos por usuario y bloquea temporalmente al pasar el límite.
// Los datos viven en memoria: se pierden al reiniciar la aplicación (suficiente para este proyecto).
public class ControlIntentosService : IControlIntentosService
{
    private const int MaximoFallos = 5;
    private static readonly TimeSpan _duracionBloqueo = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _ventanaFallos = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, RegistroIntentos> _registros = new();

    private sealed class RegistroIntentos
    {
        public int Fallos { get; set; }
        public DateTime UltimoFalloUtc { get; set; }
        public DateTime? BloqueadoHastaUtc { get; set; }
    }

    public bool EstaBloqueado(string usuarioId, out TimeSpan tiempoRestante)
    {
        tiempoRestante = TimeSpan.Zero;

        if (!_registros.TryGetValue(usuarioId, out var registro))
        {
            return false;
        }

        // lock: varias peticiones del mismo usuario pueden llegar a la vez
        lock (registro)
        {
            if (registro.BloqueadoHastaUtc is null)
            {
                return false;
            }

            var restante = registro.BloqueadoHastaUtc.Value - DateTime.UtcNow;
            if (restante <= TimeSpan.Zero)
            {
                // El bloqueo terminó: se reinicia el contador
                registro.BloqueadoHastaUtc = null;
                registro.Fallos = 0;
                return false;
            }

            tiempoRestante = restante;
            return true;
        }
    }

    public void RegistrarFallo(string usuarioId)
    {
        var registro = _registros.GetOrAdd(usuarioId, _ => new RegistroIntentos());

        lock (registro)
        {
            var ahora = DateTime.UtcNow;

            // Los fallos viejos no cuentan: si pasó mucho tiempo desde el último, se empieza de cero
            if (ahora - registro.UltimoFalloUtc > _ventanaFallos)
            {
                registro.Fallos = 0;
            }

            registro.Fallos++;
            registro.UltimoFalloUtc = ahora;

            if (registro.Fallos >= MaximoFallos)
            {
                registro.BloqueadoHastaUtc = ahora.Add(_duracionBloqueo);
            }
        }
    }

    public void Reiniciar(string usuarioId)
    {
        _registros.TryRemove(usuarioId, out _);
    }
}