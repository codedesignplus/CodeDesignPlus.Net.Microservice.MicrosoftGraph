using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.IdentityServer;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.TypeDocumentCatalog;
using Microsoft.Graph.Models;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Test.Services;

/// <summary>
/// Lo que se lee del directorio para crear justo a tiempo al usuario del registro nativo (pendings/775), y la lista de tipos
/// de documento que se ofrece sin sesión.
/// </summary>
public class SignUpProfileTest
{
    private static readonly GraphOptions Options = new()
    {
        DocumentNumberClaim = "extension_17aa212c04384bec8b49961f4d1acb45_DocumentNumber",
        DocumentTypeClaim = "extension_17aa212c04384bec8b49961f4d1acb45_DocumentType",
        PhoneClaim = "extension_17aa212c04384bec8b49961f4d1acb45_Phone"
    };

    [Fact]
    public void ToSignUpProfile_LocalAccountWithoutMail_TakesTheEmailFromItsSignInIdentity()
    {
        // Arrange
        var user = NewGraphUser(mail: null);

        // Act
        var profile = IdentityServer.ToSignUpProfile(user, Options);

        // Assert
        Assert.Equal("joe@fake.com", profile.Email);
    }

    [Fact]
    public void ToSignUpProfile_WithMail_PrefersIt()
    {
        // Arrange
        var user = NewGraphUser(mail: "joe.mail@fake.com");

        // Act
        var profile = IdentityServer.ToSignUpProfile(user, Options);

        // Assert
        Assert.Equal("joe.mail@fake.com", profile.Email);
    }

    [Fact]
    public void ToSignUpProfile_ReadsTheConfiguredExtensionAttributes()
    {
        // Arrange
        var user = NewGraphUser(mail: null);

        // Act
        var profile = IdentityServer.ToSignUpProfile(user, Options);

        // Assert
        Assert.Equal(("Joe", "Doe", "+573105550131", "13", "1023456781"), (profile.GivenName, profile.Surname, profile.Phone, profile.DocumentType, profile.DocumentNumber));
    }

    [Fact]
    public void ToSignUpProfile_WithoutExtensionAttributes_LeavesThemEmpty()
    {
        // Arrange
        var user = NewGraphUser(mail: null);
        user.AdditionalData = new Dictionary<string, object>();

        // Act
        var profile = IdentityServer.ToSignUpProfile(user, Options);

        // Assert
        Assert.Null(profile.DocumentType);
    }

    [Fact]
    public void GetAll_ColombianCatalog_ReturnsEveryTypeWithItsAbbreviation()
    {
        // Arrange
        var catalog = new TypeDocumentCatalog(TypeDocumentCatalog.Load("co"));

        // Act
        var types = catalog.GetAll();

        // Assert
        Assert.Equal("CC", Assert.Single(types, x => x.Code == "13").Abbreviation);
    }

    private static User NewGraphUser(string? mail)
    {
        return new User
        {
            Id = Guid.NewGuid().ToString(),
            GivenName = "Joe",
            Surname = "Doe",
            Mail = mail,
            Identities =
            [
                new ObjectIdentity { SignInType = "userPrincipalName", IssuerAssignedId = "x@kappali.onmicrosoft.com" },
                new ObjectIdentity { SignInType = "emailAddress", IssuerAssignedId = "joe@fake.com" }
            ],
            AdditionalData = new Dictionary<string, object>
            {
                [Options.PhoneClaim] = "+573105550131",
                [Options.DocumentTypeClaim] = "13",
                [Options.DocumentNumberClaim] = "1023456781"
            }
        };
    }
}
