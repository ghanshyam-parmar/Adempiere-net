namespace Adempiere.Util.Api;

/// <summary>
/// Business logic for message lookup and formatting.
/// Port of <c>org.adempiere.util.api.IMsgBL</c>.
/// </summary>
/// <remarks>
/// Java's <c>java.util.Properties ctx</c> parameter is mapped to <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/> to <see cref="object"/> for now; when the <c>Env</c>/context type is ported, this parameter
/// will switch to it.
/// </remarks>
public interface IMsgBL : ISingletonService
{
    /// <summary>Returns the translated message for <paramref name="language"/>.</summary>
    string? GetMsg(string? language, string? message, object?[]? parameters);

    /// <summary>Parses <c>@tag@</c> translations out of <paramref name="message"/>.</summary>
    string ParseTranslation(IDictionary<string, object?> ctx, string message);

    /// <summary>Formats <paramref name="message"/> with <paramref name="parameters"/>.</summary>
    string FormatMessage(string message, params object?[] parameters);
}
