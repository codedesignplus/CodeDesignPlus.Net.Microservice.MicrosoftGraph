using System.ComponentModel.DataAnnotations;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.RateLimiting;

/// <summary>
/// Cuántas peticiones por IP admiten los endpoints anónimos del registro y en qué ventana (pendings/775).
/// </summary>
/// <remarks>
/// <para>
/// Los endpoints del registro de la app móvil (<c>ValidateSignUp</c> y <c>DocumentTypes</c>) no llevan sesión: sin límite,
/// cualquiera podría usarlos para cargar el micro. La ventana es fija y no se encola nada. El cupo es holgado porque muchas
/// copropiedades salen a internet por la misma IP; Front Door pone además su propio límite a todo el sitio.
/// </para>
/// <para>
/// La IP sale de <see cref="ClientIpHeader"/> y, si la petición no la trae, de la conexión. Detrás de Front Door la conexión
/// es la del gateway de Istio, así que sin la cabecera todos compartirían el mismo cupo.
/// </para>
/// </remarks>
public class SignUpRateLimitOptions : IValidatableObject
{
    /// <summary>
    /// La sección de configuración.
    /// </summary>
    public static readonly string Section = "SignUpRateLimit";

    /// <summary>
    /// El nombre de la política con la que se marcan los endpoints.
    /// </summary>
    public const string Policy = "sign-up";

    /// <summary>
    /// Cuántas peticiones admite cada IP en una ventana.
    /// </summary>
    public int PermitLimit { get; set; }

    /// <summary>
    /// La duración de la ventana.
    /// </summary>
    public TimeSpan Window { get; set; }

    /// <summary>
    /// La cabecera con la IP real de quien llama (en Front Door, <c>X-Azure-ClientIP</c>); vacía para usar la conexión.
    /// </summary>
    public string? ClientIpHeader { get; set; }

    /// <summary>
    /// Comprueba que el límite y la ventana son positivos: con cero se rechazaría todo sin que nadie supiera por qué.
    /// </summary>
    /// <param name="validationContext">The validation context.</param>
    /// <returns>The validation errors.</returns>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.PermitLimit <= 0)
        {
            yield return new ValidationResult($"{Section}:{nameof(PermitLimit)} debe ser mayor que cero.", [nameof(PermitLimit)]);
        }

        if (this.Window <= TimeSpan.Zero)
        {
            yield return new ValidationResult($"{Section}:{nameof(Window)} debe ser mayor que cero.", [nameof(Window)]);
        }
    }
}
