using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Nullref.Common.ModelBases.Models;
using Nullref.Geolocation.DataStorage;
using Nullref.Geolocation.LocationService;
using Nullref.Geolocation.ApiGateway.Controllers;
using Nullref.Geolocation.ApiGateway.Infrastructure;
using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.Geolocation.ApiGateway.Tests;

/// <summary>
/// Reflection convention tests for the platform standards (sections 9, 15, 16, 18). Plain reflection is used because
/// Nullref.Common.FluentReflection is not available in the local feed.
/// </summary>
public class ConventionTests
{
    private static readonly string[] s_conventionPrefixes = ["GetFile", "GetNoReturn", "Get"];

    private static IEnumerable<MethodInfo> Actions() =>
        typeof(LocationController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes().Any(a => a is HttpMethodAttribute));

    [Fact]
    public void Controller_HasActions() => Assert.NotEmpty(Actions());

    [Fact]
    public void EveryAction_HasSwaggerOperationSummary()
    {
        var missing = Actions()
            .Where(m => string.IsNullOrWhiteSpace(m.GetCustomAttribute<SwaggerOperationAttribute>()?.Summary))
            .Select(m => m.Name).ToList();
        Assert.True(missing.Count == 0, "Missing [SwaggerOperation(Summary)]: " + string.Join(", ", missing));
    }

    [Fact]
    public void EveryParameter_IsRequiredAndHasABindingSource()
    {
        var bad = new List<string>();
        foreach (var action in Actions())
        {
            foreach (var p in action.GetParameters())
            {
                var hasSource = p.GetCustomAttributes().Any(a => a is IBindingSourceMetadata);
                var isRequired = p.GetCustomAttribute<RequiredAttribute>() != null || p.HasDefaultValue;
                if (!hasSource || !isRequired) bad.Add($"{action.Name}.{p.Name}");
            }
        }
        Assert.True(bad.Count == 0, "Parameters without a binding source / [Required]: " + string.Join(", ", bad));
    }

    [Fact]
    public void EveryAction_DocumentsItsResponses()
    {
        // An explicit [ProducesResponseType] replaces the convention; otherwise the name must match a convention prefix.
        var bad = Actions()
            .Where(m => !m.GetCustomAttributes<ProducesResponseTypeAttribute>().Any()
                        && !s_conventionPrefixes.Any(p => m.Name.StartsWith(p, StringComparison.Ordinal)))
            .Select(m => m.Name).ToList();
        Assert.True(bad.Count == 0, "Actions with neither [ProducesResponseType] nor a DefaultApiResponses prefix: " + string.Join(", ", bad));
    }

    [Fact]
    public void ConventionIsRegisteredOnTheAssembly()
    {
        var attr = typeof(DefaultApiResponses).Assembly.GetCustomAttribute<ApiConventionTypeAttribute>();
        Assert.NotNull(attr);
        Assert.Equal(typeof(DefaultApiResponses), attr!.ConventionType);
    }

    private static IEnumerable<Type> ModelTypes() =>
        typeof(IGeoLocationService).Assembly.GetExportedTypes()
            .Where(t => t.IsClass && t.Namespace == "Nullref.Geolocation.LocationService.Models");

    [Fact]
    public void EveryModel_ImplementsIModel()
    {
        var bad = ModelTypes().Where(t => !typeof(IModel).IsAssignableFrom(t)).Select(t => t.Name).ToList();
        Assert.True(bad.Count == 0, "Models not implementing IModel: " + string.Join(", ", bad));
    }

    [Fact]
    public void NoModel_UsesDateTime()
    {
        var bad = ModelTypes()
            .SelectMany(t => t.GetProperties().Select(p => (t, p)))
            .Where(x => x.p.PropertyType == typeof(DateTime) || x.p.PropertyType == typeof(DateTime?)
                        || x.p.PropertyType == typeof(DateTimeOffset) || x.p.PropertyType == typeof(DateTimeOffset?))
            .Select(x => $"{x.t.Name}.{x.p.Name}").ToList();
        Assert.True(bad.Count == 0, "DateTime on a UI model (use LocalDate/LocalDateTime): " + string.Join(", ", bad));
    }

    [Fact]
    public void DataStorage_DoesNotSeedWithHasData()
    {
        var options = new DbContextOptionsBuilder<GeoLocationDataContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused", o => o.UseNetTopologySuite())
            .Options;
        using var context = new GeoLocationDataContext(options);
        var model = context.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model;
        var seeded = model.GetEntityTypes().Where(e => e.GetSeedData().Any()).Select(e => e.Name).ToList();
        Assert.True(seeded.Count == 0, "HasData is forbidden (seed through the seeder): " + string.Join(", ", seeded));
    }
}
