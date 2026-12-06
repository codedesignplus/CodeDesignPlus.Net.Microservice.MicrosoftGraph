using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.UpdateProfile;

/// <summary>
/// Updates the whole profile of a user in the directory: identity, contact and job information.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="FirstName">The given names of the user. <example>Laura Marcela</example></param>
/// <param name="LastName">The surnames of the user. <example>Gómez Rincón</example></param>
/// <param name="DisplayName">The name shown in the directory. Optional: when empty, the given names and surnames are used. <example>Laura Gómez</example></param>
/// <param name="Email">The email address the user signs in with. <example>laura.gomez@gmail.com</example></param>
/// <param name="Phone">The mobile phone of the user, in international format. <example>+573001234567</example></param>
/// <param name="DocumentNumber">The number of the identity document, as printed on it. <example>1020456789</example></param>
/// <param name="DocumentType">The type of the identity document, from the catalog of the country.</param>
/// <param name="Contact">The contact information of the user.</param>
/// <param name="Job">The job information of the user.</param>
/// <param name="IsActive">Whether the account can sign in. <example>true</example></param>
[DtoGenerator]
public record UpdateProfileCommand(Guid Id, string FirstName, string LastName, string? DisplayName, string Email, string Phone, string DocumentNumber, DocumentType DocumentType, ContactInfo Contact, JobInfo Job, bool IsActive) : ICommand;

public class Validator : AbstractValidator<UpdateProfileCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.FirstName).NotEmpty().NotNull();
        RuleFor(x => x.LastName).NotEmpty().NotNull();
        RuleFor(x => x.Email).NotEmpty().NotNull().EmailAddress();
        RuleFor(x => x.Phone).NotEmpty().NotNull();
        RuleFor(x => x.DocumentNumber).NotEmpty().NotNull();
        RuleFor(x => x.DocumentType).NotNull();
        RuleFor(x => x.DocumentType!.Code).NotEmpty().When(x => x.DocumentType is not null);
        RuleFor(x => x.Contact).NotEmpty().NotNull();
        RuleFor(x => x.Job).NotEmpty().NotNull();
    }
}
