using System.Text;

namespace Adempiere.Util.Api.Impl;

/// <summary>
/// Database-decoupled <see cref="IMsgBL"/> used by unit tests: it performs no translation, only formatting.
/// Port of <c>org.adempiere.util.api.impl.PlainMsgBL</c>.
/// </summary>
public class PlainMsgBL : IMsgBL
{
    /// <inheritdoc />
    /// <remarks>Mirrors the Java placeholder implementation (which is not meant for production messages).</remarks>
    public string? GetMsg(string? language, string? message, object?[]? parameters)
        => language + "_" + message + "_" + parameters;

    /// <inheritdoc />
    public string ParseTranslation(IDictionary<string, object?> ctx, string message) => message;

    /// <inheritdoc />
    public string FormatMessage(string message, params object?[] parameters)
    {
        if (parameters is { Length: > 0 })
        {
            try
            {
                return MessageFormatCompat.Format(message, parameters);
            }
            catch (Exception)
            {
                // Fallback format, as in the Java original.
                return new StringBuilder()
                    .Append(message)
                    .Append(" (")
                    .Append(string.Join(", ", parameters))
                    .Append(')')
                    .ToString();
            }
        }

        return message;
    }
}
