namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.AddGroupToUser;

/// <summary>
/// Adds a user to the directory group of a role. Adding a user to a group it already belongs to changes nothing.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="Role">The identifier of the role in the roles catalog; it is the same in every environment. <example>20000000-0000-0000-0000-000000000001</example></param>
[DtoGenerator]
public record AddGroupToUserCommand(Guid Id, Guid Role) : ICommand;

public class Validator : AbstractValidator<AddGroupToUserCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Role).NotEmpty().NotNull();
    }
}
