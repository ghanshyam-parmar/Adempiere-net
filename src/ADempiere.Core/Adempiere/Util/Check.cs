using Adempiere.Util.Api;

namespace Adempiere.Util;

/// <summary>
/// Assumption and argument validation helpers.
/// Port of <c>org.adempiere.util.Check</c>.
/// </summary>
/// <remarks>
/// Deviations from the Java original: <c>Class&lt;? extends RuntimeException&gt;</c> becomes <see cref="Type"/>;
/// the default exception class is <see cref="SystemException"/> (the CLR has no <c>RuntimeException</c>) and can be
/// replaced with <see cref="SetDefaultExClass(Type)"/> or <see cref="SetDefaultExClass{TException}"/>.
/// Message formatting is delegated to the registered <see cref="IMsgBL"/>, with a local
/// <see cref="MessageFormatCompat"/> fallback when no message service is registered yet.
/// </remarks>
public static class Check
{
    private static Type defaultExClass = typeof(SystemException);

    /// <summary>
    /// Sets the exception class thrown by this class' methods. ADempiere calls this on startup with
    /// <c>org.adempiere.exceptions.AdempiereException</c>.
    /// </summary>
    public static void SetDefaultExClass(Type clazz)
    {
        ArgumentNullException.ThrowIfNull(clazz);
        if (!typeof(Exception).IsAssignableFrom(clazz))
        {
            throw new ArgumentException($"{clazz} is not an exception type", nameof(clazz));
        }

        defaultExClass = clazz;
    }

    /// <summary>Generic overload of <see cref="SetDefaultExClass(Type)"/>.</summary>
    public static void SetDefaultExClass<TException>()
        where TException : Exception
        => defaultExClass = typeof(TException);

    /// <summary>Throws the configured exception when <paramref name="cond"/> is <see langword="false"/>.</summary>
    public static void Assume(bool cond, string errMsg, params object?[] parameters)
    {
        if (!cond)
        {
            throw MkEx(defaultExClass, "Assumption failure: " + FormatMessage(errMsg, parameters));
        }
    }

    /// <summary>Assumes that <paramref name="value"/> is not <see langword="null"/>.</summary>
    public static void AssumeNotNull(object? value, string assumptionMessage, params object?[] parameters)
        => Assume(value is not null, assumptionMessage, parameters);

    /// <summary>Assumes that <paramref name="value"/> is <see langword="null"/>.</summary>
    public static void AssumeNull(object? value, string assumptionMessage, params object?[] parameters)
        => Assume(value is null, assumptionMessage, parameters);

    /// <summary>
    /// Like <see cref="Assume"/>, but the message is formulated as an error rather than as the violated assumption.
    /// </summary>
    public static void ErrorUnless(bool cond, string errMsg, params object?[] parameters)
    {
        if (!cond)
        {
            throw MkEx(defaultExClass, "Error: " + FormatMessage(errMsg, parameters));
        }
    }

    /// <summary>
    /// Like <see cref="ErrorUnless"/>, but the error is thrown when <paramref name="cond"/> is
    /// <see langword="true"/>.
    /// </summary>
    public static void ErrorIf(bool cond, string errMsg, params object?[] parameters)
    {
        if (cond)
        {
            throw MkEx(defaultExClass, "Error: " + FormatMessage(errMsg, parameters));
        }
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="str"/> is <see langword="null"/> or empty.</summary>
    public static bool IsEmpty(string? str) => IsEmpty(str, trimWhitespaces: false);

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="str"/> is <see langword="null"/> or empty,
    /// optionally treating whitespace-only strings as empty.
    /// </summary>
    public static bool IsEmpty(string? str, bool trimWhitespaces)
    {
        if (str is null)
        {
            return true;
        }

        return trimWhitespaces ? str.Trim().Length == 0 : str.Length == 0;
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="value"/> is <see langword="null"/> or zero.</summary>
    public static bool IsEmpty(decimal? value) => value is null || value.Value == 0m;

    /// <summary>Returns <see langword="true"/> when <paramref name="array"/> is <see langword="null"/> or empty.</summary>
    public static bool IsEmpty<T>(T[]? array) => array is null || array.Length == 0;

    private static Exception MkEx(Type exClass, string message)
    {
        try
        {
            if (Activator.CreateInstance(exClass, message) is Exception exception)
            {
                return exception;
            }
        }
        catch (Exception e)
        {
            throw new InvalidOperationException(
                $"Failure throwing exception with class '{exClass}' and message '{message}'", e);
        }

        throw new InvalidOperationException(
            $"Failure throwing exception with class '{exClass}' and message '{message}'");
    }

    private static string FormatMessage(string message, object?[] parameters)
    {
        var msgBL = Services.Get<IMsgBL>();
        if (msgBL is not null)
        {
            return msgBL.FormatMessage(message, parameters ?? []);
        }

        // Bootstrap fallback: no message service registered (yet).
        return parameters is { Length: > 0 }
            ? MessageFormatCompat.Format(message, parameters)
            : message;
    }
}
