using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Queries.ValidateSignUp;

/// <summary>
/// Devuelve el resultado de validar el registro sin lanzar: cada entrada decide cómo responderlo.
/// </summary>
/// <param name="validation">The sign-up rules.</param>
public class ValidateSignUpQueryHandler(ISignUpValidation validation) : IQueryHandler<ValidateSignUpQuery, SignUpValidationResult>
{
    /// <inheritdoc/>
    public ValueTask<SignUpValidationResult> Handle(ValidateSignUpQuery request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        return new ValueTask<SignUpValidationResult>(validation.ValidateAsync(request.Data, request.CheckEmailIsTaken, cancellationToken));
    }
}
