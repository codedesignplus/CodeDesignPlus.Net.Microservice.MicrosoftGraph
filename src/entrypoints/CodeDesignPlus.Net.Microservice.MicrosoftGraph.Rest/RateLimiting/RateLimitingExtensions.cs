using System.Threading.RateLimiting;
using CodeDesignPlus.Net.Core.Abstractions.Options;
using CodeDesignPlus.Net.Exceptions;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using InfrastructureErrors = CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Errors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.RateLimiting;

/// <summary>
/// Registra el límite de peticiones por IP de los endpoints anónimos del registro (pendings/775).
/// </summary>
public static class RateLimitingExtensions
{
    private static readonly Newtonsoft.Json.JsonSerializerSettings serializerSettings = JsonSerializer.CreateSettings(settings =>
    {
        settings.ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver();
        settings.Formatting = Newtonsoft.Json.Formatting.None;
    });

    /// <summary>
    /// Registra la política <see cref="SignUpRateLimitOptions.Policy"/>, con los valores de <see cref="SignUpRateLimitOptions.Section"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when services or configuration is null.</exception>
    public static IServiceCollection AddSignUpRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetRequiredSection(SignUpRateLimitOptions.Section);

        services.AddOptions<SignUpRateLimitOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = WriteRejectionAsync;

            limiter.AddPolicy(SignUpRateLimitOptions.Policy, context =>
            {
                var options = context.RequestServices.GetRequiredService<IOptions<SignUpRateLimitOptions>>().Value;

                return RateLimitPartition.GetFixedWindowLimiter(ResolveClientIp(context, options.ClientIpHeader), _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = options.PermitLimit,
                    Window = options.Window,
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });
        });

        return services;
    }

    /// <summary>
    /// La IP de quien llama: la de la cabecera configurada (el primer valor si trae varios) o la de la conexión.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <param name="header">The header with the client IP, or empty to use the connection.</param>
    /// <returns>The partition key.</returns>
    internal static string ResolveClientIp(HttpContext context, string? header)
    {
        if (!string.IsNullOrWhiteSpace(header))
        {
            var value = context.Request.Headers[header].ToString();

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Split(',')[0].Trim();
            }
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    /// <summary>
    /// Responde el rechazo como cualquier otro error del micro: ProblemDetails (RFC 9457) con su código del catálogo, en el
    /// idioma de la petición, y <c>Retry-After</c> cuando se sabe cuánto falta.
    /// </summary>
    private static async ValueTask WriteRejectionAsync(OnRejectedContext rejected, CancellationToken cancellationToken)
    {
        var context = rejected.HttpContext;
        var core = context.RequestServices.GetRequiredService<IOptions<CoreOptions>>().Value;
        var error = InfrastructureErrors.TooManyRequests;
        var message = error.GetMessage(ErrorLanguage.Current);

        if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var problemDetails = new ProblemDetails
        {
            Type = $"{core.ApiDocumentationBaseUrl}{core.AppName}/infrastructure-{error.Code}",
            Title = message,
            Status = StatusCodes.Status429TooManyRequests,
            Detail = message,
            Instance = System.Diagnostics.Activity.Current?.Id ?? context.TraceIdentifier
        };

        problemDetails.Extensions["layer"] = Layer.Infrastructure.ToString();
        problemDetails.Extensions["error_code"] = error.Code;

        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problemDetails, serializerSettings), cancellationToken);
    }
}
