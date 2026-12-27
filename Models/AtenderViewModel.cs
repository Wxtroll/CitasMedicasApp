using System.ComponentModel.DataAnnotations;

namespace CitasMedicasApp.Models
{
    public class RecetaItem
    {
        public int? MedicamentoId { get; set; }
        public string? Dosis { get; set; }
        public string? Frecuencia { get; set; }
        public int? DuracionDias { get; set; }

        public bool Vacia => MedicamentoId == null && DuracionDias == null
            && string.IsNullOrWhiteSpace(Dosis) && string.IsNullOrWhiteSpace(Frecuencia);
    }

    public class AtenderViewModel : IValidatableObject
    {
        public int CitaId { get; set; }
        public byte[]? Version { get; set; }
        public string? Paciente { get; set; }
        public string? Medico { get; set; }
        public DateTime FechaHora { get; set; }

        [Required(ErrorMessage = "El diagnóstico es obligatorio.")]
        [StringLength(500, ErrorMessage = "El diagnóstico admite máximo 500 caracteres.")]
        public string Diagnostico { get; set; } = "";

        public string? Observaciones { get; set; }
        public List<RecetaItem> Recetas { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            var usados = new HashSet<int>();
            for (int i = 0; i < Recetas.Count; i++)
            {
                var fila = Recetas[i];
                if (fila.Vacia) continue;

                string prefijo = $"Receta, fila {i + 1}. ";
                if (fila.MedicamentoId is not int id || id <= 0)
                    yield return new(prefijo + "Selecciona un medicamento.");
                else if (!usados.Add(id))
                    yield return new(prefijo + "No repitas el mismo medicamento.");
                if (string.IsNullOrWhiteSpace(fila.Dosis) || fila.Dosis.Length > 60)
                    yield return new(prefijo + "Indica la dosis en un máximo de 60 caracteres.");
                if (string.IsNullOrWhiteSpace(fila.Frecuencia) || fila.Frecuencia.Length > 60)
                    yield return new(prefijo + "Indica la frecuencia en un máximo de 60 caracteres.");
                if (fila.DuracionDias is null or <= 0)
                    yield return new(prefijo + "Indica una duración de al menos un día.");
            }
        }
    }
}
