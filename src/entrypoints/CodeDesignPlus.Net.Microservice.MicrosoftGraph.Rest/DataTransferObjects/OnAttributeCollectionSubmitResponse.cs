using System;
using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;

/// <summary>
/// The answer to the sign-up event of Microsoft Entra External ID: what Entra must do with the form.
/// </summary>
public class OnAttributeCollectionSubmitResponse
{
    /// <summary>
    /// The type of the answer and its actions.
    /// </summary>
    [JsonProperty("data")]
    public Data<AttributeCollectionSubmitAction> Data { get; private set; } = new Data<AttributeCollectionSubmitAction>
    {
        Type = "microsoft.graph.onAttributeCollectionSubmitResponseData",
        Actions = []
    };

    /// <summary>
    /// Creates an answer without actions.
    /// </summary>
    /// <returns>The answer.</returns>
    public static OnAttributeCollectionSubmitResponse Create() => new OnAttributeCollectionSubmitResponse();
}

/// <summary>
/// An action Entra must take after the sign-up form is submitted.
/// </summary>
/// <remarks>
/// The contract is the one of Microsoft (the <c>OnAttributeCollectionSubmit</c> event of the custom authentication
/// extensions): each action is told apart by its <c>@odata.type</c>.
/// </remarks>
[JsonObject]
public abstract class AttributeCollectionSubmitAction
{
    /// <summary>
    /// The type of the action, as Microsoft Graph names it.
    /// </summary>
    /// <example>microsoft.graph.attributeCollectionSubmit.continueWithDefaultBehavior</example>
    [JsonProperty("@odata.type", Order = -2)]
    public string Type { get; set; } = string.Empty;
}

/// <summary>
/// The action with which the sign-up goes on: Entra creates the account.
/// </summary>
[JsonObject]
public class ContinueWithDefaultBehavior : AttributeCollectionSubmitAction
{
    /// <summary>
    /// Creates the action with its Microsoft Graph type.
    /// </summary>
    public ContinueWithDefaultBehavior()
    {
        Type = "microsoft.graph.attributeCollectionSubmit.continueWithDefaultBehavior";
    }

    /// <summary>
    /// Creates the action with its Microsoft Graph type.
    /// </summary>
    /// <returns>The action.</returns>
    public static ContinueWithDefaultBehavior Create() => new();

    /// <summary>
    /// Creates the action with another type.
    /// </summary>
    /// <param name="type">The type of the action.</param>
    /// <returns>The action.</returns>
    public static ContinueWithDefaultBehavior Create(string type) => new() { Type = type };
}

/// <summary>
/// The action with which the sign-up goes back to the form and shows a reason next to each rejected attribute.
/// </summary>
[JsonObject]
public class ShowValidationError : AttributeCollectionSubmitAction
{
    /// <summary>
    /// Creates the action with its Microsoft Graph type.
    /// </summary>
    public ShowValidationError()
    {
        Type = "microsoft.graph.attributeCollectionSubmit.showValidationError";
    }

    /// <summary>
    /// The general message of the form.
    /// </summary>
    /// <example>Corrige el dato señalado para continuar.</example>
    [JsonProperty("message")]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// The reason of each rejected attribute, by the name of the attribute as Entra sent it.
    /// </summary>
    [JsonProperty("attributeErrors")]
    public Dictionary<string, string> AttributeErrors { get; set; } = [];

    /// <summary>
    /// Creates the action for a single rejected attribute.
    /// </summary>
    /// <param name="message">The general message of the form.</param>
    /// <param name="attribute">The name of the attribute as Entra sent it.</param>
    /// <param name="reason">The reason of the rejection.</param>
    /// <returns>The action.</returns>
    public static ShowValidationError Create(string message, string attribute, string reason)
    {
        return new ShowValidationError { Message = message, AttributeErrors = { [attribute] = reason } };
    }
}
