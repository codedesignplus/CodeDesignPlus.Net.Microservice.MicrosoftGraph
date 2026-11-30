using CodeDesignPlus.Net.Exceptions;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Application.User.SignUp;

/// <summary>
/// Un dato del registro que no pasa la validación y por qué.
/// </summary>
/// <param name="Field">The name of the <see cref="SignUpData"/> property, e.g. "DocumentNumber".</param>
/// <param name="Error">The reason, with its arguments, so it can be read in any language.</param>
public sealed record SignUpViolation(string Field, Error Error);
