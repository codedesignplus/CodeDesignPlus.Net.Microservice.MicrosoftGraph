using CodeDesignPlus.Net.Exceptions.Guards;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Models;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Options;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Services;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.GraphClient;
using MapsterMapper;
using Microsoft.Graph.Models;
using Microsoft.Graph.Models.ODataErrors;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Infrastructure.Services.IdentityServer;

/// <summary>
/// Implementation of the IIdentityServer interface for managing identity server operations, including groups, users, and their relationships. 
/// </summary>
/// <param name="graph">The Graph client for interacting with Microsoft Graph API.</param>
/// <param name="mapper">The mapper for mapping between domain models and Graph models.</param>
/// <param name="logger">The logger for logging errors and information.</param>
/// <param name="graphOptions">The options for configuring the Graph client.</param>
public class IdentityServer(IGraphClient graph, IMapper mapper, ILogger<IdentityServer> logger, IOptions<GraphOptions> graphOptions) : IIdentityServer
{
    /// <summary>
    /// Retrieves a list of all groups.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of roles.</returns>
    public async Task<List<Role>> GetGroupsAsync(CancellationToken cancellationToken)
    {
        var response = await graph.Client.Groups.GetAsync(cancellationToken: cancellationToken);

        var groups = mapper.Map<List<Role>>(response?.Value ?? []);

        return groups;
    }

    /// <summary>
    /// Retrieves a group by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the group.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the role.</returns>
    public async Task<Role> GetGroupByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var response = await graph.Client.Groups[id.ToString()].GetAsync(cancellationToken: cancellationToken);

            if (response == null)
                return null!;

            var group = mapper.Map<Role>(response);

            return group;

        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting groups");
        }

        return null!;
    }

    /// <summary>
    /// Retrieves a group by its name.
    /// </summary>
    /// <param name="name">The name of the group.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the role.</returns>
    public async Task<Role> GetGroupByNameAsync(string name, CancellationToken cancellationToken)
    {
        var response = await graph.Client.Groups.GetAsync(cancellationToken: cancellationToken);

        var group = response?.Value?.FirstOrDefault(x => x.DisplayName == name);

        if (group == null)
            return null!;

        var role = mapper.Map<Role>(group);

        return role;
    }

    /// <summary>
    /// Creates a new group.
    /// </summary>
    /// <param name="role">The role object representing the group to create.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the created role.</returns>
    public async Task<Role> CreateGroupAsync(Role role, CancellationToken cancellationToken)
    {
        var group = new Group
        {
            Id = role.Id.ToString(),
            DisplayName = role.Name,
            Description = role.Description,
            MailEnabled = false,
            MailNickname = role.Name.Replace(" ", "").ToLower(),
            SecurityEnabled = true
        };

        var response = await graph.Client.Groups.PostAsync(group, cancellationToken: cancellationToken);

        if (response == null)
            return null!;

        return mapper.Map<Role>(response);
    }

    /// <summary>
    /// Updates an existing group.
    /// </summary>
    /// <param name="id">The unique identifier of the group to update.</param>
    /// <param name="role">The updated role object.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the updated role.</returns>
    public async Task<Role> UpdateGroupAsync(Guid id, Role role, CancellationToken cancellationToken)
    {
        var group = new Group
        {
            DisplayName = role.Name,
            Description = role.Description,
            MailEnabled = false,
            MailNickname = role.Name.Replace(" ", "").ToLower(),
            SecurityEnabled = true
        };

        var response = await graph.Client.Groups[id.ToString()].PatchAsync(group, cancellationToken: cancellationToken);

        if (response == null)
            return null!;

        return mapper.Map<Role>(response);
    }

    /// <summary>
    /// Deletes a group by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the group to delete.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task DeleteGroupAsync(Guid id, CancellationToken cancellationToken)
    {
        await graph.Client.Groups[id.ToString()].DeleteAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Retrieves a list of all users.
    /// </summary>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of users.</returns>
    public async Task<List<Domain.Models.User>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var users = await graph.Client.Users.GetAsync(cancellationToken: cancellationToken);

        return mapper.Map<List<Domain.Models.User>>(users?.Value ?? []);
    }

    /// <summary>
    /// Retrieves a user by their unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the user.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the user.</returns>
    public async Task<Domain.Models.User> GetUserByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var response = await graph.Client.Users[id.ToString()].GetAsync((requestConfiguration) =>
            {
                requestConfiguration.QueryParameters.Select = ["id", "displayName", "givenName", "surname", "postalCode", "identities", "accountEnabled", graphOptions.Value.PhoneClaim];

            }, cancellationToken: cancellationToken);

            if (response == null)
                return null!;

            return new Domain.Models.User
            {
                Id = Guid.Parse(response.Id!),
                DisplayName = response.DisplayName!,
                FirstName = response.GivenName!,
                LastName = response.Surname!,
                Phone = LeerExtension(response, graphOptions.Value.PhoneClaim),
                Email = response.Identities?.FirstOrDefault()?.IssuerAssignedId ?? string.Empty,
                IsActive = response.AccountEnabled ?? false
            };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting user by id: {Id}", id);
        }

        return null!;
    }

    /// <summary>
    /// Retrieves a user by their email address.
    /// </summary>
    /// <param name="email">The email address of the user.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the user.</returns>
    public async Task<Domain.Models.User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var response = await graph.Client.Users.GetAsync((requestConfiguration) =>
        {
            requestConfiguration.QueryParameters.Filter = $"mail eq '{email}'";
            requestConfiguration.QueryParameters.Select = ["id", "displayName", "givenName", "surname", "postalCode", "identities", "accountEnabled", graphOptions.Value.PhoneClaim];
        }, cancellationToken: cancellationToken);

        var user = response?.Value?.FirstOrDefault();

        if (user == null)
            return null!;

        return new Domain.Models.User
        {
            Id = Guid.Parse(user.Id!),
            DisplayName = user.DisplayName!,
            FirstName = user.GivenName!,
            LastName = user.Surname!,
            Phone = LeerExtension(user, graphOptions.Value.PhoneClaim),
            Email = user.Identities?.FirstOrDefault()?.IssuerAssignedId ?? string.Empty,
            IsActive = user.AccountEnabled ?? false
        };
    }

    /// <summary>
    /// Lee del directorio los datos con los que la persona se registró: nombres, correo, teléfono y documento.
    /// </summary>
    /// <remarks>
    /// Se piden solo las propiedades que hacen falta, para que la lectura quepa en el plazo del proveedor de claims de Entra
    /// (unos dos segundos para toda la emisión del token). Un usuario que no existe es <c>null</c>; cualquier otro fallo
    /// sube, porque quien llama está creando al usuario.
    /// </remarks>
    /// <param name="id">The object id of the user in the directory.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>The sign-up data, or <c>null</c> when the directory has no user with that id.</returns>
    public async Task<SignUpProfile?> GetSignUpProfileAsync(Guid id, CancellationToken cancellationToken)
    {
        var options = graphOptions.Value;

        try
        {
            var response = await graph.Client.Users[id.ToString()].GetAsync((requestConfiguration) =>
            {
                requestConfiguration.QueryParameters.Select = ["id", "displayName", "givenName", "surname", "mail", "identities", options.PhoneClaim, options.DocumentTypeClaim, options.DocumentNumberClaim];
            }, cancellationToken: cancellationToken);

            if (response is null)
            {
                return null;
            }

            return ToSignUpProfile(response, options);
        }
        catch (ODataError error) when (error.ResponseStatusCode == 404)
        {
            logger.LogWarning("The user {Id} does not exist in the directory.", id);

            return null;
        }
    }

    /// <summary>
    /// Arma los datos del registro con lo que devolvió el directorio.
    /// </summary>
    /// <remarks>
    /// El correo es <c>mail</c> y, si viene vacío —lo normal en una cuenta local de Entra External ID—, la identidad
    /// <c>emailAddress</c>, que es con la que la persona inicia sesión. Las tres extensiones (teléfono, tipo y número de
    /// documento) llegan en <c>AdditionalData</c> con los nombres configurados en <see cref="GraphOptions"/>.
    /// </remarks>
    /// <param name="user">The user returned by Microsoft Graph.</param>
    /// <param name="options">The Graph options with the names of the extension attributes.</param>
    /// <returns>The sign-up data.</returns>
    public static SignUpProfile ToSignUpProfile(Microsoft.Graph.Models.User user, GraphOptions options)
    {
        var email = user.Mail;

        if (string.IsNullOrWhiteSpace(email))
        {
            email = user.Identities?.FirstOrDefault(x => string.Equals(x.SignInType, "emailAddress", StringComparison.OrdinalIgnoreCase))?.IssuerAssignedId;
        }

        return new SignUpProfile(Guid.Parse(user.Id!), email, user.GivenName, user.Surname, user.DisplayName, NullIfEmpty(LeerExtension(user, options.PhoneClaim)), NullIfEmpty(LeerExtension(user, options.DocumentTypeClaim)), NullIfEmpty(LeerExtension(user, options.DocumentNumberClaim)));
    }

    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>
    /// Creates a new user.
    /// </summary>
    /// <remarks>
    /// El correo va en la identidad, que es con lo que la persona inicia sesión, y también en <c>mail</c>: el claim
    /// <c>email</c> del token sale de ahí, y sin él la cuenta entra con el correo vacío.
    /// </remarks>
    /// <param name="user">The user object representing the user to create.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<Guid> CreateUserAsync(Domain.Models.User user, CancellationToken cancellationToken)
    {
        var mailNickname = user.Email.Split('@')[0];

        var newUser = new Microsoft.Graph.Models.User
        {
            Id = user.Id.ToString(),
            DisplayName = user.DisplayName,
            GivenName = user.FirstName,
            Surname = user.LastName,
            AccountEnabled = user.IsActive,
            Mail = user.Email,
            MailNickname = mailNickname,
            PasswordProfile = new PasswordProfile
            {
                ForceChangePasswordNextSignIn = true,
                Password = user.Password
            },
            PasswordPolicies = "DisablePasswordExpiration",
            CreationType = "LocalAccount",
            Identities =
            [
                new() {
                    SignInType = "emailAddress",
                    Issuer = graphOptions.Value.IssuerIdentity,
                    IssuerAssignedId = user.Email,
                },
            ],
            AdditionalData = AtributosDeExtension(graphOptions.Value, user),
        };

        var response = await graph.Client.Users.PostAsync(newUser, cancellationToken: cancellationToken);

        InfrastructureGuard.IsNull(response!, Errors.UserCreationFailed);

        return Guid.Parse(response!.Id!);
    }

    /// <summary>
    /// Updates an existing user.
    /// </summary>
    /// <param name="id">The unique identifier of the user to update.</param>
    /// <param name="user">The updated user object.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task UpdateUserAsync(Guid id, Domain.Models.User user, CancellationToken cancellationToken)
    {
        return graph.Client.Users[id.ToString()].PatchAsync(UpdateBody(graphOptions.Value, user), cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Lo que se envía a Graph al actualizar un usuario.
    /// </summary>
    /// <remarks>
    /// La cuenta queda habilitada o no según <c>IsActive</c> de ms-users. Antes se forzaba a habilitada en cada
    /// actualización: editar el perfil de una cuenta que ms-users había desactivado la volvía a dejar entrar.
    /// <para>
    /// No lleva <c>mail</c>: aquí no cambia el correo de ingreso (la identidad), y <c>mail</c> no puede quedar distinto de él.
    /// </para>
    /// </remarks>
    /// <param name="options">Las opciones de Graph, con los nombres de los atributos de extensión.</param>
    /// <param name="user">El usuario.</param>
    /// <returns>El cuerpo del PATCH.</returns>
    public static Microsoft.Graph.Models.User UpdateBody(GraphOptions options, Domain.Models.User user)
    {
        return new Microsoft.Graph.Models.User
        {
            DisplayName = user.DisplayName,
            GivenName = user.FirstName,
            Surname = user.LastName,
            AccountEnabled = user.IsActive,
            AdditionalData = AtributosDeExtension(options, user),
        };
    }

    /// <summary>
    /// Habilita o deshabilita la cuenta: una deshabilitada no puede iniciar sesión.
    /// </summary>
    /// <param name="id">El identificador del usuario en el proveedor de identidad.</param>
    /// <param name="enabled">Si puede iniciar sesión.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task SetAccountEnabledAsync(Guid id, bool enabled, CancellationToken cancellationToken)
    {
        return graph.Client.Users[id.ToString()].PatchAsync(new Microsoft.Graph.Models.User { AccountEnabled = enabled }, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Updates the phone number of a user by their unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the user.</param>
    /// <param name="phone">The new phone number to set.</param>
    /// <param name="cancellationToken"> A token to monitor for cancellation requests.</param>
    /// <returns> A task that represents the asynchronous operation.</returns>
    public async Task UpdateUserPhoneAsync(Guid id, string phone, CancellationToken cancellationToken)
    {
        var updateUser = new Microsoft.Graph.Models.User
        {
            AdditionalData = new Dictionary<string, object?> { { graphOptions.Value.PhoneClaim, phone } }
        };

        await graph.Client.Users[id.ToString()].PatchAsync(updateUser, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Deletes a user by their unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the user to delete.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task DeleteUserAsync(Guid id, CancellationToken cancellationToken)
    {
        return graph.Client.Users[id.ToString()].DeleteAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Adds a user to a group.
    /// </summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <param name="groupId">The unique identifier of the group.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task AddUserToGroupAsync(Guid userId, Guid groupId, CancellationToken cancellationToken)
    {
        var requestBody = new ReferenceCreate
        {
            OdataId = $"https://graph.microsoft.com/v1.0/directoryObjects/{userId}",
        };

        try
        {
            await graph.Client.Groups[groupId.ToString()].Members.Ref.PostAsync(requestBody, cancellationToken: cancellationToken);
        }
        catch (ODataError error) when (YaEsMiembro(error))
        {
            // Que ya pertenezca al grupo es el resultado que buscabamos, no un fallo. Graph responde 400 y
            // eso viajaba como error de infraestructura: cuatro reintentos y a la cola de descarte. Le pasa a
            // cualquier administrador que compre una segunda licencia, porque el rol ya se lo dio la primera.
            logger.LogInformation(
                "El usuario {UserId} ya pertenece al grupo {GroupId}. No hay nada que anadir.", userId, groupId);
        }
    }

    /// <summary>
    /// Distingue el "ya estaba" de un 400 de verdad.
    /// </summary>
    /// <remarks>
    /// Graph no da un codigo propio para esto: llega como <c>Request_BadRequest</c> con el detalle en el
    /// mensaje. Por eso se mira el texto, y solo el de duplicado — un 400 por otra causa tiene que seguir
    /// fallando.
    /// </remarks>
    /// <summary>
    /// Arma los atributos de extension del documento que se mandan a Graph.
    /// </summary>
    /// <remarks>
    /// Es lo unico que se puede comprobar sin un directorio delante: el resto de CreateUserAsync y
    /// UpdateUserAsync es el request builder de Kiota. Los nombres de las claves son configuracion —
    /// cambian con el tenant— y el tipo de documento viaja como codigo (CC, NIT), que es la mitad
    /// estable del catalogo. Un valor nulo se manda tal cual: en Graph significa "borra el atributo".
    /// </remarks>
    /// <summary>
    /// Atributos de extension del directorio: documento y telefono.
    /// </summary>
    /// <remarks>
    /// El telefono va aqui y no en <c>mobilePhone</c> porque es donde lo escribe el propio formulario de
    /// registro de Entra External ID. Escribirlo en <c>mobilePhone</c> dejaba dos telefonos que no coinciden
    /// —el que tecleo el usuario al registrarse y el que guarda la plataforma— y leerlo de ahi devolvia nulo
    /// para todo el que entro por el portal.
    /// </remarks>
    public static Dictionary<string, object?> AtributosDeExtension(GraphOptions options, Domain.Models.User user)
    {
        return new Dictionary<string, object?>
        {
            { options.DocumentNumberClaim, user.DocumentNumber },
            { options.DocumentTypeClaim, user.DocumentType?.Code },
            { options.PhoneClaim, user.Phone },
        };
    }

    /// <summary>Lee un atributo de extension de la respuesta de Graph, que llega en AdditionalData.</summary>
    private static string LeerExtension(Microsoft.Graph.Models.User usuario, string claim)
    {
        if (usuario.AdditionalData is null || !usuario.AdditionalData.TryGetValue(claim, out var valor))
            return string.Empty;

        // Graph devuelve los valores como JsonElement cuando el SDK no conoce la propiedad.
        return valor?.ToString() ?? string.Empty;
    }

    public static bool YaEsMiembro(ODataError error)
    {
        var mensaje = error.Error?.Message;

        return error.ResponseStatusCode == 400
            && mensaje is not null
            && mensaje.Contains("already exist", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Removes a user from a group.
    /// </summary>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <param name="groupId">The unique identifier of the group.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task RemoveUserFromGroupAsync(Guid userId, Guid groupId, CancellationToken cancellationToken)
    {
        return graph.Client.Groups[groupId.ToString()].Members[userId.ToString()].Ref.DeleteAsync(cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Updates the contact information of a user.
    /// </summary>
    /// <remarks>
    /// Los correos de contacto van todos a <c>otherMails</c> y nunca a <c>mail</c>, que es siempre el correo de ingreso.
    /// </remarks>
    /// <param name="id">The unique identifier of the user.</param>
    /// <param name="contact">The updated contact information.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task UpdateContactInfoAsync(Guid id, ContactInfo contact, CancellationToken cancellationToken)
    {
        var updateUser = new Microsoft.Graph.Models.User
        {
            StreetAddress = contact.Address,
            City = contact.City,
            State = contact.State,
            Country = contact.Country,
            PostalCode = contact.ZipCode,
        };

        if (!string.IsNullOrEmpty(contact.Phone))
            updateUser.BusinessPhones = [contact.Phone];

        if (contact.Email is { Length: > 0 })
            updateUser.OtherMails = [.. contact.Email];

        return graph.Client.Users[id.ToString()].PatchAsync(updateUser, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Updates the job information of a user.
    /// </summary>
    /// <param name="id">The unique identifier of the user.</param>
    /// <param name="job">The updated job information.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task UpdateJobInfoAsync(Guid id, JobInfo job, CancellationToken cancellationToken)
    {
        var updateUser = new Microsoft.Graph.Models.User
        {
            JobTitle = job.JobTitle,
            CompanyName = job.CompanyName,
            Department = job.Department,
            EmployeeId = job.EmployeeId,
            EmployeeType = job.EmployeeType,
            OfficeLocation = job.OfficeLocation
        };

        return graph.Client.Users[id.ToString()].PatchAsync(updateUser, cancellationToken: cancellationToken);
    }
}
