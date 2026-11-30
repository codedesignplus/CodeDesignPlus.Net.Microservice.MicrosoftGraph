using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CompleteProviderRegistration;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Test.User.Commands.CompleteProviderRegistration;

/// <summary>
/// Completar el registro del proveedor no cambia de dueño a un usuario que ya está ligado a otra identidad (pendings/775).
/// </summary>
public class CompleteProviderRegistrationCommandHandlerTest
{
    private readonly Mock<IUserRepository> repository = new();
    private readonly Mock<IPubSub> pubSub = new();
    private readonly CompleteProviderRegistrationCommandHandler handler;

    public CompleteProviderRegistrationCommandHandlerTest()
    {
        repository.Setup(x => x.GetByIdentityProviderId(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((UserAggregate)null!);

        handler = new CompleteProviderRegistrationCommandHandler(repository.Object, pubSub.Object, NullLogger<CompleteProviderRegistrationCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_UserLinkedToAnotherIdentity_ReturnsItsIdWithoutOverwritingIt()
    {
        // Arrange
        var current = Guid.NewGuid();
        var user = NewUser();
        user.CompleteProviderRegistration(current);
        user.GetAndClearEvents();
        repository.Setup(x => x.FindByEmailAsync("joe@fake.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        var result = await handler.Handle(new CompleteProviderRegistrationCommand("joe@fake.com", Guid.NewGuid()), CancellationToken.None);

        // Assert
        Assert.Equal(user.Id, result);
        Assert.Equal(current, user.IdentityProviderId);
        repository.Verify(x => x.UpdateAsync(It.IsAny<UserAggregate>(), It.IsAny<CancellationToken>()), Times.Never);
        pubSub.Verify(x => x.PublishAsync(It.IsAny<IReadOnlyList<IDomainEvent>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_UserWithoutIdentity_LinksItAndAnnouncesIt()
    {
        // Arrange
        var identity = Guid.NewGuid();
        var user = NewUser();
        repository.Setup(x => x.FindByEmailAsync("joe@fake.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);

        // Act
        await handler.Handle(new CompleteProviderRegistrationCommand("joe@fake.com", identity), CancellationToken.None);

        // Assert
        Assert.Equal(identity, user.IdentityProviderId);
        repository.Verify(x => x.UpdateAsync(user, It.IsAny<CancellationToken>()), Times.Once);
        pubSub.Verify(x => x.PublishAsync(It.Is<IReadOnlyList<IDomainEvent>>(events => events.Count == 1), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static UserAggregate NewUser()
    {
        return UserAggregate.CreateFromSSO(Guid.NewGuid(), "Joe", "Doe", "joe@fake.com", "+573105550131", "Joe Doe", "1023456781", new DocumentType(Guid.NewGuid(), "Cédula de Ciudadanía", "13"), true, DocumentCheckDigitRules.None);
    }
}
