using System.Globalization;

namespace Compiere.Util;

/// <summary>
/// Static facade over the configured <see cref="SecureInterface"/> implementation.
/// Port of <c>org.compiere.util.SecureEngine</c>.
/// </summary>
/// <remarks>
/// Java calls <c>System.exit(10)</c> when the implementation cannot be created or fails its self-test. A library
/// must not terminate the host process, so the port throws <see cref="InvalidOperationException"/> instead; that is
/// the only behavioural difference.
/// <para>
/// The self-test string and the overall flow (lazy init, quote handling, clear-value marker) match the Java code.
/// </para>
/// </remarks>
public sealed class SecureEngine
{
    /// <summary>Test string used to validate the implementation.</summary>
    private const string TestString = "This is a 0123456789 .,; -= Test!";

    private static SecureEngine? s_engine;

    private readonly SecureInterface implementation;

    private SecureEngine(string? className)
    {
        var realClass = className;
        if (string.IsNullOrEmpty(realClass))
        {
            realClass = SecureInterface.ADEMPIERE_SECURE_DEFAULT;
        }

        Exception? cause = null;
        SecureInterface? created = null;
        try
        {
            var type = typeof(SecureEngine).Assembly.GetType(realClass!, throwOnError: false)
                       ?? Type.GetType(realClass!, throwOnError: false);
            if (type is not null)
            {
                created = Activator.CreateInstance(type) as SecureInterface;
            }
        }
        catch (Exception ex)
        {
            cause = ex;
        }

        if (created is null)
        {
            throw new InvalidOperationException(
                $"Could not initialize: {realClass} - {cause?.Message}\nCheck start script parameter ADEMPIERE_SECURE");
        }

        implementation = created;

        // See if it works.
        var testE = implementation.Encrypt(TestString) ?? "";
        var testC = implementation.Decrypt(testE);
        if (!string.Equals(testC, TestString, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{realClass}: {TestString}->{testE}->{testC}");
        }

        CLogger.GetCLogger(typeof(SecureEngine)).Config($"{realClass} initialized - {implementation}");
    }

    /// <summary>Initializes the engine from the context's <c>ADEMPIERE_SECURE</c> entry.</summary>
    public static void Init(IDictionary<string, object?>? ctx)
    {
        if (s_engine is null)
        {
            var className = ctx is not null && ctx.TryGetValue(SecureInterface.ADEMPIERE_SECURE, out var value)
                ? value?.ToString()
                : null;
            s_engine = new SecureEngine(className);
        }
    }

    /// <summary>Initializes the engine with <paramref name="className"/>.</summary>
    public static void Init(string? className)
    {
        if (s_engine is null)
        {
            s_engine = new SecureEngine(className);
        }
        else if (className is not null && className != GetClassName())
        {
            throw new InvalidOperationException(
                "Requested Security class = " + className
                + " is not the same as the active class = " + GetClassName()
                + "\nMake sure to set the security class in the start script");
        }
    }

    /// <summary>Returns the implementation's class name, or <see langword="null"/> before initialization.</summary>
    public static string? GetClassName() => s_engine?.implementation.GetType().FullName;

    /// <summary>Returns the salted SHA-512 hash for <paramref name="value"/>.</summary>
    public static string GetSHA512Hash(int iterations, string? value, byte[]? salt)
    {
        if (s_engine is null)
        {
            Init(Env.GetCtx());
        }

        return s_engine!.implementation.GetSha512Hash(iterations, value, salt);
    }

    /// <summary>Returns the MD5 digest of <paramref name="value"/>.</summary>
    public static string GetDigest(string? value)
    {
        if (s_engine is null)
        {
            Init(Env.GetCtx());
        }

        return s_engine!.implementation.GetDigest(value);
    }

    /// <summary>Returns whether <paramref name="value"/> is a valid digest.</summary>
    public static bool IsDigest(string? value)
    {
        if (s_engine is null)
        {
            Init(Env.GetCtx());
        }

        return s_engine!.implementation.IsDigest(value);
    }

    /// <summary>Encrypts <paramref name="value"/>, preserving surrounding single quotes.</summary>
    public static string? Encrypt(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        if (s_engine is null)
        {
            Init(Env.GetCtx());
        }

        var inQuotes = value!.StartsWith('\'') && value.EndsWith('\'');
        if (inQuotes)
        {
            value = value.Substring(1, value.Length - 2);
        }

        var retValue = s_engine!.implementation.Encrypt(value);
        return inQuotes ? "'" + retValue + "'" : retValue;
    }

    /// <summary>Decrypts <paramref name="value"/>, preserving surrounding single quotes.</summary>
    public static string? Decrypt(string? value)
    {
        if (value is null)
        {
            return null;
        }

        if (s_engine is null)
        {
            Init(Env.GetCtx());
        }

        var inQuotes = value.StartsWith('\'') && value.EndsWith('\'');
        if (inQuotes)
        {
            value = value.Substring(1, value.Length - 2);
        }

        string? retValue;
        if (value.StartsWith(SecureInterface.CLEARVALUE_START, StringComparison.Ordinal)
            && value.EndsWith(SecureInterface.CLEARVALUE_END, StringComparison.Ordinal))
        {
            retValue = value.Substring(
                SecureInterface.CLEARVALUE_START.Length,
                value.Length - SecureInterface.CLEARVALUE_START.Length - SecureInterface.CLEARVALUE_END.Length);
        }
        else
        {
            retValue = s_engine!.implementation.Decrypt(value);
        }

        return inQuotes ? "'" + retValue + "'" : retValue;
    }

    /// <summary>Encrypts <paramref name="value"/> when it is a string.</summary>
    public static object? Encrypt(object? value) => value is string s ? Encrypt(s) : value;

    /// <summary>Decrypts <paramref name="value"/> when it is a string.</summary>
    public static object? Decrypt(object? value) => value is string s ? Decrypt(s) : value;
}
