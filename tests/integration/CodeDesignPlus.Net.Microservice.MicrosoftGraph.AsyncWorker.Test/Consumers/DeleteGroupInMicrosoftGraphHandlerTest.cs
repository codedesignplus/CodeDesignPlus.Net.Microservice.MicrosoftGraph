using System;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Role.Commands.DeleteGroup;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.DomainEvents.Roles;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.Test.Helpers;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Repositories;
using Moq;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.Test.Consumers;

public class DeleteGroupInMicrosoftGraphHandlerTest(Server<Program> server) : ConsumerServerBase(server)
{
    [Fact]
    public async Task Pusblish_Consumer_Success()
    {
        // Arrange
        var roleAggregate = RoleAggregate.Create(Guid.NewGuid(), Guid.NewGuid(), "Admin", "This role is for admin", true);
        var roleRepository = this.Services.GetRequiredService<IRoleRepository>();
        var pubsub = this.Services.GetRequiredService<IPubSub>();
        var domainEvent = new RoleDeletedDomainEvent(roleAggregate.Id, "Admin", "This role is for admin", true);

        var group = new Domain.Models.Role
        {
            Id = roleAggregate.IdIdentityServer,
            Name = "Admin",
            Description = "This role is for admin",
            IsActive = true,
        };

        this.IdentityServerMock
            .Setup(x => x.GetGroupByIdAsync(group.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(group);

        this.IdentityServerMock
            .Setup(x => x.DeleteGroupAsync(group.Id, It.IsAny<CancellationToken>()));

        await roleRepository.CreateAsync(roleAggregate, CancellationToken.None);

        // Act
        await this.WaitForSubscriptionsAsync();
        _ = pubsub.PublishAsync(domainEvent, CancellationToken.None);

        // Assert
        // The handler deletes the group in the identity provider and then the local role.
        var deleted = await WaitUntilAsync(async () =>
            !await roleRepository.ExistsAsync<RoleAggregate>(domainEvent.AggregateId, CancellationToken.None));

        Assert.True(deleted);

        this.IdentityServerMock.Verify(m => m.DeleteGroupAsync(group.Id, It.IsAny<CancellationToken>()), Times.Once);
    }
}
