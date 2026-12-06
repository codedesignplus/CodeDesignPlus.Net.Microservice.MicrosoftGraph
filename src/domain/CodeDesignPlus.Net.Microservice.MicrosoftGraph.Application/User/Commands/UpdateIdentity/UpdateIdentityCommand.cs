namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.UpdateIdentity;

/// <summary>
/// Updates the identity of a user in the directory: names, email, phone and identity document.
/// </summary>
/// <param name="Id">The identifier of the user in the platform. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="FirstName">The given names of the user. <example>Laura Marcela</example></param>
/// <param name="LastName">The surnames of the user. <example>Gómez Rincón</example></param>
/// <param name="DisplayName">The name shown in the directory. Optional: when empty, the given names and surnames are used. <example>Laura Gómez</example></param>
/// <param name="Email">The email address the user signs in with. <example>laura.gomez@gmail.com</example></param>
/// <param name="Phone">The mobile phone of the user, in international format. <example>+573001234567</example></param>
/// <param name="DocumentNumber">The number of the identity document, as printed on it. <example>1020456789</example></param>
/// <param name="DocumentType">The type of the identity document, from the catalog of the country.</param>
/// <param name="IsActive">Whether the account can sign in. <example>true</example></param>
[DtoGenerator]
public record UpdateIdentityCommand(Guid Id, string FirstName, string LastName, string? DisplayName, string Email, string Phone, string DocumentNumber, DocumentType DocumentType, bool IsActive) : ICommand;

public class Validator : AbstractValidator<UpdateIdentityCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.FirstName).NotEmpty().NotNull();
        RuleFor(x => x.LastName).NotEmpty().NotNull();
        RuleFor(x => x.Email).NotEmpty().NotNull();
        RuleFor(x => x.Phone).NotEmpty().NotNull();
        RuleFor(x => x.DocumentNumber).NotEmpty().NotNull();
        RuleFor(x => x.DocumentType).NotNull();
        RuleFor(x => x.DocumentType!.Code).NotEmpty().When(x => x.DocumentType is not null);
    }
}
