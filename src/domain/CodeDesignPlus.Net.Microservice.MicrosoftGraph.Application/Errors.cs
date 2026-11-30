using CodeDesignPlus.Net.Exceptions;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application;

public class Errors: IErrorCodes
{    
    public static readonly Error UnknownError = new("200");

    public static readonly Error InvalidRequest = new("201");
    public static readonly Error RoleAlreadyExists = new("202");
    public static readonly Error RoleNotFound = new("203");
    public static readonly Error GroupAlreadyExistsInIdentityServer = new("204");
    public static readonly Error GroupNotFoundInIdentityServer = new("205");
    public static readonly Error UserNotExistInIdentityServer = new("206");

    public static readonly Error UserNotFound = new("207");

    public static readonly Error UserAlreadyExists = new("208");

    public static readonly Error SecretContextNotFound = new("209");

    // Validacion del registro (pendings/775): la misma para el formulario alojado de Entra, la app movil y el alta justo a
    // tiempo al emitir el token.
    public static readonly Error EmailIsRequired = new("210");
    public static readonly Error EmailIsInvalid = new("211");
    public static readonly Error GivenNameIsRequired = new("212");
    public static readonly Error SurnameIsRequired = new("213");
    public static readonly Error PhoneIsRequired = new("214");
    public static readonly Error DocumentTypeIsRequired = new("215");
    public static readonly Error DocumentTypeNotFound = new("216");
    public static readonly Error DocumentNumberIsRequired = new("217");
}
