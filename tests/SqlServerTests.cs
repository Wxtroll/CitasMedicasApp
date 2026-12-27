using System.Text.RegularExpressions;
using CitasMedicasApp.Controllers;
using CitasMedicasApp.Data;
using CitasMedicasApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CitasMedicasApp.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CITAS_TEST_SQL")))
            Skip = "Falta CITAS_TEST_SQL para crear una base temporal de pruebas.";
    }
}

public class SqlServerTests
{
    private static CitaForm Turno(int minuto = 0) => new()
    {
        PacienteId = 1, MedicoId = 1, ConsultorioId = 1,
        FechaHora = DateTime.Today.AddDays(1).AddHours(10).AddMinutes(minuto)
    };

    [SqlServerFact]
    public Task Dos_reservas_simultaneas_que_se_cruzan_solo_guardan_una() =>
        EnBaseTemporal(async abrir =>
        {
            await using var primero = abrir();
            await using var segundo = abrir();
            var resultados = await Task.WhenAll(
                primero.GuardarTurnoAsync(Turno()), segundo.GuardarTurnoAsync(Turno(15)));
            Assert.Single(resultados, r => r == null);
            Assert.Single(resultados, r => r?.Contains("horario") == true);
            Assert.Equal(1, await primero.Citas.CountAsync());
        });

    [SqlServerFact]
    public Task Cancelar_libera_el_turno_y_conserva_la_cita_anterior() =>
        EnBaseTemporal(async abrir =>
        {
            await using var db = abrir();
            Assert.Null(await db.GuardarTurnoAsync(Turno()));
            var cita = await db.Citas.SingleAsync();
            var resultado = await new CitasController(db).Cancelar(cita.CitaId, cita.Version);
            Assert.IsType<RedirectToActionResult>(resultado);
            Assert.Null(await db.GuardarTurnoAsync(Turno()));
            Assert.Equal(1, await db.Citas.CountAsync(c => c.Estado == "Cancelada"));
            Assert.Equal(1, await db.Citas.CountAsync(c => c.Estado == "Programada"));
        });

    [SqlServerFact]
    public Task Un_formulario_antiguo_no_mueve_el_diagnostico_a_otro_paciente() =>
        EnBaseTemporal(async abrir =>
        {
            await using var db = abrir();
            Assert.Null(await db.GuardarTurnoAsync(Turno()));
            var cita = await db.Citas.SingleAsync();
            var original = CitaForm.Desde(cita);
            var consulta = new AtenderViewModel
            {
                CitaId = cita.CitaId, Version = cita.Version, Diagnostico = "Prueba",
                Recetas = [new() { MedicamentoId = 1, Dosis = "A", Frecuencia = "B", DuracionDias = 1 }]
            };
            Assert.IsType<RedirectToActionResult>(await new ConsultasController(db).Atender(consulta));
            await using var otro = abrir();
            original.PacienteId = 2;
            Assert.Equal(Agenda.Cambio, await otro.GuardarTurnoAsync(original));
            var guardada = await otro.Citas.AsNoTracking().Include(c => c.Consulta).SingleAsync();
            Assert.Equal(1, guardada.PacienteId);
            Assert.Equal("Atendida", guardada.Estado);
            Assert.Equal("Prueba", guardada.Consulta?.Diagnostico);
            Assert.Equal(1, await otro.Recetas.CountAsync());
        });

    [SqlServerFact]
    public Task Dos_ediciones_de_la_misma_version_no_se_sobrescriben() =>
        EnBaseTemporal(async abrir =>
        {
            await using var db = abrir();
            Assert.Null(await db.GuardarTurnoAsync(Turno()));
            var original = await db.Citas.AsNoTracking().SingleAsync();
            var cambio = CitaForm.Desde(original);
            cambio.FechaHora = cambio.FechaHora.AddHours(1);
            Assert.Null(await db.GuardarTurnoAsync(cambio));
            await using var otro = abrir();
            Assert.Equal(Agenda.Cambio, await otro.GuardarTurnoAsync(CitaForm.Desde(original)));
            Assert.Equal(cambio.FechaHora, (await otro.Citas.AsNoTracking().SingleAsync()).FechaHora);
        });

    [SqlServerFact]
    public Task Si_falla_la_receta_se_revierte_tambien_la_consulta() =>
        EnBaseTemporal(async abrir =>
        {
            await using var db = abrir();
            Assert.Null(await db.GuardarTurnoAsync(Turno()));
            var cita = await db.Citas.SingleAsync();
            // Simula una falla en el segundo guardado, solo en esta base temporal.
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Recetas ADD CONSTRAINT CK_Prueba CHECK (DuracionDias <> 2)");
            var datos = new AtenderViewModel
            {
                CitaId = cita.CitaId, Version = cita.Version, Diagnostico = "Prueba",
                Recetas = [new() { MedicamentoId = 1, Dosis = "A", Frecuencia = "B", DuracionDias = 2 }]
            };
            var controlador = new ConsultasController(db);
            Assert.IsType<ViewResult>(await controlador.Atender(datos));
            Assert.False(controlador.ModelState.IsValid);

            await using var verificacion = abrir();
            Assert.Empty(await verificacion.Recetas.ToListAsync());
            Assert.Empty(await verificacion.Consultas.ToListAsync());
            Assert.Equal("Programada", (await verificacion.Citas.SingleAsync()).Estado);
        });

    [SqlServerFact]
    public Task Rechaza_recursos_inactivos_aunque_el_formulario_los_envie() =>
        EnBaseTemporal(async abrir =>
        {
            await using var db = abrir();
            await db.Medicos.ExecuteUpdateAsync(m => m.SetProperty(x => x.Activo, false));
            Assert.Contains("médico", await db.GuardarTurnoAsync(Turno()));
            await db.Medicos.ExecuteUpdateAsync(m => m.SetProperty(x => x.Activo, true));
            await db.Consultorios.ExecuteUpdateAsync(c => c.SetProperty(x => x.Activo, false));
            Assert.Contains("consultorio", await db.GuardarTurnoAsync(Turno()));
            Assert.Empty(await db.Citas.ToListAsync());
        });

    private static async Task EnBaseTemporal(Func<Func<CitasMedicasContext>, Task> prueba)
    {
        var cadena = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("CITAS_TEST_SQL"))
        {
            InitialCatalog = "master", Pooling = false
        };
        var nombre = $"CitasTest_{Guid.NewGuid():N}";
        await using var admin = new SqlConnection(cadena.ConnectionString);
        await admin.OpenAsync();
        await new SqlCommand($"CREATE DATABASE [{nombre}]", admin).ExecuteNonQueryAsync();
        try
        {
            cadena.InitialCatalog = nombre;
            await using var conexion = new SqlConnection(cadena.ConnectionString);
            await conexion.OpenAsync();
            foreach (string archivo in new[] { "01_crear_tablas.sql", "02_triggers.sql", "03_agenda.sql", "03_agenda.sql" })
            {
                var ruta = Path.Combine(AppContext.BaseDirectory, "scripts", archivo);
                var script = (await File.ReadAllTextAsync(ruta)).Replace("CitasMedicas", nombre);
                foreach (var lote in Regex.Split(script, @"(?im)^GO\s*$"))
                    if (!string.IsNullOrWhiteSpace(lote))
                        await new SqlCommand(lote, conexion).ExecuteNonQueryAsync();
            }
            await new SqlCommand("""
                INSERT Especialidades (Nombre) VALUES ('Demo');
                INSERT Medicos (EspecialidadId,Nombres,Apellidos,NumeroJvpm) VALUES (1,'M','Demo','TEST');
                INSERT Consultorios (Numero,Piso) VALUES ('A',1);
                INSERT Pacientes (Nombres,Apellidos,FechaNacimiento,Sexo)
                    VALUES ('A','Demo','20000101','M'),('B','Demo','20000101','F');
                INSERT Medicamentos (Nombre) VALUES ('Demo');
                """, conexion).ExecuteNonQueryAsync();

            var opciones = new DbContextOptionsBuilder<CitasMedicasContext>().UseSqlServer(cadena.ConnectionString).Options;
            await prueba(() => new CitasMedicasContext(opciones));
        }
        finally
        {
            await new SqlCommand($"DROP DATABASE [{nombre}]", admin).ExecuteNonQueryAsync();
        }
    }
}
