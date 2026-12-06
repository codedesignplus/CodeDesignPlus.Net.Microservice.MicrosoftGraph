using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CompleteProviderRegistration;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CreateUserFromSSO;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;
using Microsoft.Extensions.Logging;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.EnsureUserFromIdentityProvider;

/// <summary>
/// Al emitir un token, busca al usuario por su identidad de Entra y luego por su correo; si no existe, lo crea con lo que
/// el directorio guardó en el registro y completa su registro del proveedor.
/// </summary>
/// <remarks>
/// <para>
/// Con la API de autenticación nativa de Entra External ID (la app móvil) no se ejecuta <c>OnAttributeCollectionSubmit</c>,
/// que es donde el formulario alojado crea al usuario; sí se ejecuta la emisión del token. Por eso el usuario se crea aquí,
/// con las mismas reglas (<see cref="ISignUpValidation"/>) y el mismo comando (<see cref="CreateUserFromSSOCommand"/>). Para
/// la web no cambia nada: cuando llega su token el usuario ya existe.
/// </para>
/// <para>
/// El proveedor de claims de Entra corta a los dos segundos, así que el camino del usuario que ya existe no toca el
/// directorio, y el del nuevo hace una sola lectura con las propiedades justas.
/// </para>
/// </remarks>
/// <param name="repository">The user repository.</param>
/// <param name="identityServer">The directory.</param>
/// <param name="signUpValidation">The sign-up rules.</param>
/// <param name="mediator">The mediator, to reuse the creation and registration commands.</param>
/// <param name="logger">The logger.</param>
public class EnsureUserFromIdentityProviderCommandHandler(IUserRepository repository, IIdentityServer identityServer, ISignUpValidation signUpValidation, IMediator mediator, ILogger<EnsureUserFromIdentityProviderCommandHandler> logger) : ICommandHandler<EnsureUserFromIdentityProviderCommand, Guid>
{
    /// <inheritdoc/>
    public async ValueTask<Guid> Handle(EnsureUserFromIdentityProviderCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var existing = await this.FindAsync(request.IdentityProviderId, request.Email, cancellationToken);

        if (existing is not null)
        {
            return await mediator.Send(new CompleteProviderRegistrationCommand(existing.Email, request.IdentityProviderId), cancellationToken);
        }

        var profile = await identityServer.GetSignUpProfileAsync(request.IdentityProviderId, cancellationToken);

        ApplicationGuard.IsNull(profile, Errors.UserNotExistInIdentityServer);

        // El correo del evento puede ser el UPN (<oid>@<tenant>.onmicrosoft.com) cuando la cuenta local no tiene `mail`; el del
        // directorio es con el que la persona inicia sesión, y con ese puede existir ya.
        if (!string.IsNullOrWhiteSpace(profile!.Email) && !string.Equals(profile.Email, request.Email, StringComparison.OrdinalIgnoreCase))
        {
            existing = await repository.FindByEmailAsync(profile.Email, cancellationToken);

            if (existing is not null)
            {
                return await mediator.Send(new CompleteProviderRegistrationCommand(existing.Email, request.IdentityProviderId), cancellationToken);
            }
        }

        var data = new SignUpData(profile.Email, profile.GivenName, profile.Surname, profile.DisplayName, profile.DocumentType, profile.DocumentNumber, profile.Phone);

        var validation = await signUpValidation.ValidateAsync(data, checkEmailIsTaken: true, cancellationToken);

        validation.ThrowIfInvalid();

        await mediator.Send(new CreateUserFromSSOCommand(data.GivenName!, data.Surname!, data.Email!, data.Phone!, data.ResolvedDisplayName, data.DocumentNumber!, validation.DocumentType!, true), cancellationToken);

        logger.LogInformation("User created just in time from the identity provider. IdentityProviderId: {IdentityProviderId} | Email: {Email}", request.IdentityProviderId, data.Email);

        return await mediator.Send(new CompleteProviderRegistrationCommand(data.Email!, request.IdentityProviderId), cancellationToken);
    }

    private async Task<UserAggregate?> FindAsync(Guid identityProviderId, string? email, CancellationToken cancellationToken)
    {
        var aggregate = await repository.GetByIdentityProviderId(identityProviderId, cancellationToken);

        if (aggregate is not null || string.IsNullOrWhiteSpace(email))
        {
            return aggregate;
        }

        return await repository.FindByEmailAsync(email, cancellationToken);
    }
}
