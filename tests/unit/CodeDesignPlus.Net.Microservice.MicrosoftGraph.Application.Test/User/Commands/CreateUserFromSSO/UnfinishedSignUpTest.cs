using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CreateUserFromSSO;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.ReplicateUser;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Test.User.Commands.CreateUserFromSSO;

/// <summary>
/// El registro que quedó a medias se descarta antes de guardar el nuevo; con una cuenta ya ligada no se toca nada.
/// </summary>
public class UnfinishedSignUpTest
{
    private const string Email = "joe@fake.com";

    private static readonly DocumentType Citizen = new(Guid.NewGuid(), "Cédula de Ciudadanía", "13");

    private readonly Mock<IUserRepository> repository = new();

    private Task SignUpAsync() => new CreateUserFromSSOCommandHandler(repository.Object, Microsoft.Extensions.Options.Options.Create(new UserDocumentOptions { CheckDigitDocumentTypes = ["31"], CheckDigitWeights = [3, 7] })).Handle(new CreateUserFromSSOCommand("Joe", "Doe", Email, "3107545252", "Joe Doe", "1023456781", Citizen, true), CancellationToken.None).AsTask();

    private Task ReplicateAsync() => new ReplicateUserCommandHandler(repository.Object, Mock.Of<IPubSub>()).Handle(new ReplicateUserCommand(Guid.NewGuid(), Guid.NewGuid(), Domain.Enums.IdentityProvider.MicrosoftEntraExternalId, "Joe", "Doe", Email, "3107545252", "Joe Doe", "1023456781", Citizen, true), CancellationToken.None).AsTask();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_EmailWithoutAccount_DiscardsTheUnfinishedSignUpBeforeSaving(bool signUp)
    {
        // Arrange
        var steps = new List<string>();
        repository.Setup(x => x.DiscardUnfinishedSignUpAsync(Email, It.IsAny<CancellationToken>())).Callback(() => steps.Add("discard")).Returns(Task.CompletedTask);
        repository.Setup(x => x.CreateAsync(It.IsAny<UserAggregate>(), It.IsAny<CancellationToken>())).Callback(() => steps.Add("create")).Returns(Task.CompletedTask);

        // Act
        await (signUp ? SignUpAsync() : ReplicateAsync());

        // Assert
        Assert.Equal(["discard", "create"], steps);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_EmailWithAccount_ThrowsAndChangesNothing(bool signUp)
    {
        // Arrange
        repository.Setup(x => x.HasAccountAsync(Email, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        await Assert.ThrowsAsync<CodeDesignPlusException>(() => signUp ? SignUpAsync() : ReplicateAsync());

        // Assert
        repository.Verify(x => x.DiscardUnfinishedSignUpAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(x => x.CreateAsync(It.IsAny<UserAggregate>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
