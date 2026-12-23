namespace ERP.Plugin.ECommerce;

/// <summary>
/// The built-in GS1 code lists of the E-Commerce module (TDS v3.0
/// section 7.2, milestone M23): the GTIN (8, 12, 13 and 14 digit
/// forms) and the GLN (13 digits) as public key structures, validated
/// with the public GS1 check-digit algorithm. Only the public key
/// structures and the algorithm are used: no licensed GS1 material
/// is copied and no certified conformance is claimed (the same
/// posture as ISO 20022 in M20, FHIR in M21 and TMF in M22). The
/// service is pure arithmetic: it never touches persistence, so the
/// read-only API surface, the interchange service and the later
/// write services share one code-list contract. A malformed key
/// (wrong length or non-digit characters) is an
/// <see cref="ArgumentException"/>; a well-formed key with an
/// invalid check digit is an <see cref="InvalidOperationException"/>
/// naming the violated rule.
/// </summary>
public sealed class Gs1CodeListService
{
    /// <summary>The GS1 key lengths the GTIN code list accepts.</summary>
    private static readonly int[] GtinLengths = { 8, 12, 13, 14 };

    /// <summary>
    /// Validates and normalizes one GTIN: 8, 12, 13 or 14 digits
    /// with a valid GS1 check digit. Surrounding whitespace is
    /// trimmed off.
    /// </summary>
    /// <param name="gtin">The GTIN to validate.</param>
    /// <returns>The trimmed GTIN, unchanged when valid.</returns>
    /// <exception cref="ArgumentException">The GTIN has a wrong length or carries non-digit characters.</exception>
    /// <exception cref="InvalidOperationException">The GTIN check digit is invalid.</exception>
    public string NormalizeGtin(string gtin)
    {
        ArgumentNullException.ThrowIfNull(gtin);
        var key = gtin.Trim();
        if (!GtinLengths.Contains(key.Length))
        {
            throw new ArgumentException(
                "The GTIN length must be 8, 12, 13 or 14 digits.",
                nameof(gtin));
        }

        if (!key.All(char.IsDigit))
        {
            throw new ArgumentException("The GTIN must be digits only.", nameof(gtin));
        }

        if (!IsValidCheckDigit(key))
        {
            throw new InvalidOperationException("The GTIN check digit is invalid.");
        }

        return key;
    }

    /// <summary>
    /// Validates and normalizes one GLN: exactly 13 digits with a
    /// valid GS1 check digit. Surrounding whitespace is trimmed off.
    /// </summary>
    /// <param name="gln">The GLN to validate.</param>
    /// <returns>The trimmed GLN, unchanged when valid.</returns>
    /// <exception cref="ArgumentException">The GLN has a wrong length or carries non-digit characters.</exception>
    /// <exception cref="InvalidOperationException">The GLN check digit is invalid.</exception>
    public string NormalizeGln(string gln)
    {
        ArgumentNullException.ThrowIfNull(gln);
        var key = gln.Trim();
        if (key.Length != 13)
        {
            throw new ArgumentException(
                "The GLN length must be exactly 13 digits.",
                nameof(gln));
        }

        if (!key.All(char.IsDigit))
        {
            throw new ArgumentException("The GLN must be digits only.", nameof(gln));
        }

        if (!IsValidCheckDigit(key))
        {
            throw new InvalidOperationException("The GLN check digit is invalid.");
        }

        return key;
    }

    /// <summary>
    /// Checks one GS1 key with the public check-digit algorithm:
    /// number the digits from the right (the check digit is position
    /// 1), weight positions 2, 4, 6... with 3 and positions 3, 5,
    /// 7... with 1, and the check digit completes the weighted sum to
    /// the next multiple of ten. The key is already known to be
    /// digits only.
    /// </summary>
    private static bool IsValidCheckDigit(string key)
    {
        var sum = 0;
        for (var index = 0; index < key.Length - 1; index++)
        {
            // From the right of the data digits, weights alternate 3, 1, 3, 1...
            var weight = (key.Length - 2 - index) % 2 == 0 ? 3 : 1;
            sum += (key[index] - '0') * weight;
        }

        return (10 - sum % 10) % 10 == key[^1] - '0';
    }
}
