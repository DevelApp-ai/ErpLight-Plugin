using ERP.Plugin.Telecommunications.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.Plugin.Telecommunications.Tests;

/// <summary>
/// Plugin API endpoint tests (TDS v3.0 section 7, milestone M22): the
/// module contributes read-only product specification, offering and
/// product order endpoints through <see cref="IEndpointContributor"/>,
/// relative to the host's /api/telecommunications route group. The
/// recording route builder keeps the contributed endpoints so the
/// tests can assert the registered patterns and HTTP methods.
/// </summary>
public class TelecommunicationsApiTests
{
    [Fact]
    public void TelecommunicationsModule_IsAnEndpointContributor()
    {
        // Arrange
        var module = new TelecommunicationsModule();

        // Act + Assert
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    [Fact]
    public void MapEndpoints_RegistersReadOnlyApiPatterns()
    {
        // Arrange
        var module = new TelecommunicationsModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert
        var patterns = Patterns(builder);
        Assert.Equal(7, patterns.Count);
        Assert.Contains("/product-specifications", patterns);
        Assert.Contains("/product-specifications/{specificationId}", patterns);
        Assert.Contains("/product-offerings", patterns);
        Assert.Contains("/product-offerings/{offeringId}", patterns);
        Assert.Contains("/product-orders", patterns);
        Assert.Contains("/product-orders/{orderId}", patterns);
        Assert.Contains("/product-orders/{orderId}/items", patterns);
    }

    [Fact]
    public void MapEndpoints_RegistersGetEndpointsOnly()
    {
        // Product catalog and product ordering reads come from the
        // plugin persistence schema.
        // Arrange
        var module = new TelecommunicationsModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert: the M9 surface is read-only, so every endpoint is a GET.
        var endpoints = builder.DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();
        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
            Assert.Equal("GET", endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single()));
    }

    private static List<string?> Patterns(RecordingEndpointRouteBuilder builder)
        => builder.DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();

    /// <summary>
    /// Minimal IEndpointRouteBuilder implementation that records the data
    /// sources contributed by MapEndpoints, mirroring how the host groups
    /// plugin endpoints under /api/{module}.
    /// </summary>
    private sealed class RecordingEndpointRouteBuilder : IEndpointRouteBuilder
    {
        private readonly List<EndpointDataSource> _dataSources = new();

        public ICollection<EndpointDataSource> DataSources => _dataSources;

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection()
            .AddDbContext<TelecommunicationsDbContext>()
            .BuildServiceProvider();

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
    }
}
