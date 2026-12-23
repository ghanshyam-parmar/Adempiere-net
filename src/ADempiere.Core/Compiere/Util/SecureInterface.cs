namespace Compiere.Util;

/// <summary>
/// Pluggable security services (encryption, digests, salted hashes).
/// Port of <c>org.compiere.util.SecureInterface</c>.
/// </summary>
/// <remarks>
/// The default implementation class name is <c>Compiere.Util.Secure</c>; Java's default is
/// <c>org.compiere.util.Secure</c>. Only the namespace differs, because the port renames namespaces mechanically.
/// </remarks>
public interface SecureInterface
{
    /// <summary>Property naming the implementation class (Java's <c>ADEMPIERE_SECURE</c>).</summary>
    public const string ADEMPIERE_SECURE = "ADEMPIERE_SECURE";

    /// <summary>Default implementation class name.</summary>
    public const string ADEMPIERE_SECURE_DEFAULT = "Compiere.Util.Secure";

    /// <summary>Marker prefix of a clear (unencrypted) value.</summary>
    public const string CLEARVALUE_START = "xyz";

    /// <summary>Marker suffix of a clear value (empty in Java).</summary>
    public const string CLEARVALUE_END = "";

    /// <summary>Marker prefix of an encrypted value.</summary>
    public const string ENCRYPTEDVALUE_START = "~";

    /// <summary>Marker suffix of an encrypted value.</summary>
    public const string ENCRYPTEDVALUE_END = "~";

    /// <summary>Encrypts <paramref name="value"/>.</summary>
    string? Encrypt(string? value);

    /// <summary>Decrypts <paramref name="value"/>.</summary>
    string? Decrypt(string? value);

    /// <summary>Encrypts an integer; values are returned unchanged.</summary>
    int? Encrypt(int? value);

    /// <summary>Decrypts an integer; values are returned unchanged.</summary>
    int? Decrypt(int? value);

    /// <summary>Encrypts a decimal; values are returned unchanged.</summary>
    decimal? Encrypt(decimal? value);

    /// <summary>Decrypts a decimal; values are returned unchanged.</summary>
    decimal? Decrypt(decimal? value);

    /// <summary>Encrypts a timestamp; values are returned unchanged.</summary>
    DateTime? Encrypt(DateTime? value);

    /// <summary>Decrypts a timestamp; values are returned unchanged.</summary>
    DateTime? Decrypt(DateTime? value);

    /// <summary>Returns the MD5 digest as a 32-character hex string.</summary>
    string GetDigest(string? value);

    /// <summary>Returns whether <paramref name="value"/> is a valid digest.</summary>
    bool IsDigest(string? value);

    /// <summary>Returns the salted, iterated SHA-512 hash as a 128-character hex string.</summary>
    string GetSha512Hash(int iterations, string? value, byte[]? salt);
}
