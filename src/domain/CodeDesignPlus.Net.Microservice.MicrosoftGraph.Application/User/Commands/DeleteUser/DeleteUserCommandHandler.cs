using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.DeleteUser;

public class DeleteUserCommandHandler(IUserRepository repository, IIdentityServer identityServer, ICacheManager cacheManager) : ICommandHandler<DeleteUserCommand>
{
    public async ValueTask<Unit> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var aggregate = await repository.FindAsync<UserAggregate>(request.Id, cancellationToken);

        ApplicationGuard.IsNull(aggregate, Errors.UserNotFound);

        var userExist = await identityServer.GetUserByIdAsync(aggregate.IdentityProviderId, cancellationToken);

        ApplicationGuard.IsNull(userExist, Errors.UserNotExistInIdentityServer);

        await identityServer.DeleteUserAsync(aggregate.IdentityProviderId, cancellationToken);

        await repository.DeleteAsync<UserAggregate>(aggregate.Id, cancellationToken);
        
        await cacheManager.RemoveAsync(aggregate.IdentityProviderId.ToString());

        return Unit.Value;
    }
}