using CodeDesignPlus.Net.Exceptions.Guards;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.Swagger;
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
/// Provides API endpoints for Microsoft Entra External ID user flows (CIAM).
/// </summary>
[Route("api/[controller]")]
[ApiController]
public class IdentityProviderController(IMediator mediator, ILogger<IdentityProviderController> logger) : ControllerBase
{
    /// <summary>
    /// Receives user attributes from an Entra External ID sign-up flow and creates the user aggregate synchronously.
    /// </summary>
    /// <remarks>
    /// El tipo de documento llega como el codigo que eligio la persona en la lista desplegable del registro (atributo
    /// <c>extension_..._DocumentType</c>; en Colombia, el codigo DIAN) y se resuelve contra los tipos sembrados del pais,
    /// los mismos de ms-catalogs: la factura electronica lleva el tipo y el numero del adquiriente y la DIAN no admite uno
    /// por defecto (pendings/663).
    /// <para>
    /// Un número que no cumple el formato de su tipo (el guion y el dígito de verificación) no corta el registro con un
    /// error: se responde con <c>showValidationError</c>, que es como Entra pinta el motivo junto al campo y deja
    /// corregirlo. El motivo sale en el idioma del formulario (<c>authenticationContext.client.locale</c>). Cualquier otro
    /// dato que no pase corta el registro con el error estándar, como siempre.
    /// </para>
    /// <para>
    /// Las reglas son las mismas de <c>ValidateSignUp</c> y del alta justo a tiempo en <c>TokenIssuance</c>
    /// (<see cref="ISignUpValidation"/>, pendings/775).
    /// </para>
    /// </remarks>
    [HttpPost("OnAttributeCollectionSubmit")]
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

    /// <summary>
    /// Valida, sin sesión, los datos que la app móvil va a enviar a Entra en el registro nativo.
    /// </summary>
    /// <remarks>
    /// Con la API de autenticación nativa de Entra External ID no se ejecuta <c>OnAttributeCollectionSubmit</c>, así que la
    /// app pregunta aquí antes de enviar los atributos para pintar cada error junto a su campo (pendings/775). Aplica las
    /// mismas reglas que el registro alojado salvo una: no dice si el correo ya tiene cuenta, porque sin sesión serviría para
    /// averiguarlo; eso lo responde Entra (<c>user_already_exists</c>) en el primer paso del registro nativo. Responde 204 si
    /// todo pasa y, si no, 400 con <c>invalid_params</c>: un elemento por dato, con el campo (<c>name</c>), el motivo en el
    /// idioma de <c>Accept-Language</c> (<c>reason</c>) y el código del catálogo (<c>code</c>). Tiene límite de peticiones
    /// por IP.
    /// </remarks>
    /// <param name="request">The sign-up data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>HTTP status code 204 (No Content) when the data passes.</returns>
    [HttpPost("ValidateSignUp")]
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
    /// Devuelve, sin sesión, los tipos de documento que acepta el registro, para que el formulario de la app no los lleve escritos.
    /// </summary>
    /// <remarks>
    /// Es la lista del país del despliegue contra la que se resuelve el registro (pendings/663 y 775), en el orden en que está
    /// sembrada. El nombre sale como está sembrado: el fichero del país no trae traducciones. Tiene límite de peticiones por IP.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The document types: id, code, name and abbreviation.</returns>
    [HttpGet("DocumentTypes")]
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

    /// <summary>
    /// Handles the custom claims provider token issuance event. Ensures the user exists (creating it just in time from the
    /// directory when the sign-up did not), completes the provider registration and emits the <c>userId</c> claim.
    /// </summary>
    /// <remarks>
    /// El registro nativo de la app móvil no pasa por <c>OnAttributeCollectionSubmit</c>, así que su usuario se crea aquí con lo
    /// que guardó el directorio (pendings/775). Para la web no cambia nada: su usuario ya existe al llegar el token.
    /// </remarks>
    [HttpPost("TokenIssuance")]
    [ProducesResponseType(StatusCodes.Status200OK)]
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
