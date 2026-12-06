namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;

/// <summary>
/// The data a person is about to send to Microsoft Entra in the native sign-up of the mobile app.
/// </summary>
/// <remarks>
/// Every field is optional in the contract: a missing one comes back in <c>invalid_params</c> with the same field name.
/// </remarks>
public class ValidateSignUpRequest
{
    /// <summary>
    /// The email address the person signs up with.
    /// </summary>
    /// <example>laura.gomez@gmail.com</example>
    public string? Email { get; set; }

    /// <summary>
    /// The given names.
    /// </summary>
    /// <example>Laura Marcela</example>
    public string? GivenName { get; set; }

    /// <summary>
    /// The surnames.
    /// </summary>
    /// <example>Gómez Rincón</example>
    public string? Surname { get; set; }

    /// <summary>
    /// The name to show. When empty, the given names and the surnames are used.
    /// </summary>
    /// <example>Laura Gómez</example>
    public string? DisplayName { get; set; }

    /// <summary>
    /// The code of the document type, from the list of <c>DocumentTypes</c>; in Colombia, the code of the DIAN.
    /// </summary>
    /// <example>13</example>
    public string? DocumentType { get; set; }

    /// <summary>
    /// The document number. A tax ID (NIT) carries its check digit after a hyphen.
    /// </summary>
    /// <example>1020456789</example>
    public string? DocumentNumber { get; set; }

    /// <summary>
    /// The mobile phone, in international format.
    /// </summary>
    /// <example>+573001234567</example>
    public string? Phone { get; set; }
}
