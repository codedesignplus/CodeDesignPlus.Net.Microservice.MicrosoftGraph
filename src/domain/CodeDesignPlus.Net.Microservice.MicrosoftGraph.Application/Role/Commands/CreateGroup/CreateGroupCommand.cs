namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Role.Commands.CreateGroup;

/// <summary>
/// Creates the directory group of a platform role, so that users with that role can be added to it.
/// </summary>
/// <param name="Id">The identifier of the role in the roles catalog; the group keeps it as its key. <example>20000000-0000-0000-0000-000000000001</example></param>
/// <param name="Name">The name of the group, the same as the role. <example>Administrador</example></param>
/// <param name="Description">What the users of the group do. <example>Manages the residential complex: residents, finances and assemblies.</example></param>
/// <param name="IsActive">Whether the group is in use. <example>true</example></param>
[DtoGenerator]
public record CreateGroupCommand(Guid Id, string Name, string Description, bool IsActive) : ICommand;

public class Validator : AbstractValidator<CreateGroupCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Name).NotEmpty().NotNull();
        RuleFor(x => x.Description).NotEmpty().NotNull();
    }
}
