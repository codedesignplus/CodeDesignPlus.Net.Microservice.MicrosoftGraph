using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CompleteProviderRegistration;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CreateUserFromSSO;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.EnsureUserFromIdentityProvider;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Models;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ApplicationErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Errors;
using DomainErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Errors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Test.User.Commands.EnsureUserFromIdentityProvider;

/// <summary>
/// Al emitir el token, quien se registró con la API nativa de Entra (sin <c>OnAttributeCollectionSubmit</c>) recibe su
/// usuario creado justo a tiempo con lo que guardó el directorio; quien ya existe sigue como hoy (pendings/775).
/// </summary>
public class EnsureUserFromIdentityProviderCommandHandlerTest
{
    private static readonly DocumentType Cedula = new(Guid.Parse("c0d0c000-0000-0000-0000-000000000013"), "Cédula de Ciudadanía", "13");
    private static readonly DocumentType TaxId = new(Guid.Parse("c0d0c000-0000-0000-0000-000000000031"), "NIT", "31");

    private readonly Mock<IUserRepository> repository = new();
    private readonly Mock<IIdentityServer> identityServer = new();
    private readonly Mock<ITypeDocumentCatalog> catalog = new();
    private readonly Mock<IMediator> mediator = new();
    private readonly EnsureUserFromIdentityProviderCommandHandler handler;

    private readonly Guid identity = Guid.NewGuid();
    private readonly Guid userId = Guid.NewGuid();

    public EnsureUserFromIdentityProviderCommandHandlerTest()
    {
        catalog.Setup(x => x.FindByCode("13")).Returns(Cedula);
        catalog.Setup(x => x.FindByCode("31")).Returns(TaxId);

        repository.Setup(x => x.GetByIdentityProviderId(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((UserAggregate)null!);
        repository.Setup(x => x.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((UserAggregate)null!);

        mediator.Setup(x => x.Send(It.IsAny<CompleteProviderRegistrationCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(userId);

        var options = Microsoft.Extensions.Options.Options.Create(new UserDocumentOptions { CheckDigitDocumentTypes = ["31"], CheckDigitWeights = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71] });
        var validation = new SignUpValidation(repository.Object, catalog.Object, options);

        handler = new EnsureUserFromIdentityProviderCommandHandler(repository.Object, identityServer.Object, validation, mediator.Object, NullLogger<EnsureUserFromIdentityProviderCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_NewUserFromNativeSignUp_CreatesItFromTheDirectoryAndCompletesTheRegistration()
    {
        // Arrange
        this.TheDirectoryHas(new SignUpProfile(identity, "joe@fake.com", "Joe", "Doe", null, "+573105550131", "13", "1023456781"));

        // Act
        var result = await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "joe@fake.com"), CancellationToken.None);

        // Assert
        Assert.Equal(userId, result);
        mediator.Verify(x => x.Send(It.Is<CreateUserFromSSOCommand>(c => c.Email == "joe@fake.com" && c.FirstName == "Joe" && c.LastName == "Doe" && c.DisplayName == "Joe Doe" && c.Phone == "+573105550131" && c.DocumentNumber == "1023456781" && c.DocumentType == Cedula && c.IsActive), It.IsAny<CancellationToken>()), Times.Once);
        mediator.Verify(x => x.Send(It.Is<CompleteProviderRegistrationCommand>(c => c.Email == "joe@fake.com" && c.IdentityProviderId == identity), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_TokenCarriesTheUpn_UsesTheEmailOfTheDirectory()
    {
        // Arrange
        this.TheDirectoryHas(new SignUpProfile(identity, "joe@fake.com", "Joe", "Doe", "Joe D.", "+573105550131", "13", "1023456781"));

        // Act
        await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, $"{identity}@kappali.onmicrosoft.com"), CancellationToken.None);

        // Assert
        mediator.Verify(x => x.Send(It.Is<CreateUserFromSSOCommand>(c => c.Email == "joe@fake.com" && c.DisplayName == "Joe D."), It.IsAny<CancellationToken>()), Times.Once);
        mediator.Verify(x => x.Send(It.Is<CompleteProviderRegistrationCommand>(c => c.Email == "joe@fake.com"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UserExistsByIdentity_CompletesTheRegistrationWithoutReadingTheDirectory()
    {
        // Arrange
        var user = NewUser("joe@fake.com");
        user.CompleteProviderRegistration(identity);
        repository.Setup(x => x.GetByIdentityProviderId(identity, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        var result = await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "joe@fake.com"), CancellationToken.None);

        // Assert
        Assert.Equal(userId, result);
        identityServer.Verify(x => x.GetSignUpProfileAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        mediator.Verify(x => x.Send(It.IsAny<CreateUserFromSSOCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        mediator.Verify(x => x.Send(It.Is<CompleteProviderRegistrationCommand>(c => c.IdentityProviderId == identity), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_UserFromHostedSignUpWithoutIdentity_CompletesTheRegistrationByEmail()
    {
        // Arrange
        repository.Setup(x => x.FindByEmailAsync("joe@fake.com", It.IsAny<CancellationToken>())).ReturnsAsync(NewUser("joe@fake.com"));

        // Act
        await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "joe@fake.com"), CancellationToken.None);

        // Assert
        identityServer.Verify(x => x.GetSignUpProfileAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        mediator.Verify(x => x.Send(It.IsAny<CreateUserFromSSOCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        mediator.Verify(x => x.Send(It.Is<CompleteProviderRegistrationCommand>(c => c.Email == "joe@fake.com" && c.IdentityProviderId == identity), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_InvalidDocumentInTheDirectory_ThrowsAndCreatesNothing()
    {
        // Arrange
        this.TheDirectoryHas(new SignUpProfile(identity, "acme@fake.com", "Acme", "SAS", null, "+573105550131", "31", "900765432"));

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(async () => await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "acme@fake.com"), CancellationToken.None));

        // Assert
        var failure = Assert.Single(exception.Errors);

        Assert.Equal("DocumentNumber", failure.PropertyName);
        Assert.Equal(DomainErrors.DocumentCheckDigitIsMissing.Code, failure.ErrorCode);
        mediator.Verify(x => x.Send(It.IsAny<CreateUserFromSSOCommand>(), It.IsAny<CancellationToken>()), Times.Never);
        mediator.Verify(x => x.Send(It.IsAny<CompleteProviderRegistrationCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_EmailTakenWithoutBeingFoundByIt_ThrowsUserAlreadyExistsAndCreatesNothing()
    {
        // Arrange
        this.TheDirectoryHas(new SignUpProfile(identity, "joe@fake.com", "Joe", "Doe", null, "+573105550131", "13", "1023456781"));
        repository.Setup(x => x.HasAccountAsync("joe@fake.com", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(async () => await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "joe@fake.com"), CancellationToken.None));

        // Assert
        var failure = Assert.Single(exception.Errors);

        Assert.Equal("Email", failure.PropertyName);
        Assert.Equal(ApplicationErrors.UserAlreadyExists.Code, failure.ErrorCode);
        mediator.Verify(x => x.Send(It.IsAny<CreateUserFromSSOCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_MissingDocumentTypeInTheDirectory_ThrowsDocumentTypeIsRequired()
    {
        // Arrange
        this.TheDirectoryHas(new SignUpProfile(identity, "joe@fake.com", "Joe", "Doe", null, "+573105550131", null, "1023456781"));

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(async () => await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "joe@fake.com"), CancellationToken.None));

        // Assert
        Assert.Equal(ApplicationErrors.DocumentTypeIsRequired.Code, Assert.Single(exception.Errors).ErrorCode);
    }

    [Fact]
    public async Task Handle_UserNotInTheDirectory_ThrowsUserNotExistInIdentityServer()
    {
        // Arrange
        identityServer.Setup(x => x.GetSignUpProfileAsync(identity, It.IsAny<CancellationToken>())).ReturnsAsync((SignUpProfile?)null);

        // Act
        var exception = await Assert.ThrowsAsync<CodeDesignPlusException>(async () => await handler.Handle(new EnsureUserFromIdentityProviderCommand(identity, "joe@fake.com"), CancellationToken.None));

        // Assert
        Assert.Equal(ApplicationErrors.UserNotExistInIdentityServer.Code, exception.Code);
    }

    private void TheDirectoryHas(SignUpProfile profile)
    {
        identityServer.Setup(x => x.GetSignUpProfileAsync(profile.Id, It.IsAny<CancellationToken>())).ReturnsAsync(profile);
    }

    private static UserAggregate NewUser(string email)
    {
        return UserAggregate.CreateFromSSO(Guid.NewGuid(), "Joe", "Doe", email, "+573105550131", "Joe Doe", "1023456781", Cedula, true, DocumentCheckDigitRules.None);
    }
}
