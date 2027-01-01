using CodeDesignPlus.Net.Exceptions;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;
using DomainErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Errors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

/// <summary>
/// Las reglas que tiene que cumplir quien se registra, sea cual sea la entrada (pendings/775).
/// </summary>
/// <remarks>
/// Reúne todo lo que no pasa en vez de cortar en lo primero, para que el formulario pueda señalar todos los campos de una
/// vez. El dominio sigue siendo quien decide el formato del número (<see cref="DocumentCheckDigitRules"/>) y lo vuelve a
/// comprobar al crear el usuario; aquí se le pregunta antes para poder decir en qué campo está el problema.
/// </remarks>
/// <param name="repository">The user repository.</param>
/// <param name="catalog">The document types of the country.</param>
/// <param name="documentOptions">Which document types carry a check digit and its weights.</param>
public sealed class SignUpValidation(IUserRepository repository, ITypeDocumentCatalog catalog, IOptions<UserDocumentOptions> documentOptions) : ISignUpValidation
{
    /// <summary>
    /// Los rechazos del dominio al formato del número, que es lo que la persona puede corregir en el formulario.
    /// </summary>
    private static readonly string[] DocumentNumberRejections = [DomainErrors.DocumentCheckDigitIsMissing.Code, DomainErrors.DocumentCheckDigitDoesNotMatch.Code, DomainErrors.DocumentNumberFormatIsInvalid.Code, DomainErrors.DocumentCheckDigitMayBeAttached.Code];

    /// <inheritdoc/>
    public async Task<SignUpValidationResult> ValidateAsync(SignUpData data, bool checkEmailIsTaken, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(data, Errors.InvalidRequest);

        var violations = new List<SignUpViolation>();

        Require(violations, nameof(SignUpData.Email), data.Email, Errors.EmailIsRequired);
        Require(violations, nameof(SignUpData.GivenName), data.GivenName, Errors.GivenNameIsRequired);
        Require(violations, nameof(SignUpData.Surname), data.Surname, Errors.SurnameIsRequired);
        Require(violations, nameof(SignUpData.Phone), data.Phone, Errors.PhoneIsRequired);
        Require(violations, nameof(SignUpData.DocumentType), data.DocumentType, Errors.DocumentTypeIsRequired);
        Require(violations, nameof(SignUpData.DocumentNumber), data.DocumentNumber, Errors.DocumentNumberIsRequired);

        var emailIsUsable = !string.IsNullOrWhiteSpace(data.Email);

        if (emailIsUsable && !LooksLikeAnEmail(data.Email!))
        {
            violations.Add(new SignUpViolation(nameof(SignUpData.Email), Errors.EmailIsInvalid));

            emailIsUsable = false;
        }

        var documentType = string.IsNullOrWhiteSpace(data.DocumentType) ? null : catalog.FindByCode(data.DocumentType);

        if (!string.IsNullOrWhiteSpace(data.DocumentType) && documentType is null)
        {
            violations.Add(new SignUpViolation(nameof(SignUpData.DocumentType), Errors.DocumentTypeNotFound));
        }

        if (documentType is not null && !string.IsNullOrWhiteSpace(data.DocumentNumber))
        {
            this.CheckDocumentNumber(violations, documentType, data.DocumentNumber);
        }

        if (checkEmailIsTaken && emailIsUsable && await repository.HasAccountAsync(data.Email!, cancellationToken))
        {
            violations.Add(new SignUpViolation(nameof(SignUpData.Email), Errors.UserAlreadyExists));
        }

        return new SignUpValidationResult(documentType, violations);
    }

    private void CheckDocumentNumber(List<SignUpViolation> violations, DocumentType documentType, string documentNumber)
    {
        try
        {
            documentOptions.Value.ToRules().Ensure(documentType.Code, documentNumber);
        }
        catch (CodeDesignPlusException exception) when (exception.Error is { } error && exception.Layer == Layer.Domain && DocumentNumberRejections.Contains(exception.Code))
        {
            violations.Add(new SignUpViolation(nameof(SignUpData.DocumentNumber), error));
        }
    }

    private static void Require(List<SignUpViolation> violations, string field, string? value, Error error)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            violations.Add(new SignUpViolation(field, error));
        }
    }

    /// <summary>
    /// El mismo criterio que el <c>EmailAddress()</c> de FluentValidation que exigen los comandos de creación: una sola
    /// arroba, ni al principio ni al final. Quien de verdad comprueba el correo es Entra, que le envía el código.
    /// </summary>
    private static bool LooksLikeAnEmail(string email)
    {
        var at = email.IndexOf('@');

        return at > 0 && at == email.LastIndexOf('@') && at < email.Length - 1;
    }
}
