using System.Net;
using System.Text;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.GraphClient;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.IdentityServer;
using MapsterMapper;
using Microsoft.Graph;
using Microsoft.Kiota.Abstractions.Authentication;
using Newtonsoft.Json.Linq;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Test.Services;

/// <summary>
/// <c>mail</c> es de donde sale el claim <c>email</c> del token: tiene que ser siempre el correo con el que la persona inicia
/// sesión. Se comprueba sobre el cuerpo que de verdad sale hacia Graph.
/// </summary>
public class IdentityServerMailTest
{
    private static readonly Guid UserId = Guid.Parse("5d1c2b0e-6f1f-4a53-9b6d-0d9c1f1f7a11");

    private readonly RecordingHandler handler = new();
    private readonly IdentityServer identityServer;

    public IdentityServerMailTest()
    {
        var options = Options.Create(new GraphOptions
        {
            IssuerIdentity = "fake.onmicrosoft.com",
            DocumentNumberClaim = "extension_appid_DocumentNumber",
            DocumentTypeClaim = "extension_appid_DocumentType",
            PhoneClaim = "extension_appid_Phone",
        });

        var client = new Mock<IGraphClient>();
        client.SetupGet(x => x.Client).Returns(new GraphServiceClient(new HttpClient(handler), new AnonymousAuthenticationProvider()));

        identityServer = new IdentityServer(client.Object, Mock.Of<IMapper>(), Mock.Of<ILogger<IdentityServer>>(), options);
    }

    [Fact]
    public async Task CreateUserAsync_SendsTheSignInEmailAsMail()
    {
        // Act
        await identityServer.CreateUserAsync(NewUser(), CancellationToken.None);

        // Assert
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("joe@fake.com", (string?)handler.Body["mail"]);
        Assert.Equal((string?)handler.Body["identities"]![0]!["issuerAssignedId"], (string?)handler.Body["mail"]);
    }

    /// <summary>
    /// Actualizar los datos no cambia la identidad, así que tampoco puede cambiar <c>mail</c>.
    /// </summary>
    [Fact]
    public async Task UpdateUserAsync_NeverSendsMail()
    {
        // Act
        await identityServer.UpdateUserAsync(UserId, NewUser(), CancellationToken.None);

        // Assert
        Assert.Equal(HttpMethod.Patch, handler.Method);
        Assert.Null(handler.Body["mail"]);
    }

    /// <summary>
    /// El correo de contacto no es el de ingreso: va a <c>otherMails</c>.
    /// </summary>
    [Fact]
    public async Task UpdateContactInfoAsync_SendsEveryContactEmailAsOtherMailsAndNeverAsMail()
    {
        // Arrange
        var contact = new Domain.Models.ContactInfo { City = "Fake City", Email = ["someone.else@fake.com", "second@fake.com"] };

        // Act
        await identityServer.UpdateContactInfoAsync(UserId, contact, CancellationToken.None);

        // Assert
        Assert.Null(handler.Body["mail"]);
        Assert.Equal(["someone.else@fake.com", "second@fake.com"], handler.Body["otherMails"]!.Values<string>());
    }

    /// <summary>
    /// Sin correos de contacto, que es lo que manda la pantalla, el resto de los datos llega igual.
    /// </summary>
    [Fact]
    public async Task UpdateContactInfoAsync_WithoutContactEmails_SendsTheRest()
    {
        // Arrange
        var contact = new Domain.Models.ContactInfo { City = "Fake City", Email = [] };

        // Act
        await identityServer.UpdateContactInfoAsync(UserId, contact, CancellationToken.None);

        // Assert
        Assert.Equal("Fake City", (string?)handler.Body["city"]);
        Assert.Null(handler.Body["mail"]);
    }

    private static Domain.Models.User NewUser() => new()
    {
        Id = UserId,
        FirstName = "Joe",
        LastName = "Doe",
        DisplayName = "Joe Doe",
        Email = "joe@fake.com",
        Phone = "+573105550131",
        DocumentNumber = "1023456781",
        Password = "fake-password",
        IsActive = true,
    };

    /// <summary>
    /// Guarda lo que se envía y responde con un usuario, sin salir a la red.
    /// </summary>
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }

        public JObject Body { get; private set; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            this.Method = request.Method;
            this.Body = JObject.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($$"""{"id":"{{UserId}}"}""", Encoding.UTF8, "application/json"),
            };
        }
    }
}
