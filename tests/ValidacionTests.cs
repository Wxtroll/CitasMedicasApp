using System.ComponentModel.DataAnnotations;
using CitasMedicasApp.Models;
using Xunit;

namespace CitasMedicasApp.Tests;

public class ValidacionTests
{
    private static List<ValidationResult> Errores(object datos)
    {
        var errores = new List<ValidationResult>();
        Validator.TryValidateObject(datos, new ValidationContext(datos), errores, true);
        return errores;
    }

    private static RecetaItem Fila(int? id) => new()
    {
        MedicamentoId = id, Dosis = "Ejemplo", Frecuencia = "Ejemplo", DuracionDias = 2
    };

    [Fact]
    public void Una_fila_parcial_no_se_descarta()
    {
        var vm = new AtenderViewModel { Diagnostico = "Prueba", Recetas = [Fila(1), Fila(null)] };
        Assert.Contains("fila 2", Assert.Single(Errores(vm)).ErrorMessage);
    }

    [Fact]
    public void Acepta_sin_receta_y_omite_solo_filas_vacias()
    {
        var vm = new AtenderViewModel { Diagnostico = "Prueba" };
        Assert.Empty(Errores(vm));
        vm.Recetas = [new(), Fila(1), Fila(2)];
        Assert.Empty(Errores(vm));
        Assert.Equal(2, vm.Recetas.Count(r => !r.Vacia));
    }

    [Fact]
    public void Detecta_repetidos_longitudes_y_dias_invalidos()
    {
        var vm = new AtenderViewModel { Diagnostico = "Prueba", Recetas = [Fila(1), Fila(1)] };
        vm.Recetas[1].Dosis = new string('x', 61);
        vm.Recetas[1].Frecuencia = new string('y', 61);
        vm.Recetas[1].DuracionDias = 0;
        Assert.Equal(4, Errores(vm).Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(12)]
    public void Rechaza_duraciones_invalidas(int duracion) =>
        Assert.NotEmpty(Errores(new CitaForm { DuracionMin = duracion, FechaHora = DateTime.Today.AddDays(2) }));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Rechaza_el_pasado_al_crear_y_editar(int id) =>
        Assert.NotEmpty(Errores(new CitaForm { CitaId = id, FechaHora = DateTime.Today.AddDays(-1) }));
}
