using System.Globalization;
using FluentValidation.Results;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

/// <summary>
/// El resultado de validar un registro: el tipo de documento resuelto y los datos que no pasaron.
/// </summary>
/// <remarks>
/// No lanza por sí mismo porque cada entrada responde distinto: el formulario alojado de Entra pinta el motivo junto al
/// campo con <c>showValidationError</c>, y la app móvil y el alta justo a tiempo responden con el error estándar
/// (<see cref="ThrowIfInvalid"/>).
/// </remarks>
/// <param name="DocumentType">The document type resolved from the country catalog, or <c>null</c> when it could not be resolved.</param>
/// <param name="Violations">The data that did not pass, in the order they were checked.</param>
public sealed record SignUpValidationResult(DocumentType? DocumentType, IReadOnlyList<SignUpViolation> Violations)
{
    /// <summary>
    /// Si todos los datos pasaron.
    /// </summary>
    public bool IsValid => this.Violations.Count == 0;

    /// <summary>
    /// Lanza el error de validación estándar si algún dato no pasó.
    /// </summary>
    /// <remarks>
    /// Cada dato va en <c>invalid_params</c> con su campo, su código del catálogo y el motivo en el idioma de la petición.
    /// Los argumentos del error (los del dígito de verificación, por ejemplo) viajan como marcadores por posición, que es
    /// como los rellena el middleware de errores del SDK.
    /// </remarks>
    /// <exception cref="ValidationException">Thrown when at least one datum did not pass.</exception>
    public void ThrowIfInvalid()
    {
        if (this.IsValid)
        {
            return;
        }

        throw new ValidationException(this.Violations.Select(ToFailure));
    }

    private static ValidationFailure ToFailure(SignUpViolation violation)
    {
        var arguments = violation.Error.Arguments;
        var placeholders = new Dictionary<string, object>();

        for (var index = 0; index < arguments.Count; index++)
        {
            placeholders[index.ToString(CultureInfo.InvariantCulture)] = arguments[index] ?? string.Empty;
        }

        return new ValidationFailure(violation.Field, violation.Error.ToEnglish())
        {
            ErrorCode = violation.Error.Code,
            FormattedMessagePlaceholderValues = placeholders
        };
    }
}
