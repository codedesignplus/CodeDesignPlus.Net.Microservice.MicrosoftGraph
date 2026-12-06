namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.DeleteUser;

/// <summary>
/// Deletes a user from the directory. The user can no longer sign in.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
[DtoGenerator]
public record DeleteUserCommand(Guid Id) : ICommand;

public class Validator : AbstractValidator<DeleteUserCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
    }
}
