using System.Globalization;
using System.Text;
using Adempiere.Util;

namespace Compiere.Util;

/// <summary>
/// Reads all messages and stores them in a cache, keyed by language.
/// Port of <c>org.compiere.util.Msg</c>.
/// </summary>
/// <remarks>
/// The Java class is a singleton that lazily loads <c>AD_Message</c> (or <c>AD_Message_Trl</c>) into a
/// <c>CCache</c>. The port keeps the same structure, the same "fewer than 100 records means failure" guard, the same
/// separator handling and the same fallbacks.
/// <para>
/// Deviations, all forced by the runtime:
/// </para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>.</item>
/// <item><c>Class.forName(...).newInstance()</c> → <see cref="Assembly.GetType(string, bool)"/> plus
/// <see cref="Activator.CreateInstance(Type)"/>; a missing implementation still falls through to Java's
/// character-by-character fallback.</item>
/// <item><c>java.io.File.separator</c>/<c>pathSeparator</c> → <see cref="Path.DirectorySeparatorChar"/> and
/// <see cref="Path.PathSeparator"/>.</item>
/// </list>
/// </remarks>
public sealed class Msg
{
    /// <summary>Initial size of the message map.</summary>
    private const int MapSize = 1500;

    /// <summary>Separator between the message text and its optional tip.</summary>
    private static readonly string Separator = Env.NL + Env.NL;

    /// <summary>Message token used by <see cref="ParseTranslation"/>.</summary>
    private const char MsgToken = '@';

    private static Msg? s_msg;
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Msg));

    private readonly CCache<string, CCache<string, string>> languages = new("msg_lang", 2, 0);

    private Msg()
    {
    }

    /// <summary>Returns the singleton instance.</summary>
    private static Msg Get()
    {
        if (s_msg is null)
        {
            lock (typeof(Msg))
            {
                s_msg ??= new Msg();
            }
        }

        return s_msg;
    }

    /// <summary>Returns the language-specific message map, loading it on first use.</summary>
    private CCache<string, string>? GetMsgMap(string? adLanguage)
    {
        var language = adLanguage;
        if (string.IsNullOrEmpty(language))
        {
            language = Language.GetBaseAD_Language();
        }

        // Do we have the language?
        var retValue = languages.Get(language!);
        if (retValue is not null && retValue.Size() > 0)
        {
            return retValue;
        }

        // Load the language.
        retValue = InitMsg(language!);
        if (retValue is not null)
        {
            languages.Put(language!, retValue);
            return retValue;
        }

        return retValue;
    }

    /// <summary>Loads the message map for <paramref name="adLanguage"/> from the database.</summary>
    private static CCache<string, string>? InitMsg(string adLanguage)
    {
        var msg = new CCache<string, string>("AD_Message", MapSize, 0);

        if (!DB.IsConnected())
        {
            Log.Log(LogLevel.Severe, "No DB Connection");
            return null;
        }

        try
        {
            using var statement = Env.IsBaseLanguage(adLanguage, "AD_Language")
                ? DB.PrepareStatement("SELECT Value, MsgText, MsgTip FROM AD_Message")
                : DB.PrepareStatement(
                    "SELECT m.Value, t.MsgText, t.MsgTip "
                    + "FROM AD_Message_Trl t, AD_Message m "
                    + "WHERE m.AD_Message_ID=t.AD_Message_ID"
                    + " AND t.AD_Language=?",
                    new object?[] { adLanguage });

            using var rs = statement.ExecuteReader();

            // Get values.
            while (rs.Read())
            {
                var adMessage = rs.GetString(0);
                var msgText = new StringBuilder();
                msgText.Append(rs.GetString(1));
                var msgTip = rs.IsDBNull(2) ? null : rs.GetString(2);

                if (msgTip is not null)
                {
                    // Message tip on the next line, if it exists.
                    msgText.Append(' ').Append(Separator).Append(msgTip);
                }

                msg.Put(adMessage, msgText.ToString());
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "initMsg", ex);
            return null;
        }

        if (msg.Size() < 100)
        {
            Log.Log(LogLevel.Severe, $"Too few ({msg.Size()}) Records found for {adLanguage}");
            return null;
        }

        Log.Info($"Records={msg.Size()} - {adLanguage}");
        return msg;
    }

    /// <summary>Resets the message cache.</summary>
    public void Reset()
    {
        foreach (var cache in languages.Values())
        {
            cache.Reset();
        }

        languages.Clear();
    }

    /// <summary>
    /// Resets the singleton's message cache.
    /// </summary>
    /// <remarks>
    /// Additive helper: Java declares <c>reset()</c> on a singleton whose <c>get()</c> is private, so the method is
    /// unreachable there. The port exposes it statically so a host (or the check runner) can drop cached messages
    /// after the <c>AD_Message</c> table changes.
    /// </remarks>
    public static void ResetCache() => Get().Reset();

    /// <summary>Returns the loaded languages.</summary>
    public string[] GetLanguages()
    {
        var keys = languages.Keys();
        var retValue = new string[keys.Count];
        var index = 0;
        foreach (var key in keys)
        {
            retValue[index++] = key;
        }

        return retValue;
    }

    /// <summary>Returns whether <paramref name="language"/> is loaded.</summary>
    public bool IsLoaded(string? language)
        => language is not null && languages.ContainsKey(language);

    /// <summary>Looks up a term, honouring the hardcoded translations.</summary>
    private string? Lookup(string? adLanguage, string? text)
    {
        if (text is null)
        {
            return null;
        }

        if (string.IsNullOrEmpty(adLanguage))
        {
            return text;
        }

        // Hardcoded translations.
        if (text is "/" or "\\")
        {
            return Path.DirectorySeparatorChar.ToString();
        }

        if (text is ";" or ":")
        {
            return Path.PathSeparator.ToString();
        }

        if (text == "ADEMPIERE_HOME")
        {
            return Adempiere.GetAdempiereHome();
        }

        if (text is "bat" or "sh")
        {
            return OperatingSystem.IsWindows() ? "bat" : "sh";
        }

        if (text == "CopyRight")
        {
            return global::Compiere.Adempiere.COPYRIGHT;
        }

        var langMap = GetMsgMap(adLanguage);
        return langMap?.Get(text);
    }

    /// <summary>Returns the translated text for <paramref name="adMessage"/>.</summary>
    public static string GetMsg(string? adLanguage, string? adMessage)
    {
        if (string.IsNullOrEmpty(adMessage))
        {
            return "";
        }

        var language = adLanguage;
        if (string.IsNullOrEmpty(language))
        {
            language = Language.GetBaseAD_Language();
        }

        var retStr = Get().Lookup(language, adMessage);

        if (string.IsNullOrEmpty(retStr))
        {
            Log.Warning("NOT found: " + adMessage);
            return adMessage;
        }

        return retStr!;
    }

    /// <summary>Returns the translated text for <paramref name="adMessage"/> using the context language.</summary>
    public static string GetMsg(IDictionary<string, object?> ctx, string? adMessage)
        => GetMsg(Env.GetAD_Language(ctx), adMessage);

    /// <summary>Returns the translated text for <paramref name="adMessage"/> in <paramref name="language"/>.</summary>
    public static string GetMsg(Language language, string? adMessage)
        => GetMsg(language?.GetAD_Language(), adMessage);

    /// <summary>
    /// Returns only the text or only the tip of <paramref name="adMessage"/>.
    /// </summary>
    public static string GetMsg(string? adLanguage, string? adMessage, bool getText)
    {
        var retStr = GetMsg(adLanguage, adMessage);
        var pos = retStr.IndexOf(Separator, StringComparison.Ordinal);

        // No tip.
        if (pos == -1)
        {
            return getText ? retStr : "";
        }

        // With tip.
        return getText
            ? retStr[..pos]
            : retStr[(pos + Separator.Length)..];
    }

    /// <summary>Returns only the text or only the tip, using the context language.</summary>
    public static string GetMsg(IDictionary<string, object?> ctx, string? adMessage, bool getText)
        => GetMsg(Env.GetAD_Language(ctx), adMessage, getText);

    /// <summary>Returns only the text or only the tip, using <paramref name="language"/>.</summary>
    public static string GetMsg(Language language, string? adMessage, bool getText)
        => GetMsg(language?.GetAD_Language(), adMessage, getText);

    /// <summary>Returns the translated, formatted text.</summary>
    public static string GetMsg(IDictionary<string, object?> ctx, string? adMessage, object?[]? args)
        => GetMsg(Env.GetAD_Language(ctx), adMessage, args);

    /// <summary>Returns the translated, formatted text.</summary>
    public static string GetMsg(Language language, string? adMessage, object?[]? args)
        => GetMsg(language?.GetAD_Language(), adMessage, args);

    /// <summary>Returns the translated, formatted text.</summary>
    public static string GetMsg(string? adLanguage, string? adMessage, object?[]? args)
    {
        var msg = GetMsg(adLanguage, adMessage);
        var retStr = msg;

        try
        {
            retStr = MessageFormatCompat.Format(msg, args ?? []);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, msg, ex);
        }

        return retStr;
    }

    /// <summary>Returns <paramref name="amount"/> in words for <paramref name="language"/>.</summary>
    public static string? GetAmtInWords(Language? language, string? amount)
    {
        if (amount is null || language is null)
        {
            return amount;
        }

        // Try to find the class.
        var className = "Compiere.Util.AmtInWords_" + language.GetLanguageCode().ToUpperInvariant();
        try
        {
            var type = typeof(Msg).Assembly.GetType(className, throwOnError: false);
            if (type is not null && Activator.CreateInstance(type) is AmtInWords aiw)
            {
                return aiw.GetAmtInWords(amount);
            }

            Log.Log(LogLevel.Finer, "Class not found: " + className);
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, className, ex);
        }

        // Fallback.
        var sb = new StringBuilder();
        var pos = amount.LastIndexOf('.');
        var pos2 = amount.LastIndexOf(',');
        if (pos2 > pos)
        {
            pos = pos2;
        }

        for (var i = 0; i < amount.Length; i++)
        {
            if (pos == i)
            {
                var cents = amount[(i + 1)..];
                sb.Append(' ').Append(cents).Append("/100");
                break;
            }

            var c = amount[i];
            if (c is ',' or '.')
            {
                continue;
            }

            if (sb.Length > 0)
            {
                sb.Append('*');
            }

            sb.Append(GetMsg(language, c.ToString()));
        }

        return sb.ToString();
    }

    /// <summary>Returns the translated element name for a column.</summary>
    public static string GetElement(string? adLanguage, string? columnName, bool isSOTrx)
    {
        if (string.IsNullOrEmpty(columnName))
        {
            return "";
        }

        var language = adLanguage;
        if (string.IsNullOrEmpty(language))
        {
            language = Language.GetBaseAD_Language();
        }

        // Check AD_Element.
        var retStr = "";
        try
        {
            var isBase = Env.IsBaseLanguage(language, "AD_Element");
            using var statement = isBase
                ? DB.PrepareStatement("SELECT Name, PO_Name FROM AD_Element WHERE UPPER(ColumnName)=?", new object?[] { columnName.ToUpperInvariant() })
                : DB.PrepareStatement(
                    "SELECT t.Name, t.PO_Name FROM AD_Element_Trl t, AD_Element e "
                    + "WHERE t.AD_Element_ID=e.AD_Element_ID AND UPPER(e.ColumnName)=? "
                    + "AND t.AD_Language=?",
                    new object?[] { columnName.ToUpperInvariant(), language });

            using var rs = statement.ExecuteReader();
            if (rs.Read())
            {
                retStr = rs.GetString(0);
                if (!isSOTrx)
                {
                    var temp = rs.IsDBNull(1) ? null : rs.GetString(1);
                    if (!string.IsNullOrEmpty(temp))
                    {
                        retStr = temp!;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "getElement", ex);
            return "";
        }

        return retStr?.Trim() ?? "";
    }

    /// <summary>Returns the translated element name, using sales terminology.</summary>
    public static string GetElement(IDictionary<string, object?> ctx, string? columnName)
        => GetElement(Env.GetAD_Language(ctx), columnName, true);

    /// <summary>Returns the translated element name.</summary>
    public static string GetElement(IDictionary<string, object?> ctx, string? columnName, bool isSOTrx)
        => GetElement(Env.GetAD_Language(ctx), columnName, isSOTrx);

    /// <summary>Translates <paramref name="text"/> through AD_Message, then AD_Element.</summary>
    public static string Translate(string? adLanguage, bool isSOTrx, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "";
        }

        var language = adLanguage;
        if (string.IsNullOrEmpty(language))
        {
            language = Language.GetBaseAD_Language();
        }

        // Check AD_Message.
        var retStr = Get().Lookup(language, text);
        if (retStr is not null)
        {
            return retStr;
        }

        // Check AD_Element.
        retStr = GetElement(language, text, isSOTrx);
        if (retStr != "")
        {
            return retStr.Trim();
        }

        // Nothing found.
        if (!text!.StartsWith('*'))
        {
            Log.Warning("NOT found: " + text);
        }

        return text;
    }

    /// <summary>Translates <paramref name="text"/> using sales-order terminology.</summary>
    public static string Translate(string? adLanguage, string? text)
        => Translate(adLanguage, true, text);

    /// <summary>Translates <paramref name="text"/> using the context.</summary>
    public static string Translate(IDictionary<string, object?> ctx, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? "";
        }

        if (ctx.TryGetValue(text!, out var cached) && cached?.ToString() is { Length: > 0 } s)
        {
            return s;
        }

        return Translate(Env.GetAD_Language(ctx), Env.IsSOTrx(ctx), text);
    }

    /// <summary>Translates <paramref name="text"/> for <paramref name="language"/>.</summary>
    public static string Translate(Language language, string? text)
        => Translate(language?.GetAD_Language(), false, text);

    /// <summary>Replaces every <c>@token@</c> in <paramref name="text"/> with its translation.</summary>
    public static string ParseTranslation(IDictionary<string, object?> ctx, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? "";
        }

        var inStr = text!;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf(MsgToken, StringComparison.Ordinal);
        while (i != -1)
        {
            outStr.Append(inStr[..i]);            // Up to the token.
            inStr = inStr[(i + 1)..];             // From the first token.

            var j = inStr.IndexOf(MsgToken, StringComparison.Ordinal); // Next token.
            if (j < 0)                             // No second tag.
            {
                inStr = MsgToken + inStr;
                break;
            }

            var msgKey = inStr[..j];
            outStr.Append(Translate(ctx, msgKey));  // Replace context.

            inStr = inStr[(j + 1)..];              // From the second token.
            i = inStr.IndexOf(MsgToken, StringComparison.Ordinal);
        }

        outStr.Append(inStr);                      // Add the remainder.
        return outStr.ToString();
    }

    /// <summary>Wraps a message value so it can be parsed for translation.</summary>
    public static string WrapMsg(string messageValue)
        => MsgToken + messageValue + MsgToken;
}
