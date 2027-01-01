using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.Queries.ValidateSignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Repositories;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.TypeDocumentCatalog;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Test.Helpers;

/// <summary>
/// Responde <see cref="ValidateSignUpQuery"/> con las reglas de verdad: los tipos sembrados de Colombia, el dígito de
/// verificación de la DIAN para el NIT y un repositorio en el que solo existe el correo que se indique.
/// </summary>
public sealed class RealSignUpValidation
{
    /// <summary>
    /// El correo que ya es de un usuario.
    /// </summary>
    public const string ExistingEmail = "existing@fake.com";

    private readonly Mock<IUserRepository> repository = new();

    /// <summary>
    /// Arma las reglas.
    /// </summary>
    public RealSignUpValidation()
    {
        repository.Setup(x => x.HasAccountAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((string email, CancellationToken _) => email == ExistingEmail);

        var options = Microsoft.Extensions.Options.Options.Create(new UserDocumentOptions
        {
            CheckDigitDocumentTypes = ["31"],
            CheckDigitWeights = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71]
        });

        this.Validation = new SignUpValidation(repository.Object, new TypeDocumentCatalog(TypeDocumentCatalog.Load("co")), options);
    }

    /// <summary>
    /// Las reglas.
    /// </summary>
    public ISignUpValidation Validation { get; }

    /// <summary>
    /// Hace que el mediador responda la validación con estas reglas.
    /// </summary>
    /// <param name="mediator">The mediator mock.</param>
    public void Wire(Mock<IMediator> mediator)
    {
        mediator.Setup(x => x.Send(It.IsAny<ValidateSignUpQuery>(), It.IsAny<CancellationToken>())).Returns((ValidateSignUpQuery query, CancellationToken token) => new ValueTask<SignUpValidationResult>(this.Validation.ValidateAsync(query.Data, query.CheckEmailIsTaken, token)));
    }
}
