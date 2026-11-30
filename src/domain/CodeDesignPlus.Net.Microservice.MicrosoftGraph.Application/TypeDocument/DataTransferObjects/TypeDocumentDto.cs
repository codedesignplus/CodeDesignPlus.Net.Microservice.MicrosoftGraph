namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.DataTransferObjects;

/// <summary>
/// Un tipo de documento que acepta el registro, para que el formulario no lleve la lista escrita.
/// </summary>
/// <param name="Id">The fixed identifier, the same as in ms-catalogs.</param>
/// <param name="Code">The code the sign-up sends in the document type attribute; in Colombia, the DIAN code.</param>
/// <param name="Name">The display name.</param>
/// <param name="Abbreviation">The short name, e.g. "CC".</param>
public record TypeDocumentDto(Guid Id, string Code, string Name, string? Abbreviation);
