using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Queries.ValidateSignUp;

/// <summary>
/// Valida un registro con las mismas reglas para todas las entradas (pendings/775).
/// </summary>
/// <param name="Data">The sign-up data.</param>
/// <param name="CheckEmailIsTaken">Whether to reject an email that already belongs to a user (see <see cref="ISignUpValidation"/>).</param>
public record ValidateSignUpQuery(SignUpData Data, bool CheckEmailIsTaken) : IRequest<SignUpValidationResult>;
