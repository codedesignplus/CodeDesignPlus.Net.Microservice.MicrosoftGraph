using System;
using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;


/// <summary>
/// How to reach a user: address, phone and email addresses.
/// </summary>
public sealed partial class ContactInfo
{
    /// <summary>
    /// The street address.
    /// </summary>
    /// <example>Calle 93 # 11-26, Apto 502</example>
    public string? Address { get; private set; }
    /// <summary>
    /// The city.
    /// </summary>
    /// <example>Bogotá</example>
    public string? City { get; private set; }
    /// <summary>
    /// The state or department.
    /// </summary>
    /// <example>Cundinamarca</example>
    public string? State { get; private set; }
    /// <summary>
    /// The country.
    /// </summary>
    /// <example>Colombia</example>
    public string? Country { get; private set; }
    /// <summary>
    /// The postal code.
    /// </summary>
    /// <example>110221</example>
    public string? ZipCode { get; private set; }
    /// <summary>
    /// A contact phone, in international format.
    /// </summary>
    /// <example>+576017654321</example>
    public string? Phone { get; private set; }
    /// <summary>
    /// Other email addresses of the user.
    /// </summary>
    /// <example>["laura.gomez@outlook.com"]</example>
    public string[] Email { get; private set; } = [];

    public ContactInfo()
    {
    }

    [JsonConstructor]
    public ContactInfo(string address, string city, string state, string country, string zipCode, string phone, string[] email)
    {
        Address = address;
        City = city;
        State = state;
        Country = country;
        ZipCode = zipCode;
        Phone = phone;
        Email = email;
    }

    public static ContactInfo Create(string address, string city, string state, string country, string zipCode, string phone, string[] email)
    {
        return new ContactInfo(address, city, state, country, zipCode, phone, email);
    }
}
