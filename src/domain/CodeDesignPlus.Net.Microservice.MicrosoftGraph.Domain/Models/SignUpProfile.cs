namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Models;

/// <summary>
/// Los datos con los que una persona se registró en el proveedor de identidad, leídos del directorio.
/// </summary>
/// <remarks>
/// Con la API de autenticación nativa de Entra External ID no se ejecuta la extensión que recibe el formulario de registro,
/// así que el usuario de la plataforma se crea al emitir su primer token con lo que el directorio guardó (pendings/775).
/// Todo puede faltar: el directorio no exige nada y la validación es de la aplicación.
/// </remarks>
/// <param name="Id">The object id of the user in the directory.</param>
/// <param name="Email">The sign-in email: <c>mail</c>, or the <c>emailAddress</c> identity when <c>mail</c> is empty.</param>
/// <param name="GivenName">The given name.</param>
/// <param name="Surname">The surname.</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="Phone">The phone, from its directory extension attribute.</param>
/// <param name="DocumentType">The document type code, from its directory extension attribute; in Colombia, the DIAN code.</param>
/// <param name="DocumentNumber">The document number, from its directory extension attribute.</param>
public sealed record SignUpProfile(Guid Id, string? Email, string? GivenName, string? Surname, string? DisplayName, string? Phone, string? DocumentType, string? DocumentNumber);
