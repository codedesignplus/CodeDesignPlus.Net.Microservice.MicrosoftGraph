using System;
using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;

/// <summary>
/// The answer to the token issuance event of Microsoft Entra External ID: the claims to add to the token.
/// </summary>
public class TokenIssuanceResponse
{
    /// <summary>
    /// The type of the answer and its actions.
    /// </summary>
    [JsonProperty("data")]
    public Data<ActionProviderClaim> Data { get; private set; } = new Data<ActionProviderClaim>
    {
        Type = "microsoft.graph.onTokenIssuanceStartResponseData",
        Actions = []
    };

    /// <summary>
    /// Creates an answer without actions.
    /// </summary>
    /// <returns>The answer.</returns>
    public static TokenIssuanceResponse Create() => new();
}

/// <summary>
/// The action that gives Entra the claims to add to the token.
/// </summary>
/// <param name="correlationId">The value of the <c>correlationId</c> claim.</param>
/// <param name="userId">The value of the <c>userId</c> claim.</param>
public class ActionProviderClaim(string correlationId, string userId)
{
    /// <summary>
    /// The type of the action, as Microsoft Graph names it.
    /// </summary>
    /// <example>microsoft.graph.tokenIssuanceStart.provideClaimsForToken</example>
    [JsonProperty("@odata.type")]
    public string Odatatype { get; set; } = "microsoft.graph.tokenIssuanceStart.provideClaimsForToken";

    /// <summary>
    /// The claims to add to the token.
    /// </summary>
    [JsonProperty("claims")]
    public Claims Claims { get; set; } = new Claims(correlationId, userId);

    /// <summary>
    /// Creates the action.
    /// </summary>
    /// <param name="correlationId">The value of the <c>correlationId</c> claim.</param>
    /// <param name="userId">The value of the <c>userId</c> claim.</param>
    /// <returns>The action.</returns>
    public static ActionProviderClaim Create(string correlationId, string userId)
    {
        return new ActionProviderClaim(correlationId, userId);
    }
}

/// <summary>
/// The claims Entra adds to the token.
/// </summary>
/// <param name="correlationId">The value of the <c>correlationId</c> claim.</param>
/// <param name="userId">The value of the <c>userId</c> claim.</param>
public class Claims(string correlationId, string userId)
{
    /// <summary>
    /// The <c>correlationId</c> claim.
    /// </summary>
    /// <example>userId</example>
    [JsonProperty("correlationId")]
    public string CorrelationId { get; set; } = correlationId;

    /// <summary>
    /// The <c>userId</c> claim: the identifier of the user in the platform.
    /// </summary>
    /// <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example>
    [JsonProperty("userId")]
    public string UserId { get; set; } = userId;
}
