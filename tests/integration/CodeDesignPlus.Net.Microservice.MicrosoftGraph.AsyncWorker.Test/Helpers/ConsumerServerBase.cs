using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;
using Moq;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.AsyncWorker.Test.Helpers;

public abstract class ConsumerServerBase : ServerBase<Program>, IClassFixture<Server<Program>>
{
    private const int maxRetries = 3;

    public Mock<IIdentityServer> IdentityServerMock { get; set; } = new Mock<IIdentityServer>();

    public ConsumerServerBase(Server<Program> server) : base(server)
    {
        server.InMemoryCollection = (x) =>
        {
            x.Add("Vault:Enable", "false");
            x.Add("Vault:Address", "http://localhost:8200");
            x.Add("Vault:Token", "root");
            x.Add("Vault:Transit:SecretContexts:vault_transit_password_temp", "test");
            x.Add("Solution", "CodeDesignPlus");
            x.Add("AppName", "my-test");
            x.Add("RabbitMQ:UserName", "guest");
            x.Add("RabbitMQ:Password", "guest");
            x.Add("Security:ValidAudiences:0", Guid.NewGuid().ToString());
            x.Add("Security:ValidIssuer", "https://login.microsoftonline.com/00000000-0000-0000-0000-000000000000/v2.0");
            x.Add("ServiceBus:Enable", "false");
            x.Add("RabbitMQ:Enable", "true");
            x.Add("RabbitMQ:RetryInterval", "5000");
        };

        server.ConfigureServices = ConfigureServices;
    }

    private void ConfigureServices(IServiceCollection services)
    {
        var identityServerDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IIdentityServer));

        if (identityServerDescriptor != null)
            services.Remove(identityServerDescriptor);

        services.AddSingleton<IIdentityServer>(this.IdentityServerMock.Object);

        // Vault is disabled in the tests, so IVaultTransit is not registered; the user handlers need it.
        services.AddSingleton(new Moq.Mock<CodeDesignPlus.Net.Vault.Abstractions.IVaultTransit>().Object);
    }

    /// <summary>
    /// Waits until every event handler of the worker is bound to its queue. An event published before
    /// the binding exists is dropped by the broker, so the tests must not publish earlier.
    /// </summary>
    protected async Task WaitForSubscriptionsAsync()
    {
        var tracker = this.Services.GetRequiredService<ISubscriptionTracker>();
        var deadline = DateTime.UtcNow.AddSeconds(60);

        while (!tracker.AllReady && DateTime.UtcNow < deadline)
            await Task.Delay(TimeSpan.FromMilliseconds(250));

        Assert.True(tracker.AllReady, $"Only {tracker.ReadyCount} of {tracker.ExpectedCount} event handlers subscribed. Failed: {string.Join(", ", tracker.FailedHandlers)}.");
    }

    /// <summary>
    /// Polls the condition until it holds or the time runs out, for effects that remove data instead of creating it.
    /// </summary>
    protected static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);

        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
                return true;

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }

        return await condition();
    }

    protected static async Task<T> Retry<T>(Func<Task<T>> process)
    {
        T item = default!;

        var currentRetry = 0;

        do
        {
            item = await process();

            if (item == null)
            {
                currentRetry++;
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        } while (item == null && currentRetry < maxRetries);

        return item;
    }
}
