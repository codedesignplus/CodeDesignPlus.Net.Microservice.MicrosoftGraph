namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.EnsureUserFromIdentityProvider;

/// <summary>
/// Asegura que quien recibe un token de Entra tiene su usuario en la plataforma, creándolo justo a tiempo si hace falta
/// (pendings/775).
/// </summary>
/// <param name="IdentityProviderId">The object id of the user in Entra.</param>
/// <param name="Email">The email the token issuance event carries: <c>mail</c>, or the UPN when it is empty.</param>
public record EnsureUserFromIdentityProviderCommand(Guid IdentityProviderId, string? Email) : ICommand<Guid>;

/// <summary>
/// Validador de <see cref="EnsureUserFromIdentityProviderCommand"/>.
/// </summary>
public class Validator : AbstractValidator<EnsureUserFromIdentityProviderCommand>
{
    /// <summary>
    /// Exige la identidad; el correo puede faltar porque el directorio lo tiene.
    /// </summary>
    public Validator()
    {
        RuleFor(x => x.IdentityProviderId).NotEmpty();
    }
}
