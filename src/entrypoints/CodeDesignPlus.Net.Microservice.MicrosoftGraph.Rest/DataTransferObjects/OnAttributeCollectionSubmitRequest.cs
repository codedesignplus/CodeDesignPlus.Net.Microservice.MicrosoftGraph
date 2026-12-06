using System;
using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.DataTransferObjects;

/// <summary>
/// The event Microsoft Entra External ID sends when a person submits the sign-up form (<c>OnAttributeCollectionSubmit</c>).
/// </summary>
public class OnAttributeCollectionSubmitRequest
{
    /// <summary>
    /// The data of the event.
    /// </summary>
    public OnAttributeCollectionSubmitData Data { get; set; } = null!;
}


/// <summary>
/// The data of the sign-up event: what the person wrote and the session it comes from.
/// </summary>
public class OnAttributeCollectionSubmitData
{
    /// <summary>
    /// The type of the event data, as Microsoft Graph names it.
    /// </summary>
    /// <example>microsoft.graph.onAttributeCollectionSubmitCalloutData</example>
    [JsonProperty("@odata.type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// The attributes and the identities of the person signing up.
    /// </summary>
    [JsonProperty("userSignUpInfo")]
    public UserSignUpInfo? UserSignUpInfo { get; set; }

    /// <summary>
    /// The session of the sign-up. The language of the form comes from here, because Entra does not send
    /// <c>Accept-Language</c>.
    /// </summary>
    [JsonProperty("authenticationContext")]
    public SignUpAuthenticationContext? AuthenticationContext { get; set; }
}

/// <summary>
/// What Entra tells about the session in which a person is signing up.
/// </summary>
public class SignUpAuthenticationContext
{
    /// <summary>
    /// The browser of the person signing up.
    /// </summary>
    [JsonProperty("client")]
    public SignUpClient? Client { get; set; }
}

/// <summary>
/// The browser of the person signing up.
/// </summary>
public class SignUpClient
{
    /// <summary>
    /// The language Entra shows the form in.
    /// </summary>
    /// <example>es-co</example>
    [JsonProperty("locale")]
    public string? Locale { get; set; }
}

/// <summary>
/// The attributes and the identities of the person signing up.
/// </summary>
public class UserSignUpInfo
{
    /// <summary>
    /// The attributes of the form, by their name in the directory: <c>givenName</c>, <c>surname</c>, <c>displayName</c>,
    /// and the extension attributes of the phone, the document type and the document number.
    /// </summary>
    public Dictionary<string, UserSignUpInfoAttribute> Attributes { get; set; } = [];

    /// <summary>
    /// The identities the person signs in with; the email address is the one with <c>signInType</c> <c>emailAddress</c>.
    /// </summary>
    [JsonProperty("identities")]
    public List<Identity> Identities { get; set; } = [];
}

/// <summary>
/// An attribute of the sign-up form.
/// </summary>
public class UserSignUpInfoAttribute
{
    /// <summary>
    /// The value the person wrote or chose.
    /// </summary>
    /// <example>Laura Marcela</example>
    [JsonProperty("value")]
    public string? Value { get; set; }

    /// <summary>
    /// The type of the value, as Microsoft Graph names it.
    /// </summary>
    /// <example>microsoft.graph.stringDirectoryAttributeValue</example>
    [JsonProperty("@odata.type")]
    public string? Type { get; set; }

    /// <summary>
    /// Whether the attribute is built into the directory or an extension.
    /// </summary>
    /// <example>builtIn</example>
    [JsonProperty("attributeType")]
    public string? AttributeType { get; set; }
}

/// <summary>
/// An identity a person signs in with.
/// </summary>
public class Identity
{
    /// <summary>
    /// How the person signs in with this identity.
    /// </summary>
    /// <example>emailAddress</example>
    [JsonProperty("signInType")]
    public string? SignInType { get; set; }

    /// <summary>
    /// The directory that issued the identity.
    /// </summary>
    /// <example>contoso.onmicrosoft.com</example>
    [JsonProperty("issuer")]
    public string? Issuer { get; set; }

    /// <summary>
    /// The value of the identity; for an email identity, the email address.
    /// </summary>
    /// <example>laura.gomez@gmail.com</example>
    [JsonProperty("issuerAssignedId")]
    public string? IssuerAssignedId { get; set; }
}
