namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

/// <summary>
/// Lo que una persona escribe al registrarse, venga del formulario alojado de Entra, de la app móvil o del directorio.
/// </summary>
/// <remarks>
/// Todo puede faltar: es lo que llega, sin validar. Los nombres de las propiedades son los que ve quien llama en
/// <c>invalid_params</c> cuando un dato no pasa la validación (en camelCase: <c>documentNumber</c>, <c>email</c>...).
/// </remarks>
/// <param name="Email">The sign-in email.</param>
/// <param name="GivenName">The given name.</param>
/// <param name="Surname">The surname.</param>
/// <param name="DisplayName">The display name; when empty, the given name and the surname.</param>
/// <param name="DocumentType">The document type code of the country catalog; in Colombia, the DIAN code, e.g. "13".</param>
/// <param name="DocumentNumber">The document number.</param>
/// <param name="Phone">The phone.</param>
public sealed record SignUpData(string? Email, string? GivenName, string? Surname, string? DisplayName, string? DocumentType, string? DocumentNumber, string? Phone)
{
    /// <summary>
    /// El nombre para mostrar, o los nombres y los apellidos si no se escribió.
    /// </summary>
    public string ResolvedDisplayName => string.IsNullOrWhiteSpace(this.DisplayName) ? $"{this.GivenName} {this.Surname}" : this.DisplayName;
}
