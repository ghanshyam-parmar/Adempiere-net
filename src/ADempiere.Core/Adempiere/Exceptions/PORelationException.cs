using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Exceptions;

/// <summary>
/// Exception raised when a persistent object cannot be used for advanced zoom/relation resolution.
/// Port of <c>org.adempiere.exceptions.PORelationException</c> (101 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>; the logger
/// becomes a static <see cref="CLogger"/> for this type; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para>The two <c>public final</c> fields keep their Java names so callers can read the AD_Message code and the
/// message parameters when they render the error themselves.</para>
/// </remarks>
public class PORelationException : AdempiereException
{
    /// <summary>Logger (Java static <c>logger</c>).</summary>
    private static readonly CLogger Logger = CLogger.GetCLogger(typeof(PORelationException));

    /// <summary>Message: the PO has more or less than one key column (params: po, number of key columns).</summary>
    public const string MSG_ERR_KEY_COLUMNS_2P = "MRelationType_Err_KeyColumns_2P";

    /// <summary>Message: neither the reference nor the table has AD_Window_ID (params: reference, table, isSOTrx).</summary>
    public const string MSG_ERR_WINDOW_3P = "MRelationType_Err_Window_3P";

    /// <summary>AD_Message code (Java <c>adMsg</c>).</summary>
    public readonly string? AdMsg;

    /// <summary>Message parameters (Java <c>msgParams</c>).</summary>
    public readonly object?[]? MsgParams;

    /// <summary>Creates the exception (Java private constructor).</summary>
    /// <param name="message">Message.</param>
    /// <param name="adMsg">AD_Message code.</param>
    /// <param name="msgParams">Message parameters.</param>
    public PORelationException(string? message, string? adMsg, params object?[]? msgParams)
        : base(message)
    {
        AdMsg = adMsg;
        MsgParams = msgParams;
    }

    /// <summary>
    /// Throws when the PO does not have exactly one key column (Java <c>throwWrongKeyColumnCount</c>).
    /// </summary>
    /// <param name="po">persistent object.</param>
    public static void ThrowWrongKeyColumnCount(PO po)
    {
        Logger.Fine("Invoked with po " + po);
        var msgParams = new object?[] { po.ToString(), po.Get_KeyColumns().Length };
        var msg = Msg.GetMsg(po.GetCtx(), MSG_ERR_KEY_COLUMNS_2P, msgParams);
        var builder = new System.Text.StringBuilder(msg);
        foreach (var keyColumn in po.Get_KeyColumns())
        {
            builder.Append('\n');
            builder.Append(keyColumn);
        }

        throw new PORelationException(builder.ToString(), MSG_ERR_KEY_COLUMNS_2P, msgParams);
    }

    /// <summary>
    /// Throws when neither the reference nor the table has AD_Window_ID (Java <c>throwMissingWindowId</c>).
    /// </summary>
    /// <param name="po">persistent object (context provider).</param>
    /// <param name="referenceName">reference name.</param>
    /// <param name="tableName">table name.</param>
    /// <param name="isSOTrx">whether the context is a sales transaction.</param>
    public static void ThrowMissingWindowId(PO po, string? referenceName, string? tableName, bool isSOTrx)
    {
        object?[] msgParams = { referenceName, tableName, isSOTrx ? "Y" : "N" };
        var msg = Msg.GetMsg(po.GetCtx(), MSG_ERR_WINDOW_3P, msgParams);
        throw new PORelationException(msg, MSG_ERR_WINDOW_3P, msgParams);
    }
}
