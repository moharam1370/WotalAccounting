using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Wotal.SharedKernel;

namespace Wotal.Web.Components.Pages.Finance;

public abstract class SalesPanelBase : ComponentBase
{
    [Inject] protected ICurrentContext Current { get; set; } = default!;
    [Inject] private IServiceScopeFactory Scopes { get; set; } = default!;

    protected IServiceScope BeginOperation()
    {
        var scope = Scopes.CreateScope();
        scope.ServiceProvider.GetRequiredService<ICurrentContext>().CopyFrom(Current);
        return scope;
    }
}
