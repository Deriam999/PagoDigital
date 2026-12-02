namespace PagoDigital.ViewModels;

public class ListaCobrosViewModel
{
    public FiltroCobrosViewModel Filtro { get; set; } = new();
    public List<CobroViewModel> Cobros { get; set; } = new();
}