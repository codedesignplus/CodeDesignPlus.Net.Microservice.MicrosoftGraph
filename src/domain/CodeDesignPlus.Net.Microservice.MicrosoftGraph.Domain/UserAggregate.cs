using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.ValueObjects;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.DomainEvents;
using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Domain;

public class UserAggregate(Guid id) : AggregateRootBase(id)
{
    public Guid IdentityProviderId { get; private set; }
    public IdentityProvider IdentityProvider { get; private set; }
    public string Email { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Phone { get; private set; } = null!;
    public string? DisplayName { get; private set; } = null!;
    public string DocumentNumber { get; private set; } = null!;
    /// <summary>
    /// El tipo de documento del catalogo de ms-catalogs. Obligatorio al crear (pendings/663): la factura electronica lleva
    /// el tipo y el numero del adquiriente. Sigue anulable en la propiedad por los usuarios guardados antes.
    /// </summary>
    public DocumentType? DocumentType { get; private set; }
    public Guid[] IdRoles { get; private set; } = [];
    public bool WasCreatedFromSSO { get; private set; }

    public static UserAggregate Create(Guid id, Guid idIdentityProvider, IdentityProvider identityProvider, string firstName, string lastName, string email, string phone, string? displayName, string documentNumber, DocumentType documentType, string? passwordKey, string? passwordCipher, bool wasCreatedFromSSO, bool isActive)
    {
        DomainGuard.GuidIsEmpty(id, Errors.IdIsInvalid);
        DomainGuard.GuidIsEmpty(idIdentityProvider, Errors.IdIdentityProviderIsInvalid);
        DomainGuard.IsTrue(identityProvider == IdentityProvider.None, Errors.IdentityProviderIsInvalid);
        DomainGuard.IsNullOrEmpty(firstName, Errors.FirstNameIsRequired);
        DomainGuard.IsNullOrEmpty(lastName, Errors.LastNameIsRequired);
        DomainGuard.IsNullOrEmpty(phone, Errors.PhoneIsRequired);
        DomainGuard.IsNullOrEmpty(email, Errors.EmailIsInvalid);
        DomainGuard.IsNullOrEmpty(documentNumber, Errors.DocumentNumberIsRequired);
        DomainGuard.IsNull(documentType, Errors.DocumentTypeIsRequired);
        DomainGuard.IsNullOrWhiteSpace(documentType.Code, Errors.DocumentTypeIsRequired);

        var aggregate = new UserAggregate(id)
        {
            IdentityProviderId = idIdentityProvider,
            IdentityProvider = identityProvider,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = phone,
            DisplayName = displayName,
            DocumentNumber = documentNumber,
            DocumentType = documentType,
            WasCreatedFromSSO = wasCreatedFromSSO,
            IsActive = isActive
        };

        aggregate.AddEvent(UserCreatedDomainEvent.Create(id, firstName, lastName, email, phone, displayName, documentNumber, documentType, passwordKey, passwordCipher, wasCreatedFromSSO, isActive));

        return aggregate;
    }


    public static UserAggregate CreateFromSSO(Guid id, string firstName, string lastName, string email, string phone, string? displayName, string documentNumber, DocumentType documentType, bool isActive, DocumentCheckDigitRules documentRules)
    {
        DomainGuard.GuidIsEmpty(id, Errors.IdIsInvalid);
        DomainGuard.IsNullOrEmpty(firstName, Errors.FirstNameIsRequired);
        DomainGuard.IsNullOrEmpty(lastName, Errors.LastNameIsRequired);
        DomainGuard.IsNullOrEmpty(phone, Errors.PhoneIsRequired);
        DomainGuard.IsNullOrEmpty(email, Errors.EmailIsInvalid);
        DomainGuard.IsNullOrEmpty(documentNumber, Errors.DocumentNumberIsRequired);
        DomainGuard.IsNull(documentType, Errors.DocumentTypeIsRequired);
        DomainGuard.IsNullOrWhiteSpace(documentType.Code, Errors.DocumentTypeIsRequired);
        DomainGuard.IsNull(documentRules, Errors.DocumentRulesAreRequired);

        documentRules.Ensure(documentType.Code, documentNumber);

        var aggregate = new UserAggregate(id)
        {
            IdentityProviderId = Guid.Empty,
            IdentityProvider = IdentityProvider.MicrosoftEntraExternalId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = phone,
            DisplayName = displayName,
            DocumentNumber = documentNumber,
            DocumentType = documentType,
            WasCreatedFromSSO = true,
            IsActive = isActive,
            CreatedAt = SystemClock.Instance.GetCurrentInstant()
        };

        return aggregate;
    }

    /// <summary>
    /// Si el usuario ya quedó ligado a otra identidad del proveedor, distinta de la que llega.
    /// </summary>
    /// <remarks>
    /// Un usuario recién creado desde el registro todavía no tiene identidad (<see cref="Guid.Empty"/>): eso no cuenta como
    /// estar ligado a otra. Con la misma identidad tampoco.
    /// </remarks>
    /// <param name="identityProviderId">The identity that is signing in.</param>
    /// <returns><c>true</c> when the user already belongs to another identity of the provider.</returns>
    public bool IsLinkedToAnotherIdentityProvider(Guid identityProviderId)
    {
        return IdentityProviderId != Guid.Empty && IdentityProviderId != identityProviderId;
    }

    /// <summary>
    /// Liga el usuario a su identidad del proveedor y vuelve a anunciarlo a los demás micros.
    /// </summary>
    /// <remarks>
    /// Nunca reasigna la identidad de un usuario que ya tiene otra (pendings/775): con una segunda identidad para el mismo
    /// correo —el mismo correo entrando por otro proveedor, por ejemplo— el usuario cambiaría de dueño. La vinculación de
    /// cuentas es una decisión aparte.
    /// </remarks>
    /// <param name="identityProviderId">The identity of the provider that is signing in.</param>
    public void CompleteProviderRegistration(Guid identityProviderId)
    {
        DomainGuard.GuidIsEmpty(identityProviderId, Errors.IdIdentityProviderIsInvalid);
        DomainGuard.IsTrue(IsLinkedToAnotherIdentityProvider(identityProviderId), Errors.IdentityProviderIdAlreadyAssigned);

        IdentityProviderId = identityProviderId;
        UpdatedAt = SystemClock.Instance.GetCurrentInstant();

        this.AddEvent(UserCreatedDomainEvent.Create(Id, FirstName, LastName, Email, Phone, DisplayName, DocumentNumber, DocumentType!, null, null, WasCreatedFromSSO, IsActive));
    }

    public void AddRole(Guid idRoleIdentityServer)
    {
        DomainGuard.GuidIsEmpty(idRoleIdentityServer, Errors.IdIsInvalid);

        DomainGuard.IsTrue(IdRoles.Contains(idRoleIdentityServer), Errors.RoleAlreadyAdded);

        IdRoles = [.. IdRoles, idRoleIdentityServer];
    }

    public void RemoveRole(Guid idRoleIdentityServer)
    {
        DomainGuard.GuidIsEmpty(idRoleIdentityServer, Errors.IdIsInvalid);

        DomainGuard.IsFalse(IdRoles.Contains(idRoleIdentityServer), Errors.RoleCannotBeRemoved);

        IdRoles = [.. IdRoles.Where(x => x != idRoleIdentityServer)];
    }
}
