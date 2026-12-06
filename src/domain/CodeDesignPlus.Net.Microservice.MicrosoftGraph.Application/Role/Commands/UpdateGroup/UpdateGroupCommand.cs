namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Role.Commands.UpdateGroup;

/// <summary>
/// Updates the name, description and state of the directory group of a platform role.
/// </summary>
/// <param name="Id">The identifier of the role in the roles catalog. <example>20000000-0000-0000-0000-000000000001</example></param>
/// <param name="Name">The new name of the group. <example>Administrador</example></param>
/// <param name="Description">What the users of the group do. <example>Manages the residential complex: residents, finances and assemblies.</example></param>
/// <param name="IsActive">Whether the group is in use. <example>true</example></param>
[DtoGenerator]
public record UpdateGroupCommand(Guid Id, string Name, string Description, bool IsActive) : ICommand;

public class Validator : AbstractValidator<UpdateGroupCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Name).NotEmpty().NotNull();
        RuleFor(x => x.Description).NotEmpty().NotNull();
        
    }
}
