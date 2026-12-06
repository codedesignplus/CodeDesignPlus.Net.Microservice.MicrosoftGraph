using System.ComponentModel;
using Microsoft.AspNetCore.Authorization;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Controllers;

/// <summary>
/// Users: the accounts people sign in to the platform with, in the identity directory (Microsoft Entra External ID).
/// </summary>
/// <remarks>
/// A user is identified by its identifier in the platform, not by the one of the directory.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands/queries.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Usuarios del directorio de identidad")]
public class UserController(IMediator mediator, IMapper mapper) : ControllerBase
{
    /// <summary>
    /// Creates a user
    /// </summary>
    /// <remarks>
    /// Creates the account in the directory with a temporary password. The email address must not belong to another
    /// user.
    /// </remarks>
    /// <param name="data">The user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user was created.</returns>
    [HttpPost]
    [Description("Crear un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto data, CancellationToken cancellationToken)
    {
        await mediator.Send(mapper.Map<CreateUserCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates the profile of a user
    /// </summary>
    /// <remarks>
    /// Replaces the identity, the contact information and the job information of the user in the directory.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The new profile.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The profile was updated.</returns>
    [HttpPut("{id}")]
    [Description("Actualizar el perfil de un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateProfile(Guid id, [FromBody] UpdateProfileDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateProfileCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates the identity of a user
    /// </summary>
    /// <remarks>
    /// Changes the names, the email address, the phone and the identity document of the user in the directory.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The new identity.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The identity was updated.</returns>
    [HttpPatch("{id}/identity")]
    [Description("Actualizar la identidad de un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateIdentity(Guid id, [FromBody] UpdateIdentityDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateIdentityCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates the contact information of a user
    /// </summary>
    /// <remarks>
    /// Changes the address, the contact phone and the other email addresses of the user in the directory.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The new contact information.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The contact information was updated.</returns>
    [HttpPatch("{id}/contact")]
    [Description("Actualizar la información de contacto de un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateContact(Guid id, [FromBody] UpdateContactInfoDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateContactInfoCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates the job information of a user
    /// </summary>
    /// <remarks>
    /// Changes the job title, the company, the department and the office of the user in the directory.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The new job information.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The job information was updated.</returns>
    [HttpPatch("{id}/job")]
    [Description("Actualizar la información laboral de un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateJob(Guid id, [FromBody] UpdateJobDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateJobCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Deletes a user
    /// </summary>
    /// <remarks>
    /// Deletes the account from the directory. The user can no longer sign in.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The user to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user was deleted.</returns>
    [HttpDelete("{id}")]
    [Description("Eliminar un usuario")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteUser(Guid id, [FromBody] DeleteUserDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<DeleteUserCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Adds a user to a group
    /// </summary>
    /// <remarks>
    /// Adds the user to the group of a role. If the user already belongs to it, nothing changes.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The role whose group the user joins.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user belongs to the group.</returns>
    [HttpPost("{id}/group")]
    [Description("Agregar un usuario a un grupo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddGroup(Guid id, [FromBody] AddGroupToUserDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<AddGroupToUserCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Removes a user from a group
    /// </summary>
    /// <remarks>
    /// Removes the user from the group of a role. If the user does not belong to it, nothing changes.
    /// </remarks>
    /// <param name="id">The identifier of the user in the platform.</param>
    /// <param name="data">The role whose group the user leaves.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user no longer belongs to the group.</returns>
    [HttpDelete("{id}/group")]
    [Description("Quitar un usuario de un grupo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveGroup(Guid id, [FromBody] RemoveGroupToUserDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<RemoveGroupToUserCommand>(data), cancellationToken);

        return NoContent();
    }
}
