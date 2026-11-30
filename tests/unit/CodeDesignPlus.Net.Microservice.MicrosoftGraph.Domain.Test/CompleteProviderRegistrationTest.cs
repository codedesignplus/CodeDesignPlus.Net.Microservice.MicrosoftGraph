using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.DomainEvents;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Test;

/// <summary>
/// Un usuario ya ligado a una identidad del proveedor no se reasigna a otra (pendings/775); con la suya, o sin ninguna
/// todavía, se completa el registro como siempre.
/// </summary>
public class CompleteProviderRegistrationTest
{
    private static readonly DocumentCheckDigitRules Rules = new(["31"], [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71]);

    [Fact]
    public void CompleteProviderRegistration_UserFromSignUpWithoutIdentity_LinksItAndAnnouncesTheUser()
    {
        // Arrange
        var user = NewUserFromSignUp();
        var identity = Guid.NewGuid();

        // Act
        user.CompleteProviderRegistration(identity);

        // Assert
        Assert.Equal(identity, user.IdentityProviderId);
        Assert.IsType<UserCreatedDomainEvent>(Assert.Single(user.GetAndClearEvents()));
    }

    [Fact]
    public void CompleteProviderRegistration_SameIdentity_AnnouncesTheUserAgain()
    {
        // Arrange
        var user = NewUserFromSignUp();
        var identity = Guid.NewGuid();
        user.CompleteProviderRegistration(identity);
        user.GetAndClearEvents();

        // Act
        user.CompleteProviderRegistration(identity);

        // Assert
        Assert.Equal(identity, user.IdentityProviderId);
        Assert.Single(user.GetAndClearEvents());
    }

    [Fact]
    public void CompleteProviderRegistration_AnotherIdentity_ThrowsAndKeepsTheCurrentOne()
    {
        // Arrange
        var user = NewUserFromSignUp();
        var current = Guid.NewGuid();
        user.CompleteProviderRegistration(current);
        user.GetAndClearEvents();

        // Act
        var exception = Assert.Throws<CodeDesignPlusException>(() => user.CompleteProviderRegistration(Guid.NewGuid()));

        // Assert
        Assert.Equal(Errors.IdentityProviderIdAlreadyAssigned.Code, exception.Code);
        Assert.Equal(current, user.IdentityProviderId);
        Assert.Empty(user.GetAndClearEvents());
    }

    [Fact]
    public void IsLinkedToAnotherIdentityProvider_WithoutIdentity_IsFalse()
    {
        // Arrange
        var user = NewUserFromSignUp();

        // Act
        var linked = user.IsLinkedToAnotherIdentityProvider(Guid.NewGuid());

        // Assert
        Assert.False(linked);
    }

    private static UserAggregate NewUserFromSignUp()
    {
        return UserAggregate.CreateFromSSO(Guid.NewGuid(), "Joe", "Doe", "joe@fake.com", "+573105550131", "Joe Doe", "1023456781", new DocumentType(Guid.NewGuid(), "Cédula de Ciudadanía", "13"), true, Rules);
    }
}
