using CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace CodeDesignPlus.Net.Microservice.MicrosoftGraph.Rest.Test.Controllers;

/// <summary>
/// El micro solo expone lo que llama el proveedor de identidad y el registro de la app. Las cuentas y los grupos se
/// cambian por eventos de ms-users y ms-roles: un endpoint que los cambie aquí se saltaría a sus dueños.
/// </summary>
public class PublicSurfaceTest
{
    [Fact]
    public void Rest_OnlyExposesIdentityProviderController()
    {
        var controllers = typeof(IdentityProviderController).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .ToList();

        Assert.Equal([typeof(IdentityProviderController)], controllers);
    }
}
