using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Spin.Model;

/// <summary>
/// Class for handle status bar.
/// Line-for-line port of <c>org.spin.model.MADContextInfo</c> (291 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Stage6</c>; the <c>Stage*</c> folders are excluded from
/// compilation, so this file is staged rather than built. Java package <c>org.spin.model</c> → C# namespace
/// <see cref="Adempiere.Spin.Model"/> (the namespace of the already-ported <c>MCBankMatcher</c> from the same Java
/// package, which also lives in <c>Stage6</c>).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>Properties ctx</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>; <c>PreparedStatement</c> → <see cref="SqlStatement"/> via
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>; <c>rs.next()</c> →
/// <c>rs.Read()</c>; <c>rs.getMetaData().getColumnCount()</c> → <see cref="System.Data.Common.DbDataReader.FieldCount"/>
/// (available before the first <c>Read</c>, like JDBC metadata); <c>rs.getObject(i)</c> keeps JDBC's 1-based index by
/// reading the 0-based <c>FieldCount</c> loop index (<c>column + 1</c> → <c>column</c>);
/// <c>DB.prepareStatement(sql, null)</c> → <see cref="DB.PrepareStatement(string,string?)"/> (named
/// <c>trxName: null</c>, Java's auto-commit statement); <c>DB.close(rs, pstmt)</c> → the two <c>using</c>
/// declarations; <c>Map</c> → <see cref="Dictionary{TKey,TValue}"/> with a nullable value because Java's
/// <c>HashMap</c> stores the nullable <c>getById</c> result; <c>CCache</c>/<c>CLogger</c> are the ported
/// <see cref="Compiere.Util"/> types; <c>Query.first()</c>/<c>.&lt;MField&gt;list()</c> →
/// <see cref="Query.First{T}"/>/<see cref="Query.List{T}"/>; <c>getSQLStatement()</c>/<c>getAD_ContextInfo_ID()</c>/
/// <c>getName()</c>/<c>getValue()</c>/<c>get_ID()</c> → the generated <see cref="X_AD_ContextInfo"/> properties
/// <c>SQLStatement</c>/<c>AD_ContextInfo_ID</c>/<c>Name</c>/<c>Value</c> and <see cref="PO.GetID"/>;
/// <c>Env.getAD_Client_ID</c> is not used by this class.</para>
/// <para><b>Substituted members</b>:</para>
/// <list type="bullet">
/// <item><description><c>Env.parseContext(ctx, windowNo, sql, false, false)</c> is not part of the ported
/// <see cref="Env"/> slice; the private <see cref="ParseContext"/> helper below is a behaviour-verbatim copy of
/// Java's overload with <c>ignoreUnparsable = false</c> (the only variant this class uses), built on the ported
/// <see cref="Env.GetContext"/> overloads - the same substitute used by <c>MLookup</c>/<c>MLookupFactory</c>.</description></item>
/// <item><description><c>field.getAD_Column().getColumnName()</c>: the ported <see cref="MField"/> has no
/// <c>getAD_Column()</c>, so the column is loaded the way <c>MField</c> itself loads it,
/// <see cref="MColumn.Get(IDictionary{string,object?},int)"/> with the generated <c>AD_Column_ID</c> property, and the
/// ported <see cref="MColumn.GetColumnName()"/> method is read (the ported <see cref="MColumn"/> is PO-based and has no
/// generated properties).</description></item>
/// <item><description><c>field.get_ValueAsInt("AD_ContextInfo_ID")</c> → the generated
/// <c>X_AD_Field.AD_ContextInfo_ID</c> property, the same value Java reads by column name.</description></item>
/// <item><description>JDBC numeric handling is reproduced branch by branch: <c>BigDecimal</c> → <see cref="decimal"/>
/// → <c>doubleValue()</c>; <c>Timestamp</c> → <see cref="DateTime"/> → epoch milliseconds (the
/// <see cref="DateTimeOffset.ToUnixTimeMilliseconds"/> substitution used elsewhere in the port);
/// <c>Integer</c>/<c>Long</c>/<c>Double</c>/<c>Float</c> (Java's remaining <c>Number</c> branches) → Java
/// <c>intValue()</c> truncation; the rest → <c>String.valueOf</c> as <see cref="object.ToString"/>.</description></item>
/// </list>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization). <c>SQLException</c> has no counterpart, so
/// the catch clauses catch <see cref="Exception"/> like the rest of the port.</para>
/// <para>Original Java documentation: class for handle status bar; <c>FR [ 1784 ]</c> and <c>BR [ 3489 ]</c>
/// (Window footer shows number of lines in null).</para>
/// </remarks>
public class MADContextInfo : X_AD_ContextInfo
{
    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(MADContextInfo));

    /// <summary>Loads a context info by ID.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="contextInfoId">Context info id.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADContextInfo(IDictionary<string, object?> ctx, int contextInfoId, string? trxName = null)
        : base(ctx, contextInfoId, trxName)
    {
    }

    /// <summary>Creates a context info from the current reader row.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Reader positioned on the record.</param>
    /// <param name="trxName">Transaction name.</param>
    public MADContextInfo(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader,
        string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Static Cache.</summary>
    private static readonly CCache<int, MADContextInfo> contextInfoCacheIds = new(Table_Name, 30);

    /// <summary>Static Cache.</summary>
    private static readonly CCache<string, MADContextInfo> contextInfoCacheFromIds = new(Table_Name, 30);

    /// <summary>Static Cache.</summary>
    private static readonly CCache<string, Dictionary<string, MADContextInfo?>> contextInfoCacheFielsIds
        = new(Table_Name, 30);

    /// <summary>
    /// Get/Load Status Bar [CACHED].
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="statusBarId">status bar id.</param>
    /// <returns>status bar or null.</returns>
    public static MADContextInfo? GetById(IDictionary<string, object?> ctx, int statusBarId)
    {
        if (statusBarId <= 0)
        {
            return null;
        }

        var contextInfo = contextInfoCacheIds.Get(statusBarId);
        if (contextInfo is not null && contextInfo.GetID() > 0)
        {
            return contextInfo;
        }

        contextInfo = new Query(ctx, Table_Name, COLUMNNAME_AD_ContextInfo_ID + "=?", null)
            .SetParameters(statusBarId)
            .First<MADContextInfo>();
        if (contextInfo is not null && contextInfo.GetID() > 0)
        {
            contextInfoCacheIds.Put(contextInfo.GetID(), contextInfo);
        }

        return contextInfo;
    }

    /// <summary>
    /// Get From Tab ID.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tabId">tab id.</param>
    /// <returns>context info, or null.</returns>
    public static MADContextInfo? GetFromTabId(IDictionary<string, object?> ctx, int tabId)
    {
        if (tabId <= 0)
        {
            return null;
        }

        var key = "Tab|" + tabId;
        var statusBar = contextInfoCacheFromIds.Get(key);
        if (statusBar is not null && statusBar.GetID() > 0)
        {
            return statusBar;
        }

        try
        {
            statusBar = new Query(ctx, Table_Name, "EXISTS(SELECT 1 FROM AD_Tab t "
                + "WHERE t.AD_Tab_ID = ? "
                + "AND t.AD_ContextInfo_ID = AD_ContextInfo.AD_ContextInfo_ID)", null)
                .SetParameters(tabId)
                .First<MADContextInfo>();
        }
        catch (Exception e)
        {
            log.Severe("getFromTabId: " + e.Message);
        }

        if (statusBar is not null && statusBar.GetID() > 0)
        {
            contextInfoCacheFromIds.Put(key, statusBar);
        }

        return statusBar;
    }

    /// <summary>
    /// Get From Table ID.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tableId">table id.</param>
    /// <returns>context info, or null.</returns>
    public static MADContextInfo? GetFromTableId(IDictionary<string, object?> ctx, int tableId)
    {
        if (tableId <= 0)
        {
            return null;
        }

        var key = "Table|" + tableId;
        var statusBar = contextInfoCacheFromIds.Get(key);
        if (statusBar is not null && statusBar.GetID() > 0)
        {
            return statusBar;
        }

        try
        {
            statusBar = new Query(ctx, Table_Name, "EXISTS(SELECT 1 FROM AD_Table t "
                + "WHERE t.AD_Table_ID = ? "
                + "AND t.AD_ContextInfo_ID = AD_ContextInfo.AD_ContextInfo_ID)", null)
                .SetParameters(tableId)
                .First<MADContextInfo>();
        }
        catch (Exception e)
        {
            log.Severe("getFromTableId: " + e.Message);
        }

        if (statusBar is not null && statusBar.GetID() > 0)
        {
            contextInfoCacheFromIds.Put(key, statusBar);
        }

        return statusBar;
    }

    /// <summary>
    /// Get From Window ID.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="windowId">window id.</param>
    /// <returns>context info, or null.</returns>
    public static MADContextInfo? GetFromWindowId(IDictionary<string, object?> ctx, int windowId)
    {
        if (windowId <= 0)
        {
            return null;
        }

        var key = "Window|" + windowId;
        var statusBar = contextInfoCacheFromIds.Get(key);
        if (statusBar is not null && statusBar.GetID() > 0)
        {
            return statusBar;
        }

        try
        {
            statusBar = new Query(ctx, Table_Name, "EXISTS(SELECT 1 FROM AD_Window w "
                + "WHERE w.AD_Window_ID = ? "
                + "AND w.AD_ContextInfo_ID = AD_ContextInfo.AD_ContextInfo_ID)", null)
                .SetParameters(windowId)
                .First<MADContextInfo>();
        }
        catch (Exception e)
        {
            log.Severe("getFromWindowId: " + e.Message);
        }

        if (statusBar is not null && statusBar.GetID() > 0)
        {
            contextInfoCacheFromIds.Put(key, statusBar);
        }

        return statusBar;
    }

    /// <summary>
    /// Get List of context info for tab.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="tabId">tab id.</param>
    /// <returns>map of column name to context info, or null.</returns>
    public static Dictionary<string, MADContextInfo?>? GetFromTabIdForField(IDictionary<string, object?> ctx,
        int tabId)
    {
        if (tabId <= 0)
        {
            return null;
        }

        var key = "TabField|" + tabId;
        var contextInfoHash = contextInfoCacheFielsIds.Get(key);
        if (contextInfoHash is not null && contextInfoHash.Count > 0)
        {
            return contextInfoHash;
        }

        //
        List<MField>? fieldList = null;
        //
        try
        {
            fieldList = new Query(ctx, I_AD_Field.Table_Name, "AD_Tab_ID = ? "
                + "AND AD_ContextInfo_ID IS NOT NULL", null)
                .SetParameters(tabId)
                .List<MField>();
        }
        catch (Exception e)
        {
            log.Severe("getFromTabIdForField: " + e.Message);
        }

        //	Clear
        if (fieldList is not null
            && fieldList.Count > 0)
        {
            contextInfoHash = new Dictionary<string, MADContextInfo?>();
            //	Get
            foreach (var field in fieldList)
            {
                var column = MColumn.Get(field.GetCtx(), field.AD_Column_ID);
                contextInfoHash[column.GetColumnName() ?? ""] = GetById(field.GetCtx(), field.AD_ContextInfo_ID);
            }

            if (contextInfoHash.Count > 0)
            {
                contextInfoCacheFielsIds.Put(key, contextInfoHash);
            }
        }

        //
        return contextInfoHash;
    }

    /// <summary>
    /// Get Arguments from Custom SQL with window no.
    /// </summary>
    /// <param name="windowNo">User for parse context.</param>
    /// <returns>arguments, or null.</returns>
    public object?[]? GetArguments(int windowNo)
    {
        var sql = SQLStatement;
        if (global::Compiere.Util.Util.IsEmpty(sql))
        {
            return null;
        }

        //	Parse It
        sql = ParseContext(GetCtx(), windowNo, sql, false);
        if (global::Compiere.Util.Util.IsEmpty(sql))
        {
            return null;
        }

        try
        {
            using var pstmt = DB.PrepareStatement(sql!, trxName: null);
            using var rs = pstmt.ExecuteReader();
            var columnQty = rs.FieldCount;
            var arguments = new object?[columnQty];
            if (rs.Read())
            {
                for (var column = 0; column < columnQty; column++)
                {
                    var value = rs.GetValue(column);
                    if (value is not decimal
                        && value is not double
                        && value is not float
                        && value is not int
                        && value is not long
                        && value is not string
                        && value is not DateTime)
                    {
                        continue;
                    }

                    //
                    if (value is decimal bigDecimal)
                    {
                        value = (double)bigDecimal;
                    }
                    else if (value is DateTime timestamp)
                    {
                        value = new DateTimeOffset(timestamp).ToUnixTimeMilliseconds();
                    }
                    else if (value is int intValue)
                    {
                        value = intValue;
                    }
                    else if (value is long longValue)
                    {
                        value = unchecked((int)longValue);
                    }
                    else if (value is double doubleValue)
                    {
                        value = (int)doubleValue;
                    }
                    else if (value is float floatValue)
                    {
                        value = (int)floatValue;
                    }
                    else
                    {
                        value = value?.ToString();
                    }

                    //	Set value
                    arguments[column] = value;
                }

                //	Return
                return arguments;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Warning, "\nSQL=" + sql, e);
        }

        return null;
    }

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        return "MADContextInfo [getAD_ContextInfo_ID()=" + AD_ContextInfo_ID + ", getName()=" + Name
            + ", getValue()=" + Value + "]";
    }

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c>: a
    /// behaviour-verbatim copy of Java's overload with <c>ignoreUnparsable = false</c> (the only variant this class
    /// uses), built on the ported <see cref="Env.GetContext"/> overloads. Delete it once <c>Env.ParseContext</c> is
    /// ported.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Number of the window (0 for the global context).</param>
    /// <param name="value">String to be parsed.</param>
    /// <param name="onlyWindow">When <see langword="true"/>, no defaults are used.</param>
    /// <returns>The parsed string, or <c>""</c> when a variable cannot be resolved.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        //jobriant
        var instances = value.Length - value.Replace("@", "", StringComparison.Ordinal).Length;
        if (instances > 0 && instances % 2 != 0)
        { //odd - could be an email address
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                log.Severe("No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                log.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; //	token not found (Java's ignoreUnparsable = false)
            }

            outStr.Append(ctxInfo); // replace context with Context
            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    } //	parseContext
}
