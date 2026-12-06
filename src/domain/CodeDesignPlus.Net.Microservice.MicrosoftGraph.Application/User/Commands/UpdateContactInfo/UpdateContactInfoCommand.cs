using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.UpdateContactInfo;

/// <summary>
/// Updates the contact information of a user in the directory.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="Contact">The contact information of the user.</param>
[DtoGenerator]
public record UpdateContactInfoCommand(Guid Id, ContactInfo Contact) : ICommand;

public class Validator : AbstractValidator<UpdateContactInfoCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Contact).NotEmpty().NotNull();
    }
}
