using System.ComponentModel.DataAnnotations;

namespace PagoDigital.Models;

public class Cuenta
{
    public int Id { get; set; }

    public string UsuarioId { get; set; } = string.Empty;
    public Usuario Usuario { get; set; } = null!;

    // Siempre decimal para dinero, nunca float ni double
    public decimal Saldo { get; set; }

    public DateTime FechaUltimaActualizacion { get; set; } = DateTime.UtcNow;

    // Token de concurrencia: protege contra dos operaciones simultáneas sobre el mismo saldo
    [Timestamp]
    public byte[] VersionFila { get; set; } = Array.Empty<byte>();
}