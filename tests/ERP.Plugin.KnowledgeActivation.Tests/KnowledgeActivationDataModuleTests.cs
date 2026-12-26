using System.Text.Json.Nodes;
using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ERP.Plugin.KnowledgeActivation.Tests;

/// <summary>
/// Data-module tests for the Knowledge Activation plugin (TDS v3.0
/// sections 6.9 and 9.3, milestone M24): the module contract, the
/// knowledgeactivation schema mapping, the pgvector embedding
/// annotation and the generated JSON Schema for the knowledge
/// source, chunk, chunk link and ingest run entities.
/// </summary>
public class KnowledgeActivationDataModuleTests
{
    [Fact]
    public void KnowledgeActivationModule_IsADataModule_WithKnowledgeActivationSchemaAndDbContext()
    {
        // Arrange
        var module = new KnowledgeActivationModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("knowledgeactivation", dataModule.Schema);
        Assert.Equal(typeof(KnowledgeActivationDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void KnowledgeActivationModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new KnowledgeActivationModule();

        // Act + Assert
        Assert.Equal("KnowledgeActivation", module.ModuleId);
        Assert.Equal("KnowledgeActivation", module.Module.ToString());
        Assert.Equal("KnowledgeActivationModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void KnowledgeActivationDbContext_UsesKnowledgeActivationDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("knowledgeactivation", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void KnowledgeActivationDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(KnowledgeSource)));
        Assert.NotNull(context.Model.FindEntityType(typeof(KnowledgeChunk)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ChunkLink)));
        Assert.NotNull(context.Model.FindEntityType(typeof(IngestRun)));
    }

    [Fact]
    public void KnowledgeActivationDbContext_KeepsUniqueBusinessKeysAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var source = context.Model.FindEntityType(typeof(KnowledgeSource))!;
        var chunk = context.Model.FindEntityType(typeof(KnowledgeChunk))!;
        var link = context.Model.FindEntityType(typeof(ChunkLink))!;
        var run = context.Model.FindEntityType(typeof(IngestRun))!;

        // Assert: the business key is unique, the chunk position is unique
        // within its source version, and the only schema-internal FKs are
        // the chunk to its source, the link to its two chunks and the run
        // to its source, all Restrict.
        var sourceKeyIndex = source.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(KnowledgeSource.SourceKey));
        Assert.True(sourceKeyIndex.IsUnique);

        var chunkPositionIndex = chunk.GetIndexes()
            .Single(index => index.Properties.Select(property => property.Name).SequenceEqual(
                new[] { nameof(KnowledgeChunk.SourceId), nameof(KnowledgeChunk.SourceVersion), nameof(KnowledgeChunk.Ordinal) }));
        Assert.True(chunkPositionIndex.IsUnique);

        var linkKeyIndex = link.GetIndexes()
            .Single(index => index.Properties.Select(property => property.Name).SequenceEqual(
                new[] { nameof(ChunkLink.FromChunkId), nameof(ChunkLink.ToChunkId), nameof(ChunkLink.LinkKind) }));
        Assert.True(linkKeyIndex.IsUnique);

        var runVersionIndex = run.GetIndexes()
            .Single(index => index.Properties.Select(property => property.Name).SequenceEqual(
                new[] { nameof(IngestRun.SourceId), nameof(IngestRun.SourceVersion) }));
        Assert.True(runVersionIndex.IsUnique);

        var chunkFks = chunk.GetForeignKeys().ToList();
        var chunkFk = Assert.Single(chunkFks);
        Assert.Equal(DeleteBehavior.Restrict, chunkFk.DeleteBehavior);
        Assert.Equal(typeof(KnowledgeSource), chunkFk.PrincipalEntityType.ClrType);

        var linkFks = link.GetForeignKeys().ToList();
        Assert.Equal(2, linkFks.Count);
        Assert.All(linkFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        Assert.Equal(typeof(KnowledgeChunk), linkFks.Single(fk => fk.Properties.Single().Name == nameof(ChunkLink.FromChunkId)).PrincipalEntityType.ClrType);
        Assert.Equal(typeof(KnowledgeChunk), linkFks.Single(fk => fk.Properties.Single().Name == nameof(ChunkLink.ToChunkId)).PrincipalEntityType.ClrType);

        var runFks = run.GetForeignKeys().ToList();
        var runFk = Assert.Single(runFks);
        Assert.Equal(DeleteBehavior.Restrict, runFk.DeleteBehavior);
        Assert.Equal(typeof(KnowledgeSource), runFk.PrincipalEntityType.ClrType);

        // The contract anchor stays logical: no FK crosses the schema
        // boundary, so the host's LegalContract register (M16) stays the
        // source of truth.
        Assert.Empty(source.GetForeignKeys());
    }

    [Fact]
    public void KnowledgeChunk_Embedding_IsProviderNativeWithPgvectorUpgradeComment()
    {
        // Arrange
        using var context = NewContext();

        // Act: the column comment lives on the relational model (the model
        // EnsureCreated generates DDL from), not on the read-optimized
        // property model.
        var relational = context.Model.GetRelationalModel();
        var table = relational.FindTable("KnowledgeChunk", "knowledgeactivation");
        var column = table?.FindColumn(nameof(KnowledgeChunk.Embedding));

        // Assert: the embedding stays on the provider-native real[] storage
        // (works on any PostgreSQL, InMemory and CI included), and the
        // pgvector upgrade is recorded as the column comment for the Z-13
        // rig (the milestone M16 InMemory-safe annotation pattern).
        var embedding = context.Model.FindEntityType(typeof(KnowledgeChunk))!
            .FindProperty(nameof(KnowledgeChunk.Embedding))!;
        Assert.Equal(typeof(float[]), embedding.ClrType);
        Assert.DoesNotContain("vector", embedding.GetColumnType(), StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(column);
        Assert.Contains("vector(1024)", column!.Comment);
    }

    [Fact]
    public void KnowledgeActivationSchemaProvider_ExposesKnowledgeActivationModuleSchema()
    {
        // Arrange
        var provider = new KnowledgeActivationSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("KnowledgeActivation", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("KnowledgeActivation module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "KnowledgeSource", "KnowledgeChunk", "ChunkLink", "IngestRun"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void KnowledgeActivationSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new KnowledgeActivationSchemaProvider().GetSchema())!;

        // Act
        var source = Definition(schema, "KnowledgeSource");
        var sourceProperties = Properties(source);
        var sourceRequired = (JsonArray)source["required"]!;

        // Assert
        Assert.Contains("SourceKey", sourceRequired.Select(node => (string?)node));
        Assert.Contains("Title", sourceRequired.Select(node => (string?)node));

        var sourceKey = (JsonObject)sourceProperties["SourceKey"]!;
        Assert.Equal("string", (string?)sourceKey["type"]);
        Assert.Equal(200, (int?)sourceKey["maxLength"]);

        var citation = (JsonObject)Properties(Definition(schema, "KnowledgeChunk"))["Citation"]!;
        Assert.Equal("string", (string?)citation["type"]);
        Assert.Equal(400, (int?)citation["maxLength"]);

        // Enums map to string + enum arrays.
        var kind = (JsonObject)sourceProperties["Kind"]!;
        var kindValues = (JsonArray)kind["enum"]!;
        Assert.Contains("Contract", kindValues.Select(node => (string?)node));
        Assert.Contains("Policy", kindValues.Select(node => (string?)node));
        Assert.Contains("Sop", kindValues.Select(node => (string?)node));
        Assert.Contains("Schema", kindValues.Select(node => (string?)node));
        Assert.Contains("Manual", kindValues.Select(node => (string?)node));

        var status = (JsonObject)sourceProperties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Active", statusValues.Select(node => (string?)node));
        Assert.Contains("Superseded", statusValues.Select(node => (string?)node));
        Assert.Contains("Deleted", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void KnowledgeActivationSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new KnowledgeActivationSchemaProvider().GetSchema())!;

        // Act
        var source = Properties(Definition(schema, "KnowledgeSource"));
        var chunk = Properties(Definition(schema, "KnowledgeChunk"));
        var link = Properties(Definition(schema, "ChunkLink"));

        // Assert: the declared FKs (chunk to its source, link to its two
        // chunks) carry the generated description; the logical cross-schema
        // refs (the contract anchor of the source, the host jump-link of
        // the edge) are plain Guids without an FK description.
        var chunkSourceId = (JsonObject)chunk["SourceId"]!;
        Assert.Contains("Foreign key", (string?)chunkSourceId["description"]);
        Assert.Equal("string", (string?)chunkSourceId["type"]);
        Assert.Equal("uuid", (string?)chunkSourceId["format"]);

        var linkFromId = (JsonObject)link["FromChunkId"]!;
        Assert.Contains("Foreign key", (string?)linkFromId["description"]);
        var linkToId = (JsonObject)link["ToChunkId"]!;
        Assert.Contains("Foreign key", (string?)linkToId["description"]);

        var externalRef = (JsonObject)source["ExternalRef"]!;
        Assert.Null((string?)externalRef["description"]);
        Assert.Equal("uuid", (string?)externalRef["format"]);
    }

    [Fact]
    public void KnowledgeActivationModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new KnowledgeActivationModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module capability; the endpoint contributor joins in
        // part 3 with the read-only knowledge search surface.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
    }

    private static KnowledgeActivationDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<KnowledgeActivationDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
