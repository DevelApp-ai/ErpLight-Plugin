namespace ERP.Plugin.KnowledgeActivation.Embedding;

/// <summary>
/// The embedding provider of the Knowledge Activation module (TDS
/// v3.0 section 9.3, milestone M24 part 2): one vector for one text.
/// The deterministic provider serves CI and every PostgreSQL; the
/// Z-13 rig swaps in the local ONNX vectorizer
/// (multilingual-e5-large, the vector(1024) width the pgvector
/// upgrade comment records) or the configured cloud provider, with
/// the EU data-residency posture of the answer synthesis path.
/// </summary>
public interface IEmbeddingProvider
{
    /// <summary>The width of every vector this provider produces.</summary>
    int Dimensions { get; }

    /// <summary>
    /// Embeds one text into a vector of <see cref="Dimensions"/> floats.
    /// </summary>
    /// <param name="content">The text to embed.</param>
    /// <exception cref="ArgumentException">The content is blank.</exception>
    Task<float[]> EmbedAsync(string content, CancellationToken cancellationToken = default);
}
