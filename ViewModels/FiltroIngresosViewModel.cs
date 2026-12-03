using System.ComponentModel.DataAnnotations;

namespace PagoDigital.ViewModels;

public enum AgrupacionIngresos
{
    [Display(Name = "Día")]
    Dia,

    [Display(Name = "Semana")]
    Semana,

    [Display(Name = "Mes")]
    Mes
}

public class FiltroIngresosViewModel : FiltroFechasViewModel
{
    public AgrupacionIngresos Agrupacion { get; set; } = AgrupacionIngresos.Dia;
}