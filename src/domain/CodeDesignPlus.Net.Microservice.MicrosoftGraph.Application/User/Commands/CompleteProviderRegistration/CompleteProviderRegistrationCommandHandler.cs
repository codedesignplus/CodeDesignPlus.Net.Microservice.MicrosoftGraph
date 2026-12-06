using Microsoft.Extensions.Logging;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CompleteProviderRegistration;

public class CompleteProviderRegistrationCommandHandler(IUserRepository repository, IPubSub pubSub, ILogger<CompleteProviderRegistrationCommandHandler> logger) : ICommandHandler<CompleteProviderRegistrationCommand, Guid>
{
    public async ValueTask<Guid> Handle(CompleteProviderRegistrationCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("CompleteProviderRegistration started. Email: {Email} | IdentityProviderId: {IdentityProviderId}", request.Email, request.IdentityProviderId);

        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        logger.LogDebug("CompleteProviderRegistration: looking up user by IdentityProviderId. IdentityProviderId: {IdentityProviderId}", request.IdentityProviderId);

        var aggregate = await repository.GetByIdentityProviderId(request.IdentityProviderId, cancellationToken);

        logger.LogDebug("CompleteProviderRegistration: GetByIdentityProviderId result. IdentityProviderId: {IdentityProviderId} | Found: {Found}", request.IdentityProviderId, aggregate is not null);

        if (aggregate is null)
        {
            logger.LogDebug("CompleteProviderRegistration: user not found by IdentityProviderId, falling back to email lookup. Email: {Email}", request.Email);

            aggregate = await repository.FindByEmailAsync(request.Email, cancellationToken);

            logger.LogDebug("CompleteProviderRegistration: FindByEmailAsync fallback result. Email: {Email} | Found: {Found}", request.Email, aggregate is not null);
        }

        ApplicationGuard.IsNull(aggregate, Errors.UserNotFound);

        // Un usuario ya ligado a otra identidad no cambia de dueno (pendings/775): se deja como esta, se avisa y el token
        // sale con su id. Vincular cuentas es una decision aparte.
        if (aggregate!.IsLinkedToAnotherIdentityProvider(request.IdentityProviderId))
        {
            logger.LogWarning("CompleteProviderRegistration skipped: the user is already linked to another identity. AggregateId: {AggregateId} | CurrentIdentityProviderId: {CurrentIdentityProviderId} | IncomingIdentityProviderId: {IdentityProviderId}", aggregate.Id, aggregate.IdentityProviderId, request.IdentityProviderId);

            return aggregate.Id;
        }

        logger.LogDebug("CompleteProviderRegistration: calling CompleteProviderRegistration on aggregate. AggregateId: {AggregateId} | IdentityProviderId: {IdentityProviderId}", aggregate!.Id, request.IdentityProviderId);

        aggregate.CompleteProviderRegistration(request.IdentityProviderId);

        await repository.UpdateAsync(aggregate, cancellationToken);

        logger.LogDebug("CompleteProviderRegistration: aggregate updated in repository. AggregateId: {AggregateId}", aggregate.Id);

        await pubSub.PublishAsync(aggregate.GetAndClearEvents(), cancellationToken);

        logger.LogInformation("CompleteProviderRegistration completed. AggregateId: {AggregateId} | Email: {Email} | IdentityProviderId: {IdentityProviderId}", aggregate.Id, request.Email, request.IdentityProviderId);

        return aggregate.Id;
    }
}
