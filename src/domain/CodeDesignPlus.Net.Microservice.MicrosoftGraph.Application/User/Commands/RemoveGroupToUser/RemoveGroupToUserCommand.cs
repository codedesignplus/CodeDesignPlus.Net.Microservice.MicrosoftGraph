namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.RemoveGroupToUser;

/// <summary>
/// Removes a user from the directory group of a role. Removing a user from a group it does not belong to changes nothing.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="Role">The identifier of the role in the roles catalog; it is the same in every environment. <example>20000000-0000-0000-0000-000000000001</example></param>
[DtoGenerator]
public record RemoveGroupToUserCommand(Guid Id, Guid Role) : ICommand;

public class Validator : AbstractValidator<RemoveGroupToUserCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Role).NotEmpty().NotNull();
    }
}
