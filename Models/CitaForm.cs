using System.ComponentModel.DataAnnotations;

namespace CitasMedicasApp.Models;

// El estado se decide en el servidor. Este formulario solo describe el turno.
public sealed class CitaForm : IValidatableObject
{
    public int CitaId { get; set; }
    public byte[]? Version { get; set; }
    public int PacienteId { get; set; }
    public int MedicoId { get; set; }
    public int ConsultorioId { get; set; }
    public DateTime FechaHora { get; set; }
    public int DuracionMin { get; set; } = 30;

    [StringLength(200, ErrorMessage = "El motivo admite hasta 200 caracteres.")]
    public string? Motivo { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (FechaHora < DateTime.Now)
            yield return new("No se puede agendar una cita en el pasado.", [nameof(FechaHora)]);
        if (DuracionMin < 5 || DuracionMin % 5 != 0 || DuracionMin > (DateTime.MaxValue - FechaHora).TotalMinutes)
            yield return new("Usa una duración válida en múltiplos de 5 minutos.", [nameof(DuracionMin)]);
    }

    public static CitaForm Desde(Cita cita) => new()
    {
        CitaId = cita.CitaId, Version = cita.Version,
        PacienteId = cita.PacienteId, MedicoId = cita.MedicoId,
        ConsultorioId = cita.ConsultorioId, FechaHora = cita.FechaHora,
        DuracionMin = cita.DuracionMin, Motivo = cita.Motivo
    };

    public void Aplicar(Cita cita)
    {
        cita.PacienteId = PacienteId;
        cita.MedicoId = MedicoId;
        cita.ConsultorioId = ConsultorioId;
        cita.FechaHora = FechaHora;
        cita.DuracionMin = DuracionMin;
        cita.Motivo = Motivo;
    }
}
