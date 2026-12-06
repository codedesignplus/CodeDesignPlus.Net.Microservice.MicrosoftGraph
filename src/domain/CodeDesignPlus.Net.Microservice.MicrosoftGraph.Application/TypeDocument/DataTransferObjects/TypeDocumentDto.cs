namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.DataTransferObjects;

/// <summary>
/// An identity document type the sign-up accepts: citizen ID, foreigner ID, passport or tax ID of the country.
/// </summary>
/// <param name="Id">The identifier of the document type.</param>
/// <param name="Code">The code of the document type.</param>
/// <param name="Name">The name of the document type.</param>
/// <param name="Abbreviation">The short name of the document type.</param>
public record TypeDocumentDto(Guid Id, string Code, string Name, string? Abbreviation)
{
    /// <summary>
    /// The identifier of the document type.
    /// </summary>
    /// <example>c0d0c000-0000-0000-0000-000000000013</example>
    public Guid Id { get; init; } = Id;

    /// <summary>
    /// The code the sign-up sends as the document type; in Colombia, the code of the DIAN.
    /// </summary>
    /// <example>13</example>
    public string Code { get; init; } = Code;

    /// <summary>
    /// The name of the document type, as people know it.
    /// </summary>
    /// <example>Cédula de Ciudadanía</example>
    public string Name { get; init; } = Name;

    /// <summary>
    /// The short name the screens show next to the number. May be <c>null</c>.
    /// </summary>
    /// <example>CC</example>
    public string? Abbreviation { get; init; } = Abbreviation;
}
