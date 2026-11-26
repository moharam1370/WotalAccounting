using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Wotal.SharedKernel;

namespace Wotal.Web.Services;

public sealed class WorkspaceCircuitHandler(ICurrentContext context, AuthenticationStateProvider auth,
    IServiceScopeFactory scopes, NavigationManager navigation) : CircuitHandler
{
    private readonly SemaphoreSlim _eventStart = new(1, 1);

    public override Func<CircuitInboundActivityContext, Task> CreateInboundActivityHandler(
        Func<CircuitInboundActivityContext, Task> next) => async activity =>
    {
        if (context.CompanyId is not Guid company || context.FiscalYearId is not Guid year)
        {
            await next(activity);
            return;
        }

        Task dispatch;
        await _eventStart.WaitAsync();
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var access = scope.ServiceProvider.GetRequiredService<WorkspaceAccess>();
            var principal = (await auth.GetAuthenticationStateAsync()).User;
            if (!await access.IsCurrentAsync(principal))
            {
                navigation.NavigateTo("/logout", forceLoad: true);
                return;
            }
            if ((await access.ListAsync(principal, company, year)).Count == 0)
            {
                navigation.NavigateTo("/workspace", forceLoad: true);
                return;
            }

            // Start events in arrival order. Dialog handlers can await later events.
            dispatch = next(activity);
        }
        finally { _eventStart.Release(); }

        await dispatch;
    };
}
