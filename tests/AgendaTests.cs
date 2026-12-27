using CitasMedicasApp.Models;
using CitasMedicasApp.Data;
using Xunit;

namespace CitasMedicasApp.Tests;

public class AgendaTests
{
    private static Cita Turno(int inicio, int minutos = 30) => new()
    {
        CitaId = 1, PacienteId = 1, MedicoId = 1, ConsultorioId = 1,
        FechaHora = new DateTime(2030, 1, 1, 10, 0, 0).AddMinutes(inicio),
        DuracionMin = minutos, Estado = "Programada"
    };

    [Theory]
    [InlineData(-30, 30, false)]
    [InlineData(-30, 35, true)]
    [InlineData(-15, 60, true)]
    [InlineData(0, 30, true)]
    [InlineData(10, 5, true)]
    [InlineData(15, 30, true)]
    [InlineData(30, 30, false)]
    public void Compara_intervalos_sin_bloquear_turnos_contiguos(int inicio, int minutos, bool choque)
    {
        var nueva = Turno(inicio, minutos);
        nueva.CitaId = 0;
        Assert.Equal(choque, new[] { Turno(0) }.AsQueryable().Cruces(nueva).Any());
    }

    [Theory]
    [InlineData(1, 2, 2, "Programada", true)]
    [InlineData(2, 1, 2, "Programada", true)]
    [InlineData(2, 2, 1, "Programada", true)]
    [InlineData(2, 2, 2, "Programada", false)]
    [InlineData(1, 1, 1, "Cancelada", false)]
    [InlineData(1, 1, 1, "Atendida", true)]
    public void Verifica_recursos_y_estado(int medico, int paciente, int sala, string estado, bool choque)
    {
        var existente = Turno(0);
        existente.Estado = estado;
        var nueva = Turno(15);
        nueva.CitaId = 0;
        nueva.MedicoId = medico;
        nueva.PacienteId = paciente;
        nueva.ConsultorioId = sala;
        Assert.Equal(choque, new[] { existente }.AsQueryable().Cruces(nueva).Any());
    }

    [Fact]
    public void Al_editar_se_excluye_solo_la_propia_cita()
    {
        var actual = Turno(0);
        Assert.Empty(new[] { actual }.AsQueryable().Cruces(Turno(5)));
        var otra = Turno(30);
        otra.CitaId = 2;
        Assert.Same(otra, Assert.Single(new[] { actual, otra }.AsQueryable().Cruces(Turno(5))));
    }
}
