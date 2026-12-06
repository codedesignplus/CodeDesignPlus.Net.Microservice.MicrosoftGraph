using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.UpdateContactInfo;

public class UpdateContactInfoCommandHandler(IUserRepository repository, IMapper mapper, IIdentityServer identityServer) : ICommandHandler<UpdateContactInfoCommand>
{
    public async ValueTask<Unit> Handle(UpdateContactInfoCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var user = await repository.FindAsync<UserAggregate>(request.Id, cancellationToken);

        ApplicationGuard.IsNull(user, Errors.UserNotFound);

        var userExist = await identityServer.GetUserByIdAsync(user.IdentityProviderId, cancellationToken);

        ApplicationGuard.IsNull(userExist, Errors.UserNotExistInIdentityServer);

        await identityServer.UpdateContactInfoAsync(user.IdentityProviderId, mapper.Map<Domain.Models.ContactInfo>(request.Contact), cancellationToken);

        return Unit.Value;
    }
}