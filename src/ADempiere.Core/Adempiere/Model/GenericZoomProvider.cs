using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Util;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Generic provider of zoom targets. Contains pieces of <c>org.compiere.apps.AZoomAcross</c> methods
/// <c>getZoomTargets</c> and <c>addTarget</c>.
/// Line-for-line port of <c>org.adempiere.model.GenericZoomProvider</c> (164 Java lines); Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Interface</b>: Java <c>implements IZoomProvider</c> → the ported <see cref="IZoomProvider"/>. Its member is
/// typed <c>List&lt;object?&gt;</c> in that interface (documented gap: the interface was written before
/// <c>ZoomInfoFactory.ZoomInfo</c> existed); the elements this class adds are
/// <see cref="ZoomInfoFactory.ZoomInfo"/> instances. When <see cref="IZoomProvider"/> is re-typed, change the return
/// type here to <c>List&lt;ZoomInfoFactory.ZoomInfo&gt;</c> and the list's element type accordingly.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>CCache&lt;String, List&lt;ZoomMetaInfo&gt;&gt;</c> → the ported generic
/// <see cref="CCache{K,V}"/> with <see cref="string"/>/<see cref="List{T}"/> of <see cref="ZoomMetaInfo"/>; Java's
/// <c>cache.get/put</c> → <see cref="CCache{K,V}.Get"/>/<see cref="CCache{K,V}.Put"/>.</description></item>
/// <item><description><c>infoList.stream().forEach(lambda)</c> → <c>foreach</c>; the lambda body is unchanged.
/// <c>List</c> is Java's <c>ArrayList</c> → <see cref="List{T}"/>.</description></item>
/// <item><description><c>PreparedStatement</c>/<c>ResultSet</c> → <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/>
/// and <see cref="System.Data.Common.DbDataReader"/>; Java binds the <c>AD_Language</c> parameters positionally after
/// creating the statement, the port collects the same values in a list and passes them to the ported helper; Java's
/// 1-based <c>rs.getInt/getString</c> ordinals → 0-based <see cref="JdbcRead"/> calls; <c>DB.close(rs, pstmt)</c> →
/// <c>using</c> declarations.</description></item>
/// <item><description><c>POInfo.getPOInfo(po.getCtx(), targetTableName)</c> is not declared by the ported
/// <see cref="POInfo"/> (it has the AD_Table_ID overload only): the port resolves the table through
/// <see cref="MTable.GetTableID"/> and calls <see cref="POInfo.GetPOInfo(IDictionary{string,object?},int)"/>, which is how
/// Java's table-name overload resolves the table internally.</description></item>
/// <item><description><c>Env.parseVariable(...)</c> and <c>Env.parseContext(...)</c> are not declared by the ported
/// <see cref="Env"/> slice; the private helpers below are the behaviour-verbatim copies already used by the ported
/// <c>MStandardRequestType</c>/<c>MRelationType</c>/<c>MLookup</c>/<c>GridTab</c> (<c>ignoreUnparsable=false</c>, the
/// value Java passes at both call sites). <c>Env.getCtx()</c> → <see cref="Env.GetCtx()"/>,
/// <c>Env.isBaseLanguage(ctx, "AD_Window")</c> → <see cref="Env.IsBaseLanguage(IDictionary{string,object?},string?)"/>,
/// <c>Env.getAD_Language</c> → <see cref="Env.GetAD_Language"/>.</description></item>
/// <item><description><c>po.get_ID()</c>/<c>get_TableName()</c>/<c>get_Table_ID()</c>/<c>get_KeyColumns()</c>/
/// <c>get_TrxName()</c>/<c>getCtx()</c> → the ported <see cref="PO"/> members <see cref="PO.GetID"/>,
/// <see cref="PO.Get_TableName"/>, <see cref="PO.Get_Table_ID"/>, <see cref="PO.Get_KeyColumns"/>,
/// <see cref="PO.Get_TrxName"/>, <see cref="PO.GetCtx"/>.</description></item>
/// <item><description><c>MQuery.addRestriction(String)</c>/<c>setZoomTableName</c>/<c>setZoomColumnName</c>/
/// <c>setZoomValue</c>/<c>getWhereClause(false)</c>/<c>setRecordCount</c> → the ported
/// <see cref="MQuery.AddRestriction(string?)"/>, <see cref="MQuery.SetZoomTableName"/>,
/// <see cref="MQuery.SetZoomColumnName"/>, <see cref="MQuery.SetZoomValue"/>, <see cref="MQuery.GetWhereClause(bool)"/>,
/// <see cref="MQuery.SetRecordCount"/>.</description></item>
/// <item><description><c>MTab(Env.getCtx(), AD_Tab_ID, null)</c> → <see cref="MTab(IDictionary{string,object?},int,string?)"/>;
/// <c>tab.getWhereClause()</c>/<c>getAD_Window_ID()</c> → the generated <see cref="X_AD_Tab"/> properties (the ported
/// <see cref="MTab"/> adds no accessors for them). <c>DB.getSQLValue(null, sql)</c> → <see cref="DB.GetSQLValue"/>.
/// </description></item>
/// <item><description><c>SQLException</c> → <see cref="Exception"/> (C# has no checked exceptions);
/// <c>logger.log(Level.SEVERE, …)</c> → <see cref="CLogger.Log(LogLevel,string,Exception?)"/>; Java
/// <c>new AdempiereException(e)</c> → the cause-taking constructor of the ported <see cref="AdempiereException"/>.
/// <c>DB.prepareStatement</c> is created outside the Java <c>try</c>; the port keeps the statement and reader inside the
/// <c>try</c> so both are disposed, which is the equivalent of Java's <c>finally DB.close</c>.</description></item>
/// <item><description>Java's <c>evaluateQuery</c> parameter <c>Name</c> is passed but never read by the Java body; it is
/// kept for signature fidelity (documented, not read here either). <c>String</c> fields that Java may leave null
/// (<c>ZoomMetaInfo.getName()/getpOName()/getTargetTableName()</c>) are typed nullable.</description></item>
/// </list>
/// <para><b>Location</b>: staging folder <c>Compiere/Model/Staging</c> (compile-isolated); eventual home
/// <c>Adempiere/Model/GenericZoomProvider.cs</c> in namespace <see cref="Adempiere.Model"/>, next to
/// <see cref="IZoomProvider"/>.</para>
/// </remarks>
public class GenericZoomProvider : IZoomProvider
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(GenericZoomProvider));

    /// <summary>Cache Tables (Java <c>cache</c>, 5 minutes).</summary>
    private static readonly CCache<string, List<ZoomMetaInfo>> cache = new("ZoomMetaInfo", 40, 5);

    /// <summary>
    /// Retrieves the zoom targets of a persistent object (Java <c>retrieveZoomInfos</c>). See the type remarks for why
    /// the elements are typed <see cref="object"/>? (the ported <see cref="IZoomProvider"/> signature); they are
    /// <see cref="ZoomInfoFactory.ZoomInfo"/> values.
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <returns>The zoom targets.</returns>
    public List<object?> RetrieveZoomInfos(PO po)
    {
        var result = new List<object?>();
        var infoList = cache.Get(po.Get_TableName() ?? "");
        if (infoList is null)
        {
            infoList = LoadZoom(po.Get_TableName() ?? "");
        }

        //	get values
        foreach (var zoomInfoMetaData in infoList)
        {
            var query = EvaluateQuery(zoomInfoMetaData.GetTargetTableName(),
                zoomInfoMetaData.GetTabId(), zoomInfoMetaData.GetName(), po);
            result.Add(new ZoomInfoFactory.ZoomInfo(zoomInfoMetaData.GetWindowId(),
                query, zoomInfoMetaData.GetName()));
            if (zoomInfoMetaData.GetpOWindowId() != 0 && zoomInfoMetaData.GetpOTabId() != 0)
            {
                var querypo = EvaluateQuery(zoomInfoMetaData.GetTargetTableName(),
                    zoomInfoMetaData.GetpOTabId(), zoomInfoMetaData.GetpOName(), po);
                result.Add(new ZoomInfoFactory.ZoomInfo(zoomInfoMetaData.GetpOWindowId(),
                    querypo, zoomInfoMetaData.GetpOName()));
            }
        }

        //	Return Info
        return result;
    }

    /// <summary>Load from Meta-Data (Java <c>loadZoom</c>).</summary>
    /// <param name="tableName">Table name.</param>
    /// <returns>The zoom metadata of the table (also stored in the cache).</returns>
    private List<ZoomMetaInfo> LoadZoom(string tableName)
    {
        var sql = "SELECT DISTINCT ws.AD_Window_ID, ws.Name, wp.AD_Window_ID, wp.Name, t.TableName, tts.AD_Tab_ID, ttp.AD_Tab_ID "
                  + "FROM AD_Table t ";
        var baseLanguage = Env.IsBaseLanguage(Env.GetCtx(), "AD_Window");
        if (baseLanguage)
        {
            sql += "INNER JOIN AD_Window ws ON (t.AD_Window_ID=ws.AD_Window_ID)"
                   + " LEFT OUTER JOIN AD_Window wp ON (t.PO_Window_ID=wp.AD_Window_ID) ";
        }
        else
        {
            sql += "INNER JOIN AD_Window_Trl ws ON (t.AD_Window_ID=ws.AD_Window_ID AND ws.AD_Language=?)"
                   + " LEFT OUTER JOIN AD_Window_Trl wp ON (t.PO_Window_ID=wp.AD_Window_ID AND wp.AD_Language=?) ";
        }

        // WARNING - HardCoded: first tab must have SeqNo = 10
        sql += "JOIN AD_Tab tts ON (tts.AD_Window_ID=ws.AD_Window_ID AND tts.AD_Table_ID=t.AD_Table_ID)" // first tab so
               + " LEFT OUTER JOIN AD_Tab ttp ON (ttp.AD_Window_ID=wp.AD_Window_ID AND ttp.AD_Table_ID=t.AD_Table_ID)" // first tab po
               + " WHERE t.TableName NOT LIKE 'I%'" // No Import
               + " AND t.AD_Table_ID IN "
               + "(SELECT AD_Table_ID FROM AD_Column "
               + "WHERE ColumnName=? AND IsKey='N' AND IsParent='N' AND ColumnSQL IS NULL) " // #x
               + "ORDER BY 2";

        var parameters = new List<object?>();
        if (!baseLanguage)
        {
            parameters.Add(Env.GetAD_Language(Env.GetCtx()));
            parameters.Add(Env.GetAD_Language(Env.GetCtx()));
        }

        parameters.Add(tableName + "_ID");

        var zoomList = new List<ZoomMetaInfo>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, parameters, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var windowId = JdbcRead.GetInt(rs, 0);
                var name = JdbcRead.GetString(rs, 1);
                var pOWindowId = JdbcRead.GetInt(rs, 2);
                var pOName = JdbcRead.GetString(rs, 3);
                var targetTableName = JdbcRead.GetString(rs, 4);
                var tabId = JdbcRead.GetInt(rs, 5);
                var pOTabId = JdbcRead.GetInt(rs, 6);
                zoomList.Add(new ZoomMetaInfo(windowId, pOWindowId, tabId, pOTabId, name, pOName, targetTableName));
            }

            //	Add to cache
            cache.Put(tableName, zoomList);
        }
        catch (Exception e)
        {
            logger.Log(LogLevel.Severe, sql, e);
            throw new AdempiereException(e);
        }

        //	Default
        return zoomList;
    }

    /// <summary>Evaluates the query of one zoom target (Java <c>evaluateQuery</c>).</summary>
    /// <param name="targetTableName">Target table name.</param>
    /// <param name="AD_Tab_ID">AD_Tab_ID of the target tab.</param>
    /// <param name="name">Unused in the Java source (kept for signature fidelity).</param>
    /// <param name="po">Persistent object.</param>
    /// <returns>The query.</returns>
    private static MQuery EvaluateQuery(string? targetTableName, int AD_Tab_ID, string? name, PO po)
    {
        var tab = new MTab(Env.GetCtx(), AD_Tab_ID, null);
        var query = new MQuery();

        var targetInfo = POInfo.GetPOInfo(po.GetCtx(), MTable.GetTableID(targetTableName));
        if (targetInfo.GetColumnIndex("Record_ID") > 0)
        {
            query.AddRestriction("Record_ID = " + po.GetID());
            if (targetInfo.GetColumnIndex(I_AD_Table.COLUMNNAME_AD_Table_ID) > 0)
            {
                query.AddRestriction(I_AD_Table.COLUMNNAME_AD_Table_ID + "=" + po.Get_Table_ID());
            }
        }
        else
        {
            query.AddRestriction(targetTableName + "." + po.Get_TableName() + "_ID=" + po.GetID());
        }

        if (tab.WhereClause is { Length: > 0 } whereClause)
        {
            whereClause = ParseVariable(whereClause, po, po.Get_TrxName(), true);
            if (whereClause.Contains('@'))
            {
                whereClause = ParseContext(po.GetCtx(), tab.AD_Window_ID, whereClause, false);
            }

            if (whereClause.Length > 0)
            {
                query.AddRestriction("(" + whereClause + ")");
            }
        }

        query.SetZoomTableName(targetTableName);
        query.SetZoomColumnName(po.Get_KeyColumns()[0]);
        query.SetZoomValue(po.GetID());

        var sql = "SELECT COUNT(*) FROM " + targetTableName + " WHERE "
                  + ParseVariable(query.GetWhereClause(false), po, null, false);
        var count = DB.GetSQLValue(null, sql);

        query.SetRecordCount(count);

        return query;
    }

    // ---------------------------------------------------------------- Env.parseVariable substitute

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseVariable(expression, po, trxName, keepUnparseable)</c>: the
    /// behaviour-verbatim copy already used by the ported <c>MStandardRequestType</c>. Delete it once
    /// <see cref="Env"/> gains <c>ParseVariable</c>.
    /// </summary>
    /// <param name="expression">Expression.</param>
    /// <param name="po">Persistent object.</param>
    /// <param name="trxName">Transaction.</param>
    /// <param name="keepUnparseable">Keep unparseable tokens.</param>
    /// <returns>The parsed expression.</returns>
    private static string ParseVariable(string? expression, PO? po, string? trxName, bool keepUnparseable)
    {
        if (expression is null || expression.Length == 0)
        {
            return "";
        }

        var inStr = expression;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..]; // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                logger.Log(LogLevel.Severe, "No second tag: " + inStr);
                return ""; //	no second tag
            }

            var token = inStr[..j];

            //format string
            var format = "";
            var f = token.IndexOf('<');
            if (f > 0 && token.EndsWith(">", StringComparison.Ordinal))
            {
                format = token[(f + 1)..^1];
                token = token[..f];
            }

            if (token.StartsWith('#') || token.StartsWith('$'))
            {
                //take from context
                var ctx = po is not null ? po.GetCtx() : Env.GetCtx();
                var v = Env.GetContext(ctx, token);
                if (v.Length > 0)
                {
                    outStr.Append(v);
                }
                else if (keepUnparseable)
                {
                    outStr.Append("@" + token + "@");
                }
            }
            else if (po is not null)
            {
                //take from po
                var v = po.Get_Value(token);
                if (v is not null)
                {
                    if (format.Length > 0)
                    {
                        if (v is int && token.EndsWith("_ID", StringComparison.Ordinal))
                        {
                            var tblIndex = format.IndexOf('.');
                            var table = tblIndex > 0 ? format[..tblIndex] : token[..^3];
                            var column = tblIndex > 0 ? format[(tblIndex + 1)..] : format;
                            outStr.Append(DB.GetSQLValueStringEx(trxName,
                                "select " + column + " from  " + table + " where " + table + "_id = ?", v));
                        }
                        else if (v is DateTime date)
                        {
                            outStr.Append(new SimpleDateFormat(format).Format(date));
                        }
                        else if (v is decimal or int or long or double or float)
                        {
                            var df = new DecimalFormat();
                            df.ApplyPattern(format);
                            outStr.Append(df.Format(Convert.ToDecimal(v, CultureInfo.InvariantCulture)));
                        }
                        else
                        {
                            outStr.Append(MessageFormatCompat.Format(format, v));
                        }
                    }
                    else
                    {
                        outStr.Append(v);
                    }
                }
                else if (keepUnparseable)
                {
                    outStr.Append("@" + token + "@");
                }
            }

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }

    // ---------------------------------------------------------------- Env.parseContext substitute

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c> with
    /// <c>ignoreUnparsable = false</c>: the same behaviour-verbatim copy already used by
    /// <c>MLookup</c>/<c>MLookupFactory</c>/<c>GridField</c>/<c>GridTab</c>/<c>MRelationType</c>. Delete it once
    /// <see cref="Env"/> gains <c>ParseContext</c>.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="value">Value.</param>
    /// <param name="onlyWindow">Only window context.</param>
    /// <returns>The parsed value.</returns>
    private static string ParseContext(IDictionary<string, object?> ctx, int windowNo, string? value, bool onlyWindow)
    {
        if (value is null || value.Length == 0)
        {
            return "";
        }

        // jobriant
        var instances = value.Length - value.Replace("@", "").Length;
        if (instances > 0 && instances % 2 != 0) // odd - could be an email address
        {
            return value;
        }

        var inStr = value;
        var outStr = new StringBuilder();

        var i = inStr.IndexOf('@');
        while (i != -1)
        {
            outStr.Append(inStr[..i]); // up to @
            inStr = inStr[(i + 1)..];  // from first @

            var j = inStr.IndexOf('@'); // next @
            if (j < 0)
            {
                logger.Severe("No second tag: " + inStr);
                return ""; // no second tag
            }

            var token = inStr[..j];

            var ctxInfo = Env.GetContext(ctx, windowNo, token, onlyWindow); // get context
            if (ctxInfo.Length == 0 && (token.StartsWith('#') || token.StartsWith('$')))
            {
                ctxInfo = Env.GetContext(ctx, token); // get global context
            }

            if (ctxInfo.Length == 0)
            {
                logger.Config("No Context Win=" + windowNo + " for: " + token);
                return ""; // token not found
            }

            outStr.Append(ctxInfo); // replace context with Context

            inStr = inStr[(j + 1)..]; // from second @
            i = inStr.IndexOf('@');
        }

        outStr.Append(inStr); // add the rest of the string

        return outStr.ToString();
    }
}
