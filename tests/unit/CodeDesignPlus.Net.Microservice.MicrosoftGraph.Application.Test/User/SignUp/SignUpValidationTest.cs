using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.Queries.GetAll;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Models;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;
using ApplicationErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Errors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Test.User.SignUp;

/// <summary>
/// Las reglas del registro, las mismas para el formulario alojado, la app móvil y el alta justo a tiempo (pendings/775).
/// </summary>
public class SignUpValidationTest
{
    private static readonly DocumentType Cedula = new(Guid.Parse("c0d0c000-0000-0000-0000-000000000013"), "Cédula de Ciudadanía", "13");

    private readonly Mock<IUserRepository> repository = new();
    private readonly Mock<ITypeDocumentCatalog> catalog = new();
    private readonly SignUpValidation validation;

    public SignUpValidationTest()
    {
        catalog.Setup(x => x.FindByCode("13")).Returns(Cedula);

        validation = new SignUpValidation(repository.Object, catalog.Object, Microsoft.Extensions.Options.Options.Create(new UserDocumentOptions()));
    }

    [Fact]
    public async Task ValidateAsync_ValidData_ResolvesTheDocumentType()
    {
        // Act
        var result = await validation.ValidateAsync(Data(), checkEmailIsTaken: true, CancellationToken.None);

        // Assert
        Assert.True(result.IsValid);
        Assert.Equal(Cedula, result.DocumentType);
    }

    [Fact]
    public async Task ValidateAsync_UnknownDocumentType_RejectsTheTypeAndSkipsTheNumber()
    {
        // Act
        var result = await validation.ValidateAsync(Data() with { DocumentType = "99" }, checkEmailIsTaken: true, CancellationToken.None);

        // Assert
        var violation = Assert.Single(result.Violations);

        Assert.Equal(nameof(SignUpData.DocumentType), violation.Field);
        Assert.Equal(ApplicationErrors.DocumentTypeNotFound.Code, violation.Error.Code);
    }

    [Fact]
    public async Task ValidateAsync_MalformedEmail_RejectsItWithoutLookingItUp()
    {
        // Act
        var result = await validation.ValidateAsync(Data() with { Email = "joe.fake.com" }, checkEmailIsTaken: true, CancellationToken.None);

        // Assert
        Assert.Equal(ApplicationErrors.EmailIsInvalid.Code, Assert.Single(result.Violations).Error.Code);
        repository.Verify(x => x.HasAccountAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ValidateAsync_EmailAlreadyRegistered_RejectsTheEmail()
    {
        // Arrange
        repository.Setup(x => x.HasAccountAsync("joe@fake.com", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var result = await validation.ValidateAsync(Data(), checkEmailIsTaken: true, CancellationToken.None);

        // Assert
        var violation = Assert.Single(result.Violations);

        Assert.Equal(nameof(SignUpData.Email), violation.Field);
        Assert.Equal(ApplicationErrors.UserAlreadyExists.Code, violation.Error.Code);
    }

    [Fact]
    public async Task ValidateAsync_EmailCheckNotRequested_DoesNotLookTheEmailUp()
    {
        // Arrange
        repository.Setup(x => x.HasAccountAsync("joe@fake.com", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var result = await validation.ValidateAsync(Data(), checkEmailIsTaken: false, CancellationToken.None);

        // Assert
        Assert.True(result.IsValid);
        repository.Verify(x => x.HasAccountAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetAllTypeDocuments_ReturnsTheCatalogInItsOrder()
    {
        // Arrange
        catalog.Setup(x => x.GetAll()).Returns([new CountryDocumentType(Cedula.Id, "13", "Cédula de Ciudadanía", "CC"), new CountryDocumentType(Guid.NewGuid(), "31", "NIT", "NIT")]);
        var handler = new GetAllTypeDocumentsQueryHandler(catalog.Object);

        // Act
        var types = await handler.Handle(new GetAllTypeDocumentsQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(["13", "31"], types.Select(x => x.Code));
        Assert.Equal("CC", types[0].Abbreviation);
    }

    private static SignUpData Data()
    {
        return new SignUpData("joe@fake.com", "Joe", "Doe", null, "13", "1023456781", "+573105550131");
    }
}
