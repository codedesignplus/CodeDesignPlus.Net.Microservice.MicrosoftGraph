using System;
using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;


/// <summary>
/// The data of an answer to a custom authentication extension of Microsoft Entra: its type and the actions Entra must take.
/// </summary>
/// <typeparam name="TActions">The kind of action of the event.</typeparam>
[JsonObject]
public class Data<TActions> where TActions : class
{
    /// <summary>
    /// The type of the answer, as Microsoft Graph names it.
    /// </summary>
    /// <example>microsoft.graph.onTokenIssuanceStartResponseData</example>
    [JsonProperty("@odata.type")]
    public required string Type { get; set; }

    /// <summary>
    /// The actions Entra must take.
    /// </summary>
    [JsonProperty("actions")]
    public List<TActions> Actions { get; set; } = [];
}
