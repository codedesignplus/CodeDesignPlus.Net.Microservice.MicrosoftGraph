using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.Queries.GetAll;

/// <summary>
/// Los tipos de documento que acepta el registro: los sembrados del país del despliegue (pendings/775).
/// </summary>
public record GetAllTypeDocumentsQuery : IRequest<List<TypeDocumentDto>>;
