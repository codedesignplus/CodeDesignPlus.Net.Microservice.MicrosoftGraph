using System.ComponentModel;
using CodeDesignPlus.Net.Security.Abstractions;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Controllers;


/// <summary>
/// Groups: each role of the platform has a group in the identity directory (Microsoft Entra External ID), and the users
/// with that role belong to it.
/// </summary>
/// <remarks>
/// A group is identified by the identifier of its role in the roles catalog, which is the same in every environment.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands/queries.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Grupos del directorio de identidad")]
public class GroupController(IMediator mediator, IMapper mapper) : ControllerBase
{
    /// <summary>
    /// Creates a group
    /// </summary>
    /// <remarks>
    /// Creates the group of a role in the directory, with the identifier of the role as its key.
    /// </remarks>
    /// <param name="data">The group.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group was created.</returns>
    [HttpPost]
    [Description("Crear un grupo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreateGroup([FromBody] CreateGroupDto data, CancellationToken cancellationToken)
    {
        await mediator.Send(mapper.Map<CreateGroupCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates a group
    /// </summary>
    /// <remarks>
    /// Changes the data of the group of a role in the directory.
    /// </remarks>
    /// <param name="id">The identifier of the role in the roles catalog.</param>
    /// <param name="data">The new data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group was updated.</returns>
    [HttpPut("{id}")]
    [Description("Actualizar un grupo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateGroup(Guid id, [FromBody] UpdateProfileDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateProfileCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Deletes a group
    /// </summary>
    /// <remarks>
    /// Deletes the group of a role from the directory. Its users keep their accounts.
    /// </remarks>
    /// <param name="id">The identifier of the role in the roles catalog.</param>
    /// <param name="data">The group to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The group was deleted.</returns>
    [HttpDelete("{id}")]
    [Description("Eliminar un grupo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteGroup(Guid id, [FromBody] DeleteGroupDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<DeleteGroupCommand>(data), cancellationToken);

        return NoContent();
    }
}
