using System.Net;
using System.Reflection;
using CodeDesignPlus.Net.Core.Abstractions.Options;
using CodeDesignPlus.Net.Exceptions;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.Middlewares;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.TypeDocument.Queries.GetAll;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.CompleteProviderRegistration;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Commands.EnsureUserFromIdentityProvider;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.RateLimiting;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Test.Helpers;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Newtonsoft.Json.Linq;
using ApplicationErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Errors;
using DomainErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Errors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Test.Controllers;

/// <summary>
/// Lo que la app móvil usa para registrarse con la API nativa de Entra (pendings/775): la validación previa sin sesión, los
/// tipos de documento sin sesión y el alta justo a tiempo al emitir el token.
/// </summary>
public class IdentityProviderSignUpTest
{
    private readonly Mock<IMediator> mediator = new();
    private readonly IdentityProviderController controller;

    public IdentityProviderSignUpTest()
    {
        new RealSignUpValidation().Wire(mediator);

        controller = new IdentityProviderController(mediator.Object, NullLogger<IdentityProviderController>.Instance);
    }

    [Fact]
    public async Task ValidateSignUp_ValidData_ReturnsNoContent()
    {
        // Act
        var result = await controller.ValidateSignUp(BuildRequest(), CancellationToken.None);

        // Assert
        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task ValidateSignUp_TaxIdWithoutCheckDigit_RejectsTheDocumentNumber()
    {
        // Arrange
        var request = BuildRequest(documentType: "31", documentNumber: "900765432");

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => controller.ValidateSignUp(request, CancellationToken.None));

        // Assert
        var failure = Assert.Single(exception.Errors);

        Assert.Equal("DocumentNumber", failure.PropertyName);
        Assert.Equal(DomainErrors.DocumentCheckDigitIsMissing.Code, failure.ErrorCode);
    }

    [Fact]
    public async Task ValidateSignUp_EmailAlreadyRegistered_RejectsTheEmail()
    {
        // Arrange
        var request = BuildRequest(email: RealSignUpValidation.ExistingEmail);

        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => controller.ValidateSignUp(request, CancellationToken.None));

        // Assert
        var failure = Assert.Single(exception.Errors);

        Assert.Equal("Email", failure.PropertyName);
        Assert.Equal(ApplicationErrors.UserAlreadyExists.Code, failure.ErrorCode);
    }

    [Fact]
    public async Task ValidateSignUp_EverythingMissing_ReportsEveryFieldAtOnce()
    {
        // Act
        var exception = await Assert.ThrowsAsync<ValidationException>(() => controller.ValidateSignUp(new ValidateSignUpRequest(), CancellationToken.None));

        // Assert
        Assert.Equal(["Email", "GivenName", "Surname", "Phone", "DocumentType", "DocumentNumber"], exception.Errors.Select(x => x.PropertyName));
    }

    [Fact]
    public async Task ValidateSignUp_Rejected_AnswersTheStandardProblemDetailsWithTheFieldTheCodeAndTheReason()
    {
        // Arrange
        var request = BuildRequest(documentType: "31", documentNumber: "900765432");
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = CreateExceptionMiddleware(_ => controller.ValidateSignUp(request, CancellationToken.None));

        ErrorLanguage.Current = "es";

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.Body.Position = 0;
        var json = JObject.Parse(await new StreamReader(context.Response.Body).ReadToEndAsync());
        var invalidParam = Assert.Single(json["extensions"]!["invalid_params"]!);

        Assert.Equal((int)HttpStatusCode.BadRequest, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        Assert.Equal("documentNumber", (string?)invalidParam["name"]);
        Assert.Equal("117", (string?)invalidParam["code"]);
        Assert.Equal("Este tipo de documento se escribe con guion y dígito de verificación. Si 900765432 es el número sin el dígito, escríbelo así: 900765432-6.", (string?)invalidParam["reason"]);
    }

    [Fact]
    public async Task DocumentTypes_ReturnsWhatTheCatalogHas()
    {
        // Arrange
        List<TypeDocumentDto> types = [new(Guid.Parse("c0d0c000-0000-0000-0000-000000000013"), "13", "Cédula de Ciudadanía", "CC")];
        mediator.Setup(x => x.Send(It.IsAny<GetAllTypeDocumentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(types);

        // Act
        var result = await controller.DocumentTypes(CancellationToken.None);

        // Assert
        Assert.Same(types, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Theory]
    [InlineData(nameof(IdentityProviderController.ValidateSignUp))]
    [InlineData(nameof(IdentityProviderController.DocumentTypes))]
    public void SignUpEndpoint_IsAnonymousAndRateLimited(string action)
    {
        // Arrange
        var method = typeof(IdentityProviderController).GetMethod(action)!;

        // Act
        var rateLimit = method.GetCustomAttribute<EnableRateLimitingAttribute>();

        // Assert
        Assert.NotNull(method.GetCustomAttribute<AllowAnonymousAttribute>());
        Assert.Equal(SignUpRateLimitOptions.Policy, rateLimit?.PolicyName);
    }

    [Theory]
    [InlineData(nameof(IdentityProviderController.CreateUser))]
    [InlineData(nameof(IdentityProviderController.TokenIssuance))]
    public void EntraCallback_StillRequiresAuthentication(string action)
    {
        // Act
        var anonymous = typeof(IdentityProviderController).GetMethod(action)!.GetCustomAttribute<AllowAnonymousAttribute>();

        // Assert
        Assert.Null(anonymous);
    }

    [Fact]
    public async Task TokenIssuance_EnsuresTheUserInsteadOfOnlyCompletingTheRegistration()
    {
        // Arrange
        var entraUserId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        mediator.Setup(x => x.Send(It.Is<EnsureUserFromIdentityProviderCommand>(c => c.IdentityProviderId == entraUserId && c.Email == "joe@fake.com"), It.IsAny<CancellationToken>())).ReturnsAsync(userId);

        var request = new TokenIssuanceRequest
        {
            Data = new TokenIssuanceData
            {
                AuthenticationContext = new AuthenticationContext { CorrelationId = "c", User = new DataTransferObjects.User { Id = entraUserId, Mail = "joe@fake.com" } }
            }
        };

        // Act
        await controller.TokenIssuance(request, CancellationToken.None);

        // Assert
        mediator.Verify(x => x.Send(It.IsAny<EnsureUserFromIdentityProviderCommand>(), It.IsAny<CancellationToken>()), Times.Once);
        mediator.Verify(x => x.Send(It.IsAny<CompleteProviderRegistrationCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void ResolveClientIp_WithTheConfiguredHeader_UsesItsFirstValue()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers["X-Azure-ClientIP"] = "181.50.10.20, 10.0.0.4";
        context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.4");

        // Act
        var ip = RateLimitingExtensions.ResolveClientIp(context, "X-Azure-ClientIP");

        // Assert
        Assert.Equal("181.50.10.20", ip);
    }

    [Fact]
    public void ResolveClientIp_WithoutTheHeader_UsesTheConnection()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.4");

        // Act
        var ip = RateLimitingExtensions.ResolveClientIp(context, "X-Azure-ClientIP");

        // Assert
        Assert.Equal("10.0.0.4", ip);
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(30, 0)]
    public void SignUpRateLimitOptions_WithoutLimitOrWindow_IsInvalid(int permitLimit, int windowSeconds)
    {
        // Arrange
        var options = new SignUpRateLimitOptions { PermitLimit = permitLimit, Window = TimeSpan.FromSeconds(windowSeconds) };

        // Act
        var errors = options.Validate(new System.ComponentModel.DataAnnotations.ValidationContext(options)).ToList();

        // Assert
        Assert.Single(errors);
    }

    private static ValidateSignUpRequest BuildRequest(string email = "joe@fake.com", string documentType = "13", string documentNumber = "1023456781")
    {
        return new ValidateSignUpRequest
        {
            Email = email,
            GivenName = "Joe",
            Surname = "Doe",
            DocumentType = documentType,
            DocumentNumber = documentNumber,
            Phone = "+573105550131"
        };
    }

    private static ExceptionMiddleware CreateExceptionMiddleware(RequestDelegate next)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.Setup(x => x.EnvironmentName).Returns("Production");

        var core = Microsoft.Extensions.Options.Options.Create(new CoreOptions { AppName = "ms-microsoftgraph", ApiDocumentationBaseUrl = "https://docs/", Business = "b", Description = "d", Version = "v1", Id = Guid.NewGuid(), Contact = new Contact { Name = "n", Email = "e@e.com" } });

        return new ExceptionMiddleware(next, NullLogger<ExceptionMiddleware>.Instance, environment.Object, core);
    }
}
