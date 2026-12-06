using Newtonsoft.Json;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;

/// <summary>
/// The job of a user: title, company and office.
/// </summary>
public sealed partial class JobInfo
{
    /// <summary>
    /// The job title.
    /// </summary>
    /// <example>Administradora</example>
    public string? JobTitle { get; private set; }
    /// <summary>
    /// The company the user works for.
    /// </summary>
    /// <example>Conjunto Residencial Los Almendros</example>
    public string? CompanyName { get; private set; }
    /// <summary>
    /// The department.
    /// </summary>
    /// <example>Administración</example>
    public string? Department { get; private set; }
    /// <summary>
    /// The employee number in the company.
    /// </summary>
    /// <example>ADM-0042</example>
    public string? EmployeeId { get; private set; }
    /// <summary>
    /// The kind of contract.
    /// </summary>
    /// <example>Contratista</example>
    public string? EmployeeType { get; private set; }
    /// <summary>
    /// The date the user was hired, in UTC.
    /// </summary>
    /// <example>2024-02-01T13:00:00Z</example>
    public Instant? EmployHireDate { get; private set; }
    /// <summary>
    /// Where the office of the user is.
    /// </summary>
    /// <example>Torre 1, oficina 101</example>
    public string? OfficeLocation { get; private set; }

    public JobInfo()
    {

    }

    [JsonConstructor]
    public JobInfo(string jobTitle, string companyName, string department, string employeeId, string employeeType, Instant employHireDate, string officeLocation)
    {
        JobTitle = jobTitle;
        CompanyName = companyName;
        Department = department;
        EmployeeId = employeeId;
        EmployeeType = employeeType;
        EmployHireDate = employHireDate;
        OfficeLocation = officeLocation;
    }
    
    public static JobInfo Create(string jobTitle, string companyName, string department, string employeeId, string employeeType, Instant employHireDate, string officeLocation)
    {
        return new JobInfo(jobTitle, companyName, department, employeeId, employeeType, employHireDate, officeLocation);
    }
}
