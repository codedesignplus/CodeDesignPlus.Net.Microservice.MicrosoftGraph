using System;
using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;


/// <summary>
/// The event Microsoft Entra External ID sends before it issues a token (<c>OnTokenIssuanceStart</c>).
/// </summary>
public class TokenIssuanceRequest
{
    /// <summary>
    /// The data of the event.
    /// </summary>
    public TokenIssuanceData Data { get; set; } = null!;
}

/// <summary>
/// The data of the token issuance event.
/// </summary>
public class TokenIssuanceData
{
    /// <summary>
    /// The session the token is issued for.
    /// </summary>
    [JsonProperty("authenticationContext")]
    public AuthenticationContext AuthenticationContext { get; set; } = null!;
}

/// <summary>
/// The session the token is issued for.
/// </summary>
public class AuthenticationContext
{
    /// <summary>
    /// The identifier Entra gives the request, to follow it in its logs.
    /// </summary>
    /// <example>a8b2c1d4-7e3f-4a5b-9c6d-1e2f3a4b5c6d</example>
    [JsonProperty("correlationId")]
    public string CorrelationId { get; set; } = string.Empty;

    /// <summary>
    /// The user of the directory the token is for.
    /// </summary>
    [JsonProperty("user")]
    public User User { get; set; } = null!;
}

/// <summary>
/// A user of the directory, as Entra describes it in the token issuance event.
/// </summary>
public class User
{
    /// <summary>
    /// The identifier of the user in the directory.
    /// </summary>
    /// <example>5f1c9a2e-3b4d-4e6f-8a7b-9c0d1e2f3a4b</example>
    [JsonProperty("id")]
    public Guid Id { get; set; }

    /// <summary>
    /// The email address of the user. It may be empty; then the user principal name is used.
    /// </summary>
    /// <example>laura.gomez@gmail.com</example>
    [JsonProperty("mail")]
    public string? Mail { get; set; }

    /// <summary>
    /// The user principal name in the directory.
    /// </summary>
    /// <example>laura.gomez@gmail.com</example>
    [JsonProperty("userPrincipalName")]
    public string? UserPrincipalName { get; set; }

    /// <summary>
    /// The name shown in the directory.
    /// </summary>
    /// <example>Laura Gómez</example>
    [JsonProperty("displayName")]
    public string? DisplayName { get; set; }

    /// <summary>
    /// The given names.
    /// </summary>
    /// <example>Laura Marcela</example>
    [JsonProperty("givenName")]
    public string? GivenName { get; set; }

    /// <summary>
    /// The surnames.
    /// </summary>
    /// <example>Gómez Rincón</example>
    [JsonProperty("surname")]
    public string? Surname { get; set; }
}
