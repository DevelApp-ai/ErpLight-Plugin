using System.Security.Cryptography;
using System.Text;

namespace ERP.Plugin.KnowledgeActivation.Embedding;

/// <summary>
/// The deterministic embedding provider (TDS v3.0 section 9.3,
/// milestone M24 part 2): the SHA-256 content hash drives a fixed
/// L2-normalized vector, so the same text always embeds to the same
/// vector on every machine, in CI and on the rig, with no model
/// download and no randomness. This is the ingestion default and
/// the test double in one: retrieval quality comes from the real
/// ONNX or configured provider on the Z-13 rig, while the module
/// and its pipeline stay fully deterministic everywhere else. The
/// vector width matches the multilingual-e5-large width the
/// pgvector upgrade comment records, so swapping providers never
/// changes the column shape.
/// </summary>
public sealed class DeterministicEmbeddingProvider : IEmbeddingProvider
{
    /// <summary>The multilingual-e5-large width (the pgvector upgrade width).</summary>
    public const int VectorDimensions = 1024;

    /// <summary>Always <see cref="VectorDimensions"/>.</summary>
    public int Dimensions => VectorDimensions;

    /// <summary>
    /// Embeds one text into a deterministic, L2-normalized vector of
    /// <see cref="VectorDimensions"/> floats derived from the SHA-256
    /// content hash.
    /// </summary>
    /// <param name="content">The text to embed.</param>
    /// <exception cref="ArgumentException">The content is blank.</exception>
    public Task<float[]> EmbedAsync(string content, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("The content to embed is required.", nameof(content));
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(content));

        var vector = new float[VectorDimensions];
        for (var i = 0; i < VectorDimensions; i++)
        {
            // Cycle the 32 hash bytes and map each to [-1, 1).
            vector[i] = (hash[i % hash.Length] / 128f) - 1f;
        }

        // L2-normalize so cosine similarity reduces to a dot product of
        // unit vectors, the same contract the pgvector cosine operator and
        // the retrieval service (part 3) rely on.
        var sumOfSquares = 0f;
        for (var i = 0; i < VectorDimensions; i++)
        {
            sumOfSquares += vector[i] * vector[i];
        }

        var norm = MathF.Sqrt(sumOfSquares);
        if (norm > 0f)
        {
            for (var i = 0; i < VectorDimensions; i++)
            {
                vector[i] /= norm;
            }
        }

        return Task.FromResult(vector);
    }
}
