using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CreateUserFromSSO;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.DomainEvents.Users;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.Test.Helpers;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Repositories;
using Mediator;
using Moq;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.Test.Consumers;

/// <summary>
/// Un registro que la persona dejó a medias no ocupa su correo: lo reemplaza el siguiente intento, suyo o de un administrador.
/// </summary>
public class CreateUserInMicrosoftGraphHandlerTest(Server<Program> server) : ConsumerServerBase(server)
{
    private static readonly DocumentType Citizen = new(Guid.NewGuid(), "Cédula de Ciudadanía", "13");

    [Fact]
    public async Task Publish_EmailWithAnUnfinishedSignUp_CreatesTheAccountAndReplacesIt()
    {
        // Arrange
        const string email = "unfinished.signup@fake.com";
        const string other = "other.signup@fake.com";
        var identityProviderId = Guid.NewGuid();
        var repository = this.Services.GetRequiredService<IUserRepository>();
        var pubsub = this.Services.GetRequiredService<IPubSub>();

        this.IdentityServerMock.Setup(x => x.CreateUserAsync(It.IsAny<Domain.Models.User>(), It.IsAny<CancellationToken>())).ReturnsAsync(identityProviderId);

        var first = await this.SignUpAsync(email, "1023456781");
        var second = await this.SignUpAsync(email, "1023456782");
        var untouched = await this.SignUpAsync(other, "1023456783");

        Assert.False(await repository.ExistsAsync<UserAggregate>(first, CancellationToken.None));
        Assert.Equal("1023456782", (await repository.FindByEmailAsync(email, CancellationToken.None)).DocumentNumber);
        Assert.False(await repository.HasAccountAsync(email, CancellationToken.None));

        var domainEvent = UserRegisteredDomainEvent.Create(Guid.NewGuid(), "Joe", "Doe", email, "3107545252", "Joe Doe", "1023456782", Citizen, true);

        // Act
        await this.WaitForSubscriptionsAsync();
        _ = pubsub.PublishAsync(domainEvent, CancellationToken.None);

        // Assert
        Assert.True(await WaitUntilAsync(() => repository.ExistsAsync<UserAggregate>(domainEvent.AggregateId, CancellationToken.None)));
        Assert.False(await repository.ExistsAsync<UserAggregate>(second, CancellationToken.None));
        Assert.True(await repository.ExistsAsync<UserAggregate>(untouched, CancellationToken.None));
        Assert.True(await repository.HasAccountAsync(email, CancellationToken.None));
        Assert.Equal(identityProviderId, (await repository.FindByEmailAsync(email, CancellationToken.None)).IdentityProviderId);

        await Assert.ThrowsAnyAsync<Exception>(() => this.SignUpAsync(email, "1023456784"));
        Assert.True(await repository.ExistsAsync<UserAggregate>(domainEvent.AggregateId, CancellationToken.None));
    }

    private async Task<Guid> SignUpAsync(string email, string documentNumber)
    {
        using var scope = this.Services.CreateScope();

        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new CreateUserFromSSOCommand("Joe", "Doe", email, "3107545252", "Joe Doe", documentNumber, Citizen, true));
    }
}
