using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.UpdateJob;

public class UpdateJobCommandHandler(IUserRepository repository, IMapper mapper, IIdentityServer identityServer) : ICommandHandler<UpdateJobCommand>
{
    public async ValueTask<Unit> Handle(UpdateJobCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        var user = await repository.FindAsync<UserAggregate>(request.Id, cancellationToken);

        ApplicationGuard.IsNull(user, Errors.UserNotFound);

        var userExist = await identityServer.GetUserByIdAsync(user.IdentityProviderId, cancellationToken);

        ApplicationGuard.IsNull(userExist, Errors.UserNotExistInIdentityServer);

        await identityServer.UpdateJobInfoAsync(user.IdentityProviderId, mapper.Map<Domain.Models.JobInfo>(request.Job), cancellationToken);

        return Unit.Value;
    }
}