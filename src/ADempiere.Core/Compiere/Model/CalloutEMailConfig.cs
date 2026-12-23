namespace Compiere.Model;

/// <summary>
/// E-Mail Configuration Callout — sets the default port from the protocol and the encryption type
/// (Java <c>org.adempiere.model.CalloutEMailConfig</c>, 76 Java lines; Java package <c>org.adempiere.model</c> →
/// C# namespace <see cref="Compiere.Model"/>, the namespace the port keeps every callout in).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the <c>port</c> method
/// named by the <c>AD_MailConfig.Protocol</c>/<c>EncryptionType</c> columns dispatches to <see cref="Port"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>(String) mTab.getValue("…")</c> → <c>mTab.GetValue("…") as string</c>: the Java cast
/// ClassCastExceptions on a non-string, the port keeps the Java null guard instead of failing.</description></item>
/// <item><description><c>protocol.equals(...)</c>/<c>encryptionType.equals(...)</c> → ordinal <c>==</c> comparisons
/// against the identical public constants of the ported <see cref="MEMailConfig"/>
/// (<c>PROTOCOL_SMTP</c>/<c>PROTOCOL_POP3</c>/<c>PROTOCOL_IMAP</c>, <c>ENCRYPTIONTYPE_None</c> and the
/// <c>DEFAULT_*_PORT</c> values). The Java <c>String.equals</c> on a non-null value has the same result as
/// <c>==</c>.</description></item>
/// <item><description><c>mTab.setValue("Port", port)</c> is kept unchanged; the Java <c>int</c> is boxed exactly as the
/// grid expects it. No Java member is omitted.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutEMailConfig : CalloutEngine
{
    /// <summary>
    /// Sets the default port from the selected protocol and encryption type (Java <c>port</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Port(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField, object? value)
    {
        //	Valid Value
        if (value is null)
        {
            return "";
        }
        //	Set Default
        var encryptionType = mTab.GetValue("EncryptionType") as string;
        var protocol = mTab.GetValue("Protocol") as string;
        //	Valid null
        if (encryptionType is null
            || protocol is null)
        {
            return "";
        }
        var port = 0;
        if (protocol == MEMailConfig.PROTOCOL_SMTP)
        {
            if (encryptionType == MEMailConfig.ENCRYPTIONTYPE_None)
            {
                port = MEMailConfig.DEFAULT_SMTP_PORT;
            }
            else
            {
                port = MEMailConfig.DEFAULT_SMTP_SSL_PORT;
            }
        }
        else if (protocol == MEMailConfig.PROTOCOL_POP3)
        {
            if (encryptionType == MEMailConfig.ENCRYPTIONTYPE_None)
            {
                port = MEMailConfig.DEFAULT_POP3_PORT;
            }
            else
            {
                port = MEMailConfig.DEFAULT_POP3_SSL_PORT;
            }
        }
        else if (protocol == MEMailConfig.PROTOCOL_IMAP)
        {
            if (encryptionType == MEMailConfig.ENCRYPTIONTYPE_None)
            {
                port = MEMailConfig.DEFAULT_IMAP_PORT;
            }
            else
            {
                port = MEMailConfig.DEFAULT_IMAP_SSL_PORT;
            }
        }
        //	Set Port
        mTab.SetValue("Port", port);
        return "";
    }
}
