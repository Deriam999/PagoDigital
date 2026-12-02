namespace PagoDigital.Services;

public interface IControlIntentosService
{
    bool EstaBloqueado(string usuarioId, out TimeSpan tiempoRestante);
    void RegistrarFallo(string usuarioId);
    void Reiniciar(string usuarioId);
}