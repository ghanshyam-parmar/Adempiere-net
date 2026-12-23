using Adempiere.Spin.Model;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Class for handling the dynamic status bar info.
/// Port of <c>org.spin.util.ContextInfo</c> (106 Java lines); Java package <c>org.spin.util</c> →
/// C# namespace <see cref="Adempiere.Spin.Util"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>java.util.Map</c> → <see cref="Dictionary{TKey,TValue}"/>;
/// <c>Map.Entry</c> iteration → <see cref="KeyValuePair{TKey,TValue}"/> iteration;
/// <c>Level.WARNING</c> → <see cref="LogLevel.Warning"/>; <c>log.log</c> → <see cref="CLogger.Log(LogLevel,string)"/>;
/// <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>. The Java method-name typo
/// <c>getInfoForFiels</c> is kept (Pascal-cased) as <see cref="GetInfoForFiels"/>.</para>
/// <para><b>Nullability of the returned map</b>: Java declares <c>Map&lt;String, String&gt;</c> and stores the possibly
/// <c>null</c> result of <c>getContextInfoMessage</c> (the Java branch returns <c>null</c> when the message arguments are
/// absent). The port encodes that with <c>Dictionary&lt;string, string?&gt;</c>; the lookup helpers return
/// <see langword="null"/> exactly where Java returns <c>null</c>.</para>
/// <para>Generated model members used: <c>MADContextInfo.getFromTabId/getFromWindowId/getFromTableId/
/// getFromTabIdForField/getArguments</c> → <see cref="MADContextInfo.GetFromTabId"/>/
/// <see cref="MADContextInfo.GetFromWindowId"/>/<see cref="MADContextInfo.GetFromTableId"/>/
/// <see cref="MADContextInfo.GetFromTabIdForField"/>/<see cref="MADContextInfo.GetArguments"/>;
/// <c>getAD_Message_ID</c> → the generated <c>AD_Message_ID</c> column; <c>message.getValue()</c> → the generated
/// <c>Value</c> column; <see cref="Msg.GetMsg(string?,string?,object?[]?)"/> is the ported overload with arguments.</para>
/// </remarks>
public class ContextInfo
{
    /// <summary>Logger.</summary>
    protected static readonly CLogger log = CLogger.GetCLogger(typeof(ContextInfo));

    /// <summary>
    /// Get Context Info for Window.
    /// </summary>
    /// <param name="gridTab">Grid tab.</param>
    /// <returns>The context info message, or <see langword="null"/>.</returns>
    public static string? GetInfoForWindow(GridTab gridTab)
    {
        //	From Tab
        MADContextInfo? contextInfo = MADContextInfo.GetFromTabId(Env.GetCtx(), gridTab.GetAD_Tab_ID());
        //	From Window
        if (contextInfo is null)
        {
            contextInfo = MADContextInfo.GetFromWindowId(Env.GetCtx(), gridTab.GetAD_Window_ID());
        }
        //	From Table
        if (contextInfo is null)
        {
            contextInfo = MADContextInfo.GetFromTableId(Env.GetCtx(), gridTab.GetAD_Table_ID());
        }
        //	Return
        return GetContextInfoMessage(contextInfo, gridTab.GetWindowNo());
    }

    /// <summary>
    /// Get Info for fields.
    /// </summary>
    /// <param name="gridTab">Grid tab.</param>
    /// <returns>Map with name of field and context info, or <see langword="null"/>.</returns>
    public static Dictionary<string, string?>? GetInfoForFiels(GridTab gridTab)
    {
        Dictionary<string, MADContextInfo?>? contextInfoHash =
            MADContextInfo.GetFromTabIdForField(Env.GetCtx(), gridTab.GetAD_Tab_ID());
        Dictionary<string, string?>? values = null;
        if (contextInfoHash is not null
            && contextInfoHash.Count > 0)
        {
            values = new Dictionary<string, string?>();
            foreach (KeyValuePair<string, MADContextInfo?> entry in contextInfoHash)
            {
                values[entry.Key] = GetContextInfoMessage(entry.Value, gridTab.GetWindowNo());
            }
        }
        //	
        return values;
    }

    /// <summary>
    /// Get Context Info Message from Context Info model.
    /// </summary>
    /// <param name="contextInfo">Context info.</param>
    /// <param name="windowNo">Window number.</param>
    /// <returns>The message, <see langword="null"/> when the arguments are absent, or a blank when no context info.</returns>
    private static string? GetContextInfoMessage(MADContextInfo? contextInfo, int windowNo)
    {
        //	Validate Status Bar
        if (contextInfo is null)
        {
            return " ";
        }
        //	
        try
        {
            MMessage message = MMessage.Get(Env.GetCtx(), contextInfo.AD_Message_ID);
            if (message is not null)
            {
                //	Parse
                object?[]? arguments = contextInfo.GetArguments(windowNo);
                if (arguments is null)
                {
                    return null;
                }
                //	
                return Msg.GetMsg(Env.GetAD_Language(Env.GetCtx()), message.Value, arguments);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, e.Message);
        }
        //	
        return " ";
    }
}
