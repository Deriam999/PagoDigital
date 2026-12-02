using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PagoDigital.Models;

namespace PagoDigital.ViewModels;

public class RecargaViewModel
{
    [Required(ErrorMessage = "Debe ingresar un monto.")]
    [Range(LimitesRecarga.Minimo, LimitesRecarga.Maximo, ErrorMessage = "El monto debe estar entre ${1} y ${2}.")]
    [Display(Name = "Monto a recargar")]
    public decimal? Monto { get; set; }

    // Solo para mostrar. [BindNever] impide que el navegador pueda enviar un saldo (RNF-05)
    [BindNever]
    public decimal SaldoActual { get; set; }
}