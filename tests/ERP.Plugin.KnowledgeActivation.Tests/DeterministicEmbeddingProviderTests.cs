using ERP.Plugin.KnowledgeActivation.Embedding;
using Xunit;

namespace ERP.Plugin.KnowledgeActivation.Tests;

/// <summary>
/// Tests for the deterministic embedding provider (TDS v3.0 section
/// 9.3, milestone M24 part 2): the same text must always embed to
/// the same L2-normalized vector of the pgvector upgrade width, on
/// every machine, with no model download and no randomness.
/// </summary>
public class DeterministicEmbeddingProviderTests
{
    [Fact]
    public async Task EmbedAsync_ProducesThePgvectorUpgradeWidth()
    {
        // Arrange
        var provider = new DeterministicEmbeddingProvider();

        // Act
        var vector = await provider.EmbedAsync("The supplier is liable for defects.");

        // Assert
        Assert.Equal(DeterministicEmbeddingProvider.VectorDimensions, provider.Dimensions);
        Assert.Equal(DeterministicEmbeddingProvider.VectorDimensions, vector.Length);
    }

    [Fact]
    public async Task EmbedAsync_IsDeterministicForTheSameContent()
    {
        // Arrange
        var provider = new DeterministicEmbeddingProvider();
        var other = new DeterministicEmbeddingProvider();

        // Act
        var first = await provider.EmbedAsync("Liability is capped at the purchase price.");
        var second = await provider.EmbedAsync("Liability is capped at the purchase price.");
        var third = await other.EmbedAsync("Liability is capped at the purchase price.");

        // Assert: same content, same vector, across provider instances.
        Assert.Equal(first, second);
        Assert.Equal(first, third);
    }

    [Fact]
    public async Task EmbedAsync_DiffersForDifferentContent()
    {
        // Arrange
        var provider = new DeterministicEmbeddingProvider();

        // Act
        var liability = await provider.EmbedAsync("The supplier is liable for defects.");
        var delivery = await provider.EmbedAsync("Delivery happens within thirty days.");

        // Assert
        Assert.NotEqual(liability, delivery);
    }

    [Fact]
    public async Task EmbedAsync_ProducesUnitVectors()
    {
        // Arrange
        var provider = new DeterministicEmbeddingProvider();

        // Act
        var vector = await provider.EmbedAsync("Every chunk embeds to a unit vector.");

        // Assert: L2 norm 1 (cosine similarity reduces to the dot
        // product, the retrieval contract of part 3).
        var norm = MathF.Sqrt(vector.Select(value => value * value).Sum());
        Assert.Equal(1.0, (double)norm, 3);
    }

    [Fact]
    public async Task EmbedAsync_RefusesBlankContent()
    {
        // Arrange
        var provider = new DeterministicEmbeddingProvider();

        // Act + Assert
        await Assert.ThrowsAsync<ArgumentException>(() => provider.EmbedAsync("   "));
    }
}
