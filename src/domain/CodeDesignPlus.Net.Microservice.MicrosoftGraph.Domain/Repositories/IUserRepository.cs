namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Repositories;

public interface IUserRepository : IRepositoryBase
{
    /// <summary>
    /// Si ese correo ya tiene cuenta en el proveedor de identidad.
    /// </summary>
    /// <remarks>
    /// El registro guarda al usuario antes de que el proveedor le cree la cuenta. Si la persona lo deja a medias, queda un
    /// usuario sin identidad (<see cref="Guid.Empty"/>): ese no ocupa el correo.
    /// </remarks>
    /// <param name="email">The email address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when a user with that email is linked to an identity of the provider.</returns>
    Task<bool> HasAccountAsync(string email, CancellationToken cancellationToken);

    /// <summary>
    /// Descarta el registro a medias de ese correo, para que lo reemplace uno nuevo. Ningún otro micro lo conoce: el usuario
    /// se anuncia cuando queda ligado a su identidad.
    /// </summary>
    /// <param name="email">The email address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task DiscardUnfinishedSignUpAsync(string email, CancellationToken cancellationToken);

    Task<UserAggregate> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<UserAggregate> GetByIdentityProviderId(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Anade un grupo a la copia local del usuario sin reescribir el documento entero.
    /// </summary>
    /// <remarks>
    /// Los grupos los asignan procesos distintos que pueden coincidir en el tiempo: al registrar una
    /// titularidad y su residente llegan dos eventos y este microservicio los atiende a la vez. Leer el
    /// usuario, anadirle un grupo y guardarlo entero hace que el ultimo en escribir borre lo del otro
    /// — <b>y ocurrio</b>: el 2026-08-19 cuatro usuarios se quedaron con un solo grupo en la base local
    /// aunque en Entra tenian los dos, porque las dos asignaciones cayeron con milisegundos de diferencia.
    /// <para>
    /// Con <c>$addToSet</c> la base anade sobre el estado real, no sobre el que se leyo. Ademas no duplica,
    /// asi que reintentar la operacion es inofensivo.
    /// </para>
    /// </remarks>
    /// <returns><c>true</c> si el grupo no estaba y se anadio.</returns>
    Task<bool> AddRoleAsync(Guid id, Guid idRoleIdentityServer, CancellationToken cancellationToken);

    /// <summary>
    /// Quita un grupo de la copia local del usuario sin reescribir el documento entero.
    /// </summary>
    /// <remarks>
    /// Es el simetrico de <see cref="AddRoleAsync"/> y tenia la misma carrera al reves: quitar un grupo
    /// releyendo y reescribiendo el documento resucita los grupos que otra operacion acabara de anadir.
    /// <c>$pull</c> quita solo lo que se pide y deja el resto como este en la base.
    /// </remarks>
    /// <returns><c>true</c> si el grupo estaba y se quito.</returns>
    Task<bool> RemoveRoleAsync(Guid id, Guid idRoleIdentityServer, CancellationToken cancellationToken);
}
