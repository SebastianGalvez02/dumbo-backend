using System.ComponentModel.DataAnnotations;

namespace Dumbo.Api.DTOs.Reportes;

public class FiltroVentasDto : IValidatableObject
{
    public DateOnly Desde { get; init; } = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-29);
    public DateOnly Hasta { get; init; } = DateOnly.FromDateTime(DateTime.UtcNow);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde > Hasta)
            yield return new ValidationResult("La fecha inicial no puede superar la fecha final", [nameof(Desde)]);
        else if (Hasta.DayNumber - Desde.DayNumber >= 90)
            yield return new ValidationResult("El período máximo es de 90 días", [nameof(Desde)]);
    }
}
