using System.ComponentModel;
using CodeDesignPlus.Net.Exceptions.Guards;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.OpenApi;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.Queries.GetAll;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CreateUserFromSSO;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.EnsureUserFromIdentityProvider;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Queries.ValidateSignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using ApplicationErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Errors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Controllers;

/// <summary>
/// Identity provider: the sign-up of new users, both from the sign-up page of Microsoft Entra External ID and from the
/// native sign-up of the mobile app, and the claims Entra adds to the token.
/// </summary>
/// <remarks>
/// <c>OnAttributeCollectionSubmit</c> and <c>TokenIssuance</c> are called by Entra, as custom authentication extensions.
/// <c>ValidateSignUp</c> and <c>DocumentTypes</c> are called without a token by the sign-up form of the mobile app and
/// have a limit of requests per IP address.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="logger">The logger.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Registro de usuarios en el proveedor de identidad")]
public class IdentityProviderController(IMediator mediator, ILogger<IdentityProviderController> logger) : ControllerBase
{
    // Notas internas (no salen en la documentacion para clientes):
    // - El tipo de documento llega como el codigo que eligio la persona en la lista del registro (atributo
    //   extension_..._DocumentType; en Colombia, el codigo DIAN) y se resuelve contra los tipos sembrados del pais, los
    //   mismos de ms-catalogs: la factura electronica lleva el tipo y el numero del adquiriente y la DIAN no admite uno por
    //   defecto (pendings/663).
    // - Un numero que no cumple el formato de su tipo no corta el registro: se responde showValidationError, en el idioma
    //   del formulario (authenticationContext.client.locale). Cualquier otro dato que no pase corta el registro con el
    //   error estandar.
    // - Las reglas son las mismas de ValidateSignUp y del alta justo a tiempo en TokenIssuance (ISignUpValidation,
    //   pendings/775).

    /// <summary>
    /// Validates the sign-up form of Entra
    /// </summary>
    /// <remarks>
    /// Called by Microsoft Entra External ID when a person submits the sign-up form (the <c>OnAttributeCollectionSubmit</c>
    /// event). It validates the attributes and creates the user in the platform.
    /// <para>
    /// The document type is the code the person chose in the form; in Colombia, the code of the DIAN. When the only
    /// problem is the format of the document number (for example, a tax ID without its check digit), the answer is a
    /// <c>showValidationError</c> action, so Entra shows the reason next to the field, in the language of the form, and
    /// lets the person correct it. Any other invalid attribute stops the sign-up with an error.
    /// </para>
    /// </remarks>
    /// <param name="request">The event Entra sends.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The action Entra must take: continue with the sign-up or show the reason of the rejection.</returns>
    [HttpPost("OnAttributeCollectionSubmit")]
    [Description("Validar el formulario de registro de Entra")]
    [ExcludeFromMcp]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<OnAttributeCollectionSubmitResponse> CreateUser([FromBody] OnAttributeCollectionSubmitRequest request, CancellationToken cancellationToken)
    {
        InfrastructureGuard.IsNull(request.Data.UserSignUpInfo!, Errors.InvalidSignUpInfo);

        var displayName = request.Data.UserSignUpInfo.Attributes.FirstOrDefault(x => x.Key == "displayName").Value?.Value;
        var givenName = request.Data.UserSignUpInfo.Attributes.FirstOrDefault(x => x.Key == "givenName").Value?.Value;
        var surname = request.Data.UserSignUpInfo.Attributes.FirstOrDefault(x => x.Key == "surname").Value?.Value;
        var phone = request.Data.UserSignUpInfo.Attributes.FirstOrDefault(x => x.Key.Contains("phone", StringComparison.OrdinalIgnoreCase)).Value?.Value;
        var email = request.Data.UserSignUpInfo.Identities.FirstOrDefault(x => x.SignInType == "emailAddress")?.IssuerAssignedId;
        var documentNumberAttribute = request.Data.UserSignUpInfo.Attributes.FirstOrDefault(x => x.Key.Contains("documentNumber", StringComparison.OrdinalIgnoreCase));
        var documentNumber = documentNumberAttribute.Value?.Value;
        var documentTypeCode = request.Data.UserSignUpInfo.Attributes.FirstOrDefault(x => x.Key.Contains("documentType", StringComparison.OrdinalIgnoreCase)).Value?.Value;

        var data = new SignUpData(email, givenName, surname, displayName, documentTypeCode, documentNumber, phone);

        var validation = await mediator.Send(new ValidateSignUpQuery(data, CheckEmailIsTaken: true), cancellationToken);

        var response = OnAttributeCollectionSubmitResponse.Create();

        if (IsOnlyADocumentNumberRejection(validation, out var rejection))
        {
            var language = request.Data.AuthenticationContext?.Client?.Locale;

            response.Data.Actions.Add(ShowValidationError.Create(Errors.SignUpHasInvalidAttributes.GetMessage(language), documentNumberAttribute.Key, rejection.Error.GetMessage(language)));

            return response;
        }

        validation.ThrowIfInvalid();

        await mediator.Send(new CreateUserFromSSOCommand(givenName!, surname!, email!, phone!, data.ResolvedDisplayName, documentNumber!, validation.DocumentType!, true), cancellationToken);

        response.Data.Actions.Add(ContinueWithDefaultBehavior.Create());

        return response;
    }

    /// <summary>
    /// Si lo único que no pasó es el formato del número de documento, que es lo que la persona puede corregir en el formulario.
    /// </summary>
    private static bool IsOnlyADocumentNumberRejection(SignUpValidationResult validation, out SignUpViolation rejection)
    {
        rejection = null!;

        if (validation.Violations is not [{ Field: nameof(SignUpData.DocumentNumber) } single] || single.Error.Code == ApplicationErrors.DocumentNumberIsRequired.Code)
        {
            return false;
        }

        rejection = single;

        return true;
    }

    // Nota interna: con la API nativa de Entra no se ejecuta OnAttributeCollectionSubmit, por eso la app pregunta aqui
    // antes de enviar los atributos (pendings/775). No dice si el correo ya tiene cuenta: sin sesion serviria para
    // averiguarlo; eso lo responde Entra (user_already_exists) en el primer paso del registro nativo.

    /// <summary>
    /// Validates the sign-up data
    /// </summary>
    /// <remarks>
    /// Checks, without a token, the data a person is about to send in the native sign-up of the mobile app, so the form
    /// can show each problem next to its field before calling Entra. The rules are the same as in the sign-up page, except
    /// one: it does not tell whether the email address already has an account; Entra answers that in the first step of
    /// the sign-up.
    /// <para>
    /// When some data is invalid, the answer is a 400 with <c>invalid_params</c>: one item per field, with the field
    /// (<c>name</c>), the reason in the language of <c>Accept-Language</c> (<c>reason</c>) and the error code
    /// (<c>code</c>). It has a limit of requests per IP address.
    /// </para>
    /// </remarks>
    /// <param name="request">The sign-up data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The data is valid.</returns>
    [HttpPost("ValidateSignUp")]
    [Description("Validar los datos de registro")]
    [AllowAnonymous]
    [ExcludeFromMcp]
    [EnableRateLimiting(SignUpRateLimitOptions.Policy)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> ValidateSignUp([FromBody] ValidateSignUpRequest request, CancellationToken cancellationToken)
    {
        var data = new SignUpData(request.Email, request.GivenName, request.Surname, request.DisplayName, request.DocumentType, request.DocumentNumber, request.Phone);

        var validation = await mediator.Send(new ValidateSignUpQuery(data, CheckEmailIsTaken: false), cancellationToken);

        validation.ThrowIfInvalid();

        return NoContent();
    }

    /// <summary>
    /// Lists the document types of the sign-up
    /// </summary>
    /// <remarks>
    /// Returns, without a token, the identity document types the sign-up accepts, so the form does not need its own list.
    /// They are the types of the country, in the order of its official table; the names are not translated. It has a
    /// limit of requests per IP address.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The document types.</returns>
    [HttpGet("DocumentTypes")]
    [Description("Consultar los tipos de documento del registro")]
    [AllowAnonymous]
    [ExcludeFromMcp]
    [EnableRateLimiting(SignUpRateLimitOptions.Policy)]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<TypeDocumentDto>))]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> DocumentTypes(CancellationToken cancellationToken)
    {
        var types = await mediator.Send(new GetAllTypeDocumentsQuery(), cancellationToken);

        return Ok(types);
    }

    // Nota interna: el registro nativo de la app movil no pasa por OnAttributeCollectionSubmit, asi que su usuario se crea
    // aqui con lo que guardo el directorio (pendings/775). Para la web no cambia nada: su usuario ya existe al llegar el token.

    /// <summary>
    /// Adds the user identifier to the token
    /// </summary>
    /// <remarks>
    /// Called by Microsoft Entra External ID before it issues a token (the <c>OnTokenIssuanceStart</c> event, as a custom
    /// claims provider). It makes sure the user exists in the platform, creating it from the directory when the sign-up
    /// did not, and answers with the <c>userId</c> claim: the identifier of the user in the platform.
    /// </remarks>
    /// <param name="request">The event Entra sends.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The claims Entra adds to the token.</returns>
    [HttpPost("TokenIssuance")]
    [Description("Agregar el identificador del usuario al token")]
    [ExcludeFromMcp]
    [ProducesResponseType<TokenIssuanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ProblemDetails))]
    public async Task<IActionResult> TokenIssuance([FromBody] TokenIssuanceRequest request, CancellationToken cancellationToken)
    {
        var correlationId = request.Data.AuthenticationContext.CorrelationId;
        var entraUserId = request.Data.AuthenticationContext.User.Id;
        var mail = request.Data.AuthenticationContext.User.Mail;
        var upn = request.Data.AuthenticationContext.User.UserPrincipalName;
        var displayName = request.Data.AuthenticationContext.User.DisplayName;

        logger.LogInformation(
            "TokenIssuance started. CorrelationId: {CorrelationId} | EntraUserId: {EntraUserId} | Mail: {Mail} | UPN: {UPN} | DisplayName: {DisplayName}",
            correlationId, entraUserId, mail, upn, displayName);

        var email = mail;

        if (string.IsNullOrEmpty(email))
        {
            logger.LogDebug("TokenIssuance: Mail is empty, falling back to UserPrincipalName. EntraUserId: {EntraUserId} | UPN: {UPN}", entraUserId, upn);
            email = upn;
        }

        logger.LogDebug("TokenIssuance: resolved email = {Email}. Sending EnsureUserFromIdentityProviderCommand.", email);

        var userId = await mediator.Send(new EnsureUserFromIdentityProviderCommand(entraUserId, email), cancellationToken);

        logger.LogInformation(
            "TokenIssuance completed successfully. CorrelationId: {CorrelationId} | EntraUserId: {EntraUserId} | ResolvedUserId: {UserId}",
            correlationId, entraUserId, userId);

        var response = TokenIssuanceResponse.Create();

        response.Data.Actions.Add(ActionProviderClaim.Create("userId", userId.ToString()));

        return Ok(response);
    }
}
