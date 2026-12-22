using Microsoft.AspNetCore.Components;
using PoolSite.Web.Pools;

namespace PoolSite.Web.Components;

/// <summary>A page of one pool: loads it from the address, or answers 404.</summary>
public abstract class PoolPage : ComponentBase
{
    [Parameter]
    public required string Group { get; set; }

    /// <summary>The group's current pool when left out.</summary>
    [Parameter]
    public string? Pool { get; set; }

    [CascadingParameter]
    public required HttpContext Http { get; set; }

    [Inject]
    public required PoolViewLoader Loader { get; set; }

    [Inject]
    public required NavigationManager Navigation { get; set; }

    protected PoolView? View { get; private set; }

    protected override async Task OnParametersSetAsync()
    {
        View = await Loader.LoadAsync(Group, Pool, Http.RequestAborted);
        if (View is null || !IsFound(View))
        {
            View = null;
            Navigation.NotFound();
        }
    }

    protected virtual bool IsFound(PoolView view) => true;
}
