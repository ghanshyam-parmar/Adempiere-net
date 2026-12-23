using System.Security.Cryptography;

namespace Compiere.Util;

/// <summary>
/// Digest (hash) of a file.
/// Port of <c>org.compiere.util.DigestOfFile</c> (167 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Substitutions for the absent <c>java.security</c>/<c>org.apache.commons.codec</c> classes:
/// <list type="bullet">
/// <item><c>java.security.MessageDigest.getInstance(mode, "SUN")</c> → <see cref="CreateDigestAgent"/>: the JCA
/// algorithm names are mapped to <see cref="MD5.Create()"/>/<see cref="SHA1.Create()"/>/… (JCA names are
/// case-insensitive, so the name is upper-cased first). The provider argument <c>"SUN"</c> is dropped — the .NET
/// runtime supplies its own implementation — and an unsupported name becomes <see cref="ArgumentException"/> where Java
/// throws <c>NoSuchAlgorithmException</c>.</item>
/// <item><c>digestAgent.reset()</c> → <see cref="HashAlgorithm.Initialize"/>; <c>update(byte[],int,int)</c> →
/// <see cref="HashAlgorithm.TransformBlock(byte[],int,int,byte[],int)"/>; <c>digest()</c> →
/// <see cref="HashAlgorithm.TransformFinalBlock(byte[],int,int)"/>, whose return value is the hash (the same value Java's
/// <c>digest()</c> returns).</item>
/// <item><c>java.io.File</c> → <see cref="FileInfo"/>; <c>new FileInputStream(file)</c> →
/// <see cref="FileStream(string,FileMode,FileAccess)"/>; <c>BufferedInputStream</c> → <see cref="BufferedStream"/>.</item>
/// <item>Java's read loop tests <c>&gt;= 0</c> because <c>InputStream.read</c> returns <c>-1</c> at end of stream; .NET's
/// <see cref="Stream.Read(byte[],int,int)"/> returns 0 at end of stream, so the loop tests <c>&gt; 0</c>: the same
/// iterations, without Java's infinite loop on a zero-length read.</item>
/// <item><c>org.apache.commons.codec.binary.Base64</c> — <c>new Base64()</c> is the unchunked encoder — →
/// <see cref="Convert.ToBase64String(byte[])"/>. Java's <c>new String(bytes, "ASCII")</c> step is unnecessary because
/// base64 output is ASCII by construction.</item>
/// <item>The Java <c>synchronized</c> modifiers become a lock on a private monitor (Java synchronizes on the instance).
/// </item>
/// <item>Java's <c>throws Exception</c>/<c>catch (Exception)</c> have no checked counterpart: the instance methods
/// propagate unchecked and the static helpers keep Java's <c>try</c>/<c>catch</c> returning
/// <see langword="null"/> or <see langword="false"/>.</item>
/// <item><see cref="HashAlgorithm"/> is <see cref="IDisposable"/> but is not disposed: Java's <c>MessageDigest</c> has no
/// close operation and an instance lives as long as this object. It holds no unmanaged handle in the .NET
/// implementations used here.</item>
/// </list>
/// </para>
/// <para>
/// Omitted member:
/// <list type="bullet">
/// <item><c>main(String[] args)</c>: it prints the base64 MD5 of the files named on the command line and prints the stack
/// trace on failure — a manual smoke test, not a library member. <see cref="GetLocalMD5Hash"/> provides the same
/// computation.</item>
/// </list>
/// </para>
/// </remarks>
public class DigestOfFile
{
    /// <summary>Digest agent (Java: <c>MessageDigest</c>).</summary>
    private readonly HashAlgorithm digestAgent;

    /// <summary>Read buffer.</summary>
    private readonly byte[] buffer = new byte[4096];

    /// <summary>Monitor (Java: the <c>synchronized</c> methods synchronize on the instance).</summary>
    private readonly object m_lock = new();

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="mode">Digest mode (a <c>MessageDigest</c> algorithm name, e.g. <c>MD5</c>).</param>
    /// <remarks>Java: <c>MessageDigest.getInstance(mode, "SUN")</c>.</remarks>
    public DigestOfFile(string mode)
    {
        digestAgent = CreateDigestAgent(mode);
    }

    /// <summary>
    /// Hash the file.
    /// </summary>
    /// <param name="file">File to hash.</param>
    /// <returns>The hash.</returns>
    public byte[] DigestAsByteArray(FileInfo file)
    {
        lock (m_lock)
        {
            digestAgent.Initialize();
            //	Java: new FileInputStream(file) — a null argument throws, as FileStream does here.
            using var stream = new BufferedStream(
                new FileStream(file.FullName, FileMode.Open, FileAccess.Read));
            int bytesRead;
            while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                digestAgent.TransformBlock(buffer, 0, bytesRead, outputBuffer: null, outputOffset: 0);
            }

            return digestAgent.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        }
    }	//	digestAsByteArray

    /// <summary>
    /// Hash the byte array.
    /// </summary>
    /// <param name="input">Input to hash.</param>
    /// <returns>The hash.</returns>
    public byte[] DigestAsByteArray(byte[] input)
    {
        lock (m_lock)
        {
            digestAgent.Initialize();
            return digestAgent.ComputeHash(input);
        }
    }	//	digestAsByteArray

    /// <summary>
    /// Hash the file, base64 encoded.
    /// </summary>
    /// <param name="file">File to hash.</param>
    /// <returns>The hash (base64 encoded).</returns>
    public string DigestAsBase64(FileInfo file)
    {
        lock (m_lock)
        {
            var digest = DigestAsByteArray(file);
            return Convert.ToBase64String(digest);
        }
    }	//	digestAsBase64

    /// <summary>
    /// Hash the byte array, base64 encoded.
    /// </summary>
    /// <param name="input">Input to hash.</param>
    /// <returns>The hash (base64 encoded).</returns>
    public string DigestAsBase64(byte[] input)
    {
        lock (m_lock)
        {
            var digest = DigestAsByteArray(input);
            return Convert.ToBase64String(digest);
        }
    }	//	digestAsBase64

    /// <summary>
    /// Compare two files by their base64 MD5.
    /// </summary>
    /// <param name="file1">First file to compare.</param>
    /// <param name="file2">Second file to compare.</param>
    /// <returns>True if the files are identical, false otherwise.</returns>
    public static bool Md5LocalHashCompare(FileInfo file1, FileInfo file2)
    {
        //	compute Hash of existing and downloaded
        string hashFile1;
        string hashFile2;
        try
        {
            var md5DigestAgent = new DigestOfFile("MD5");
            hashFile1 = md5DigestAgent.DigestAsBase64(file1);
            hashFile2 = md5DigestAgent.DigestAsBase64(file2);
            return string.Equals(hashFile1, hashFile2, StringComparison.Ordinal);
        }
        catch (Exception)
        {
            return false;			//	if there is an error during comparison return files are difs
        }
    }

    /// <summary>
    /// Get the base64 MD5 of a file.
    /// </summary>
    /// <param name="file">File.</param>
    /// <returns>The md5 hash, or <see langword="null"/> if the file is not found or another error occurs.</returns>
    public static string? GetLocalMD5Hash(FileInfo file)
    {
        try
        {
            var md5DigestAgent = new DigestOfFile("MD5");
            var hash = md5DigestAgent.DigestAsBase64(file);
            return hash;
        }
        catch (Exception)
        {
            return null;			//	if there is an error during comparison return files are difs
        }
    }

    /// <summary>
    /// Get the base64 md5 hash from a byte array.
    /// </summary>
    /// <param name="input">Input.</param>
    /// <returns>The md5 hash string, or <see langword="null"/> on error.</returns>
    public static string? GetMD5Hash(byte[] input)
    {
        try
        {
            var md5DigestAgent = new DigestOfFile("MD5");
            var hash = md5DigestAgent.DigestAsBase64(input);
            return hash;
        }
        catch (Exception)
        {
            return null;			//	if there is an error during comparison return files are difs
        }
    }

    /// <summary>
    /// Java <c>MessageDigest.getInstance(mode, "SUN")</c>: the JCA algorithm names of the digests this class can use.
    /// </summary>
    /// <param name="mode">Algorithm name (case-insensitive, as in the JCA).</param>
    /// <returns>The digest implementation.</returns>
    private static HashAlgorithm CreateDigestAgent(string mode)
    {
        //	Java: MessageDigest.getInstance is case-insensitive for algorithm names.
        switch (mode.ToUpperInvariant())
        {
            case "MD5":
                return MD5.Create();
            case "SHA-1":
            case "SHA1":
                return SHA1.Create();
            case "SHA-256":
            case "SHA256":
                return SHA256.Create();
            case "SHA-384":
            case "SHA384":
                return SHA384.Create();
            case "SHA-512":
            case "SHA512":
                return SHA512.Create();
            default:
                throw new ArgumentException("Unsupported digest mode: " + mode, nameof(mode));
        }
    }	//	createDigestAgent
}
