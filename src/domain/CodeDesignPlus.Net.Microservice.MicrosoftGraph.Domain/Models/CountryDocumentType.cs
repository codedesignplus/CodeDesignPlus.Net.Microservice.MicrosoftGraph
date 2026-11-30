namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Models;

/// <summary>
/// Un tipo de documento del país del despliegue, tal como lo siembra ms-catalogs (pendings/663).
/// </summary>
/// <param name="Id">The fixed identifier, the same as in ms-catalogs.</param>
/// <param name="Code">The country code; in Colombia, the DIAN code, e.g. "13".</param>
/// <param name="Name">The display name, e.g. "Cédula de Ciudadanía".</param>
/// <param name="Abbreviation">The short name the screens show, e.g. "CC".</param>
public sealed record CountryDocumentType(Guid Id, string Code, string Name, string? Abbreviation);
