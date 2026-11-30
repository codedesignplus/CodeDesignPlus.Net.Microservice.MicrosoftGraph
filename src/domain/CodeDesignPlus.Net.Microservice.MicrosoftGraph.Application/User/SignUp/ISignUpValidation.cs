namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

/// <summary>
/// Las reglas que tiene que cumplir quien se registra, sea cual sea la entrada (pendings/775).
/// </summary>
/// <remarks>
/// Las usan el formulario alojado de Entra (<c>OnAttributeCollectionSubmit</c>), la validación previa de la app móvil
/// (<c>ValidateSignUp</c>) y el alta justo a tiempo al emitir el token: una sola lista de reglas para las tres.
/// </remarks>
public interface ISignUpValidation
{
    /// <summary>
    /// Valida un registro: datos obligatorios, tipo de documento del catálogo del país, formato del número según su tipo y
    /// que el correo no sea ya de un usuario.
    /// </summary>
    /// <param name="data">The sign-up data.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The resolved document type and the data that did not pass.</returns>
    Task<SignUpValidationResult> ValidateAsync(SignUpData data, CancellationToken cancellationToken);
}
