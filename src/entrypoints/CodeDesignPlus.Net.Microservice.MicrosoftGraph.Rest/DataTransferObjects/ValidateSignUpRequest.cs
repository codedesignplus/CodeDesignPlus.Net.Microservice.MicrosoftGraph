namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;

/// <summary>
/// Lo que la app móvil va a enviar a Entra como atributos del registro, para validarlo antes (pendings/775).
/// </summary>
/// <remarks>
/// Todo es opcional en el contrato: lo que falte vuelve en <c>invalid_params</c> con el mismo nombre del campo.
/// </remarks>
public class ValidateSignUpRequest
{
    /// <summary>
    /// El correo con el que se registra.
    /// </summary>
    public string? Email { get; set; }

    /// <summary>
    /// Los nombres.
    /// </summary>
    public string? GivenName { get; set; }

    /// <summary>
    /// Los apellidos.
    /// </summary>
    public string? Surname { get; set; }

    /// <summary>
    /// El nombre para mostrar; vacío, los nombres y los apellidos.
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// El código del tipo de documento del catálogo del país (en Colombia, el de la DIAN: "13", "31"...).
    /// </summary>
    public string? DocumentType { get; set; }

    /// <summary>
    /// El número de documento.
    /// </summary>
    public string? DocumentNumber { get; set; }

    /// <summary>
    /// El teléfono.
    /// </summary>
    public string? Phone { get; set; }
}
