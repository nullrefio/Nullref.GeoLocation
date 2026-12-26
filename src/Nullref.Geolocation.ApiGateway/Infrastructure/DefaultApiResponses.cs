using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApiExplorer;

[assembly: ApiConventionType(typeof(Nullref.Geolocation.ApiGateway.Infrastructure.DefaultApiResponses))]

namespace Nullref.Geolocation.ApiGateway.Infrastructure;

/// <summary>
/// API convention mapping action-name prefixes to their documented responses. The first matching prefix in
/// declaration order wins, so the longer prefixes come first. An explicit [ProducesResponseType] on an action
/// replaces the convention. This API is public, read-only and rate-limit free, so the 401/403/422/429 responses the
/// platform standard documents elsewhere do not apply (see AGENTS.md).
/// </summary>
public static class DefaultApiResponses
{
    /// <summary>A file result.</summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ApiConventionNameMatch(ApiConventionNameMatchBehavior.Prefix)]
    public static void GetFile([ApiConventionTypeMatch(ApiConventionTypeMatchBehavior.Any)] params object[] parameters)
    {
    }

    /// <summary>A read with no body.</summary>
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ApiConventionNameMatch(ApiConventionNameMatchBehavior.Prefix)]
    public static void GetNoReturn([ApiConventionTypeMatch(ApiConventionTypeMatchBehavior.Any)] params object[] parameters)
    {
    }

    /// <summary>A read that returns a body.</summary>
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ApiConventionNameMatch(ApiConventionNameMatchBehavior.Prefix)]
    public static void Get([ApiConventionTypeMatch(ApiConventionTypeMatchBehavior.Any)] params object[] parameters)
    {
    }
}
