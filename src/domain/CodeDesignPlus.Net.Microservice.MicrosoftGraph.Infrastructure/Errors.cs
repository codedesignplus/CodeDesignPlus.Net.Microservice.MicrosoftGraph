using CodeDesignPlus.Net.Exceptions;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure;

public class Errors: IErrorCodes
{    
    public static readonly Error UnknownError = new("300");
    public static readonly Error UserCreationFailed = new("301");
    public static readonly Error InvalidSignUpInfo = new("306");
    public static readonly Error UserNotFound = new("307");

    /// <summary>
    /// El aviso general del formulario de registro cuando un dato no pasa la validación; el motivo va junto al campo.
    /// </summary>
    public static readonly Error SignUpHasInvalidAttributes = new("311");

    /// <summary>
    /// Quien llama superó el límite de peticiones de los endpoints anónimos del registro (pendings/775).
    /// </summary>
    public static readonly Error TooManyRequests = new("312");
}
