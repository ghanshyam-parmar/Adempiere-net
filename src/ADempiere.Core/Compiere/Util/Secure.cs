using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Compiere.Util;

/// <summary>
/// Default security implementation: DES/ECB/PKCS5 encryption, MD5 digests and salted SHA-512 hashing.
/// Port of <c>org.compiere.util.Secure</c>.
/// </summary>
/// <remarks>
/// The cipher is byte-compatible with the Java implementation: DES in ECB mode with PKCS5 padding and the fixed key
/// <c>{100, 25, 28, -122, -26, 94, -3, -26}</c>. That matters because existing ADempiere databases hold values
/// encrypted by the Java code — the check suite asserts Java's own documented sample
/// (<c>"test"</c> → <c>af2309f390afed74</c>).
/// <para>
/// Deviation: <c>getDigest</c> uses UTF-8 where Java uses the platform default charset (Java 8 on Windows is
/// Cp1252). Results are identical for ASCII input, which is what ADempiere hashes.
/// </para>
/// </remarks>
public class Secure : SecureInterface
{
    /// <summary>Fixed DES key (Java: <c>new byte[] {100,25,28,-122,-26,94,-3,-26}</c>).</summary>
    private static readonly byte[] DesKey = [100, 25, 28, 134, 230, 94, 253, 230];

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Secure));

    /// <summary>Hash checksum number.</summary>
    public static int Hash(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        const long tableSize = 2147483647; // One less than max int.
        long hashValue = 0;

        foreach (var c in key)
        {
            hashValue = (37 * hashValue) + (c - 31);
        }

        hashValue %= tableSize;
        if (hashValue < 0)
        {
            hashValue += tableSize;
        }

        return (int)hashValue;
    }

    /// <summary>Converts bytes to a lowercase hex string.</summary>
    public static string ConvertToHexString(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        var buffer = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes)
        {
            var x = b < 0 ? b + 256 : b;
            var tmp = x.ToString("x", CultureInfo.InvariantCulture);
            if (tmp.Length == 1)
            {
                buffer.Append('0');
            }

            buffer.Append(tmp);
        }

        return buffer.ToString();
    }

    /// <summary>Converts a hex string to bytes, or <see langword="null"/> when it is not valid hex.</summary>
    public static byte[]? ConvertHexString(string? hexString)
    {
        if (string.IsNullOrEmpty(hexString))
        {
            return null;
        }

        var size = hexString!.Length / 2;
        var retValue = new byte[size];
        var inString = hexString.ToLowerInvariant();

        try
        {
            for (var i = 0; i < size; i++)
            {
                var index = i * 2;
                var ii = int.Parse(inString.Substring(index, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                retValue[i] = (byte)ii;
            }

            return retValue;
        }
        catch (Exception ex)
        {
            Log.Finest(hexString + " - " + ex.Message);
        }

        return null;
    }

    /// <inheritdoc />
    public string? Encrypt(string? value)
    {
        var clearText = value ?? "";

        try
        {
            using var des = DES.Create();
            des.Mode = CipherMode.ECB;
            des.Padding = PaddingMode.PKCS7;
            des.Key = DesKey;

            using var encryptor = des.CreateEncryptor();
            var encBytes = encryptor.TransformFinalBlock(Encoding.UTF8.GetBytes(clearText), 0, Encoding.UTF8.GetByteCount(clearText));
            return ConvertToHexString(encBytes);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Info, "Problem encrypting string", ex);
        }

        // Fallback.
        return SecureInterface.CLEARVALUE_START + value + SecureInterface.CLEARVALUE_END;
    }

    /// <inheritdoc />
    public string? Decrypt(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var isEncrypted = value!.StartsWith(SecureInterface.ENCRYPTEDVALUE_START, StringComparison.Ordinal)
                          && value.EndsWith(SecureInterface.ENCRYPTEDVALUE_END, StringComparison.Ordinal);
        if (isEncrypted)
        {
            value = value.Substring(
                SecureInterface.ENCRYPTEDVALUE_START.Length,
                value.Length - SecureInterface.ENCRYPTEDVALUE_START.Length - SecureInterface.ENCRYPTEDVALUE_END.Length);
        }

        // Needs to be a hex string.
        var data = ConvertHexString(value);
        //	A value shorter than one DES block cannot be a ciphertext: Java only ever stores encrypted values, but a
        //	hand-written or legacy properties file contains plain flags ("Y"/"N"); those must be returned as they are
        //	instead of failing the padding check and coming back as null (which the properties layer turns into "").
        if (data is null || data.Length < 8)
        {
            if (isEncrypted)
            {
                Log.Info("Failed");
                return null;
            }

            // Assume not encrypted.
            return value;
        }

        try
        {
            using var des = DES.Create();
            des.Mode = CipherMode.ECB;
            des.Padding = PaddingMode.PKCS7;
            des.Key = DesKey;

            using var decryptor = des.CreateDecryptor();
            var output = decryptor.TransformFinalBlock(data, 0, data.Length);
            return Encoding.UTF8.GetString(output);
        }
        catch (Exception ex)
        {
            Log.Info("Failed decrypting " + ex.Message);
        }

        return null;
    }

    /// <inheritdoc />
    public int? Encrypt(int? value) => value;

    /// <inheritdoc />
    public int? Decrypt(int? value) => value;

    /// <inheritdoc />
    public decimal? Encrypt(decimal? value) => value;

    /// <inheritdoc />
    public decimal? Decrypt(decimal? value) => value;

    /// <inheritdoc />
    public DateTime? Encrypt(DateTime? value) => value;

    /// <inheritdoc />
    public DateTime? Decrypt(DateTime? value) => value;

    /// <inheritdoc />
    public string GetDigest(string? value)
    {
        var input = Encoding.UTF8.GetBytes(value ?? "");
        return ConvertToHexString(MD5.HashData(input));
    }

    /// <inheritdoc />
    public string GetSha512Hash(int iterations, string? value, byte[]? salt)
    {
        using var digest = SHA512.Create();

        // Java: digest.update(salt) followed by digest.digest(value) — i.e. hash(salt || value).
        var salted = new byte[(salt?.Length ?? 0) + Encoding.UTF8.GetByteCount(value ?? "")];
        salt?.CopyTo(salted, 0);
        Encoding.UTF8.GetBytes(value ?? "").CopyTo(salted, salt?.Length ?? 0);

        var input = SHA512.HashData(salted);

        for (var i = 0; i < iterations; i++)
        {
            input = SHA512.HashData(input);
        }

        return ConvertToHexString(input);
    }

    /// <inheritdoc />
    public bool IsDigest(string? value)
    {
        if (value is null || value.Length != 32)
        {
            return false;
        }

        // Needs to be a hex string, so try to convert it.
        return ConvertHexString(value) is not null;
    }

    /// <inheritdoc />
    public override string ToString() => "Secure[DES/ECB/PKCS5Padding]";
}
