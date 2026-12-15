using ERP.Plugin.ProfessionalServices.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.Plugin.ProfessionalServices.Tests;

/// <summary>
/// Plugin API endpoint tests (TDS v3.0 section 7, milestone M19): the
/// module contributes read-only expense, billing-rate and
/// engagement-invoice endpoints through <see cref="IEndpointContributor"/>,
/// relative to the host's /api/professionalservices route group. The
/// recording route builder keeps the contributed endpoints so the
/// tests can assert the registered patterns and HTTP methods.
/// </summary>
public class ProfessionalServicesApiTests
{
    [Fact]
    public void ProfessionalServicesModule_IsAnEndpointContributor()
    {
        // Arrange
        var module = new ProfessionalServicesModule();

        // Act + Assert
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    [Fact]
    public void MapEndpoints_RegistersReadOnlyApiPatterns()
    {
        // Arrange
        var module = new ProfessionalServicesModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert
        var patterns = Patterns(builder);
        Assert.Equal(6, patterns.Count);
        Assert.Contains("/expenses", patterns);
        Assert.Contains("/expenses/{expenseId}", patterns);
        Assert.Contains("/billing-rates", patterns);
        Assert.Contains("/invoices", patterns);
        Assert.Contains("/invoices/{engagementInvoiceId}", patterns);
        Assert.Contains("/invoices/{engagementInvoiceId}/lines", patterns);
    }

    [Fact]
    public void MapEndpoints_RegistersGetEndpointsOnly()
    {
        // Expense, rate and invoice reads come from the plugin
        // persistence schema.
        // Arrange
        var module = new ProfessionalServicesModule();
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
            .AddDbContext<ProfessionalServicesDbContext>()
            .BuildServiceProvider();

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
    }
}
