using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.Queries.GetAll;

/// <summary>
/// Devuelve los tipos de documento del país en el orden del fichero sembrado.
/// </summary>
/// <remarks>
/// Es la misma lista contra la que se resuelve el registro, así que la pantalla no puede ofrecer un tipo que el registro
/// rechace. El nombre sale tal como está sembrado: el fichero del país no trae traducciones.
/// </remarks>
/// <param name="catalog">The document types of the country.</param>
public class GetAllTypeDocumentsQueryHandler(ITypeDocumentCatalog catalog) : IQueryHandler<GetAllTypeDocumentsQuery, List<TypeDocumentDto>>
{
    /// <inheritdoc/>
    public ValueTask<List<TypeDocumentDto>> Handle(GetAllTypeDocumentsQuery request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var types = catalog.GetAll().Select(x => new TypeDocumentDto(x.Id, x.Code, x.Name, x.Abbreviation)).ToList();

        return ValueTask.FromResult(types);
    }
}
