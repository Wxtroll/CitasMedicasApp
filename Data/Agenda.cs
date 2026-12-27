using CitasMedicasApp.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CitasMedicasApp.Data;

public static class Agenda
{
    public const string Cambio = "La cita cambió. Vuelve a abrirla desde la lista para verificar sus datos.";

    public static IQueryable<Cita> Cruces(this IQueryable<Cita> citas, Cita turno)
    {
        // Intervalos [inicio, fin). La hora de salida queda disponible.
        var fin = turno.FechaHora.AddMinutes(turno.DuracionMin);
        return citas.Where(c => c.CitaId != turno.CitaId && c.Estado != "Cancelada"
            && (c.MedicoId == turno.MedicoId || c.ConsultorioId == turno.ConsultorioId
                || c.PacienteId == turno.PacienteId)
            && c.FechaHora < fin && turno.FechaHora < c.FechaHora.AddMinutes(c.DuracionMin));
    }

    public static bool Editable(this Cita cita) => cita.Estado == "Programada" && cita.Consulta == null;

    public static bool MismaVersion(this Cita cita, byte[]? version) =>
        version is { Length: 8 } && cita.Version.SequenceEqual(version);

    public static async Task<string?> GuardarTurnoAsync(this CitasMedicasContext db, CitaForm datos)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // Toda reserva bloquea los recursos en el mismo orden hasta confirmar.
            // Dos solicitudes que comparten uno de ellos no pueden validar a la vez.
            if (!await db.Medicos.FromSqlInterpolated(
                $"SELECT * FROM dbo.Medicos WITH (UPDLOCK) WHERE MedicoId = {datos.MedicoId}").AnyAsync(m => m.Activo))
                return "Selecciona un médico activo.";
            if (!await db.Consultorios.FromSqlInterpolated(
                $"SELECT * FROM dbo.Consultorios WITH (UPDLOCK) WHERE ConsultorioId = {datos.ConsultorioId}").AnyAsync(c => c.Activo))
                return "Selecciona un consultorio activo.";
            if (!await db.Pacientes.FromSqlInterpolated(
                $"SELECT * FROM dbo.Pacientes WITH (UPDLOCK) WHERE PacienteId = {datos.PacienteId}").AnyAsync())
                return "Selecciona un paciente existente.";

            Cita cita;
            if (datos.CitaId == 0)
            {
                cita = new Cita { Estado = "Programada" };
            }
            else
            {
                var actual = await db.Citas.Include(c => c.Consulta)
                    .SingleOrDefaultAsync(c => c.CitaId == datos.CitaId);
                if (actual == null || !actual.Editable() || !actual.MismaVersion(datos.Version))
                    return Cambio;
                cita = actual;
            }
            datos.Aplicar(cita);
            var conflicto = await db.Citas.Cruces(cita)
                .Select(c => new { c.MedicoId, c.ConsultorioId }).FirstOrDefaultAsync();
            if (conflicto != null)
            {
                if (conflicto.MedicoId == cita.MedicoId) return "Ese médico ya tiene una cita en ese horario.";
                if (conflicto.ConsultorioId == cita.ConsultorioId) return "El consultorio ya está ocupado en ese horario.";
                return "El paciente ya tiene una cita en ese horario.";
            }

            if (datos.CitaId == 0) db.Citas.Add(cita);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return null;
        }
        catch (DbUpdateConcurrencyException) { return Cambio; }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return "Ese horario ya se reservó. Elige otro.";
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 })
        {
            return "Otra reserva coincidió con esta operación. Vuelve a intentarlo.";
        }
    }
}
