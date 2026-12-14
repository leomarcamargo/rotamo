using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Rotamo.Backoffice.Components;

/// <summary>The render modes of the pages.</summary>
public static class RenderModes
{
    /// <summary>
    /// Interactive Server without prerendering, so a page that calls an API when it loads does it once, with the
    /// session of its circuit, instead of twice.
    /// </summary>
    public static readonly IComponentRenderMode InteractiveServerNoPrerender = new InteractiveServerRenderMode(prerender: false);
}
