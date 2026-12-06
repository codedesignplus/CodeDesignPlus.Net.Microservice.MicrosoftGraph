namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Role.Commands.DeleteGroup;

/// <summary>
/// Deletes the directory group of a platform role.
/// </summary>
/// <param name="Id">The identifier of the role in the roles catalog. <example>20000000-0000-0000-0000-000000000001</example></param>
[DtoGenerator]
public record DeleteGroupCommand(Guid Id) : ICommand;

public class Validator : AbstractValidator<DeleteGroupCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
    }
}
