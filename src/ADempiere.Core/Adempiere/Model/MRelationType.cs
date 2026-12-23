using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Model.Lookup;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Formal definition for a set of data record pairs (Advanced Zoom and RelationTypes).
/// Port of <c>org.adempiere.model.MRelationType</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>PreparedStatement</c>/<c>ResultSet</c> →
/// <see cref="DB.PrepareStatement(string,IReadOnlyList{object?}?,string?,int)"/> and
/// <see cref="System.Data.Common.DbDataReader"/>; <c>DB.close</c> → <c>using</c>.</item>
/// <item><b>Gap: <c>org.adempiere.exceptions.PORelationException</c> is not ported.</b> Its two static factories
/// (<c>throwWrongKeyColumnCount</c>, <c>throwMissingWindowId</c>) build their text from the AD messages
/// <c>MRelationType_Err_KeyColumns_2P</c> / <c>MRelationType_Err_Window_3P</c>; they are reproduced below with
/// <see cref="Msg.GetMsg(IDictionary{string,object?},string?,object?[]?)"/> and thrown as
/// <see cref="AdempiereException"/> (the Java exception's ancestor). The <c>adMsg</c>/<c>msgParams</c> fields of
/// <c>PORelationException</c> have no consumer here and are not reproduced.</item>
/// <item><b>Gap: <c>org.adempiere.model.IZoomProvider</c> and <c>ZoomInfoFactory.ZoomInfo</c> are not ported</b> (they live
/// in the same Java package). <see cref="MRelationType"/> therefore does not implement <c>IZoomProvider</c> and the three
/// <c>retrieveZoomInfos</c> members are omitted together with the private <c>evaluateQuery</c> helper they are the only
/// callers of. Everything they need is available: when those two types are ported, re-add
/// <c>retrieveZoomInfos(PO)</c> (it is the only <c>IZoomProvider</c> member) and the static overload, plus
/// <c>evaluateQuery</c>.</item>
/// <item><c>Query.list()/firstOnly()</c> → <see cref="Query.List{T}"/>/<see cref="Query.First{T}"/> (no uniqueness
/// enforcement, as elsewhere in the port); <c>Query(...).first()</c> over the PO's own table (an arbitrary table, whose
/// generated class is unknown) → <see cref="MTable.GetPO(string?,string?)"/>, i.e. the same generic-PO path Java's
/// <c>Query.first</c> uses through <c>MTable.getPO</c>.</item>
/// <item><c>MRefTable.getAD_Key()/getAD_Table_ID()/getAD_Window_ID()/getWhereClause()</c> → the generated
/// <c>X_AD_Ref_Table</c> properties; <c>MRefTable.getAD_Table()</c> → <see cref="MTable.Get"/>
/// (<c>MRefTable</c> is a thin proxy in this port and has no reference getter). <c>MTable.getAD_Window_ID()</c> /
/// <c>getPO_Window_ID()</c> / <c>getName()</c> → the generated <c>X_AD_Table</c> properties (the ported
/// <see cref="MTable"/> exposes only the table-specific helpers).</item>
/// <item><c>getAD_Reference_Target().getName()</c> → the generated <see cref="X_AD_Reference"/> row loaded from
/// <c>AD_Reference_Target_ID</c> (no <c>MReference</c> model is ported and the generated classes have no reference
/// getters).</item>
/// <item><c>p_info.getColumnLookup(colIdx)</c> is not on the ported <see cref="POInfo"/>: <see cref="getDestinationRoleDisplay"/>
/// rebuilds the same lookup with <see cref="MLookupFactory.Get(IDictionary{string,object?},int,int,int,Language,string,int,bool,string?)"/>
/// from the column's id, display type, column name, <c>AD_Reference_Value_ID</c>, <c>IsParent</c> and validation code,
/// which is exactly what <c>POInfo.getColumnLookup</c> does in Java.</item>
/// <item><c>Env.setContext(Properties,int,String,Object)</c> → a plain dictionary assignment (the ported <see cref="Env"/>
/// has no <c>SetContext</c>); <c>Env.parseContext</c> → the private <see cref="ParseContext"/> copy already used by
/// <c>MLookup</c>/<c>GridField</c>/<c>GridTable</c> (delete it once <see cref="Env"/> gains the member).</item>
/// <item><c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>; Java's <c>assert</c> statements are not emitted
/// (they are disabled at runtime).</item>
/// <item><c>IllegalStateException</c> → <see cref="InvalidOperationException"/> (the CLR equivalent used elsewhere in the
/// port). <c>serialVersionUID</c> and the checked <c>SQLException</c> declarations are omitted.</item>
/// </list>
/// </remarks>
public class MRelationType : X_AD_RelationType
{
    private static readonly CLogger logger = CLogger.GetCLogger(typeof(MRelationType));

    /// <summary>
    /// Selection for those relation types whose AD_Reference(s) might match a given PO. Only evaluates the table and key
    /// column of the reference's AD_Ref_Table entries.
    /// <para>Warning: does not support POs with more or less than one key column.</para>
    /// </summary>
    private const string SQL =
        "  SELECT "
            + "    rt.AD_RelationType_ID AS " + COLUMNNAME_AD_RelationType_ID
            + ",   rt.Name AS " + COLUMNNAME_Name
            + ",   rt.IsDirected AS " + COLUMNNAME_IsDirected
            + ",   ref.AD_Reference_ID AS " + I_AD_Ref_Table.COLUMNNAME_AD_Reference_ID
            + ",   tab.WhereClause AS " + I_AD_Ref_Table.COLUMNNAME_WhereClause
            + ",   tab.OrderByClause AS " + I_AD_Ref_Table.COLUMNNAME_OrderByClause
            + "  FROM"
            + "    AD_RelationType rt, AD_Reference ref, AD_Ref_Table tab"
            + "  WHERE "
            + "    rt.IsActive='Y'"
            + "    AND ref.IsActive='Y'"
            + "    AND ref.ValidationType='T'" // must have table validation
            + "    AND (" // join the source AD_Reference
            + "      rt.AD_Reference_Source_ID=ref.AD_Reference_ID"
            + "      OR (" // not directed? -> also join the target AD_Reference
            + "        rt.IsDirected='N' "
            + "        AND rt.AD_Reference_Target_ID=ref.AD_Reference_ID"
            + "      )"
            + "    )"
            + "    AND tab.IsActive='Y'" // Join the AD_Reference's AD_Ref_Table
            + "    AND tab.AD_Reference_ID=ref.AD_Reference_ID"
            + "    AND tab.AD_Table_ID=?"
            + "    AND tab.AD_Key=?"
            + "  ORDER BY rt.Name";

    private const string SQL_WINDOW_NAME = "SELECT Name FROM AD_Window WHERE AD_WINDOW_ID=?";

    private const string SQL_WINDOW_NAME_TRL = "SELECT Name FROM AD_Window_Trl WHERE AD_WINDOW_ID=? AND AD_LANGUAGE=?";

    /// <summary>AD_Reference_ID of the destination of the relation (set by <see cref="retrieveTypes"/>).</summary>
    public int destinationRefId;

    /// <summary>Loads the record by ID.</summary>
    public MRelationType(IDictionary<string, object?> ctx, int AD_RelationType_ID, string? trxName = null)
        : base(ctx, AD_RelationType_ID, trxName)
    {
    }

    /// <summary>Creates the record from the current reader row.</summary>
    public MRelationType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Returns the types that define a relation which contains the given PO. Explicit types are returned even if they
    /// don't actually contain the given PO.
    /// </summary>
    /// <param name="po">Persistent object.</param>
    /// <param name="windowId">Window id.</param>
    public static List<MRelationType> retrieveTypes(PO po, int windowId)
    {
        if (po.Get_KeyColumns().Length != 1)
        {
            logger.Severe(po + " has " + po.Get_KeyColumns().Length
                    + " key column(s). Should have one.");
            ThrowWrongKeyColumnCount(po);
        }

        var keyColumn = po.Get_KeyColumns()[0];

        var colId = MColumn.GetColumn_ID(po.Get_TableName() ?? "", keyColumn);

        using var pstmt = DB.PrepareStatement(SQL, new object?[] { po.Get_Table_ID(), colId }, po.Get_TrxName());

        using var rs = pstmt.ExecuteReader();

        var result = evalResultSet(po, windowId, rs);

        logger.Info("There are " + result.Count + " matching types for " + po);

        return result;
    }

    /// <summary>Returns the display of the destination role.</summary>
    private string? getDestinationRoleDisplay()
    {
        checkDestinationRefId();

        int colIdx;
        string? keyValue;

        if (destinationRefId == AD_Reference_Source_ID)
        {
            colIdx = GetColumnIndex(COLUMNNAME_Role_Source);
            keyValue = Role_Source;
        }
        else
        {
            colIdx = GetColumnIndex(COLUMNNAME_Role_Target);
            keyValue = Role_Target;
        }

        if (global::Compiere.Util.Util.IsEmpty(keyValue))
        {
            return "";
        }
        var columnName = p_info?.GetColumnName(colIdx);
        var adColumnId = p_info?.GetAD_Column_ID(columnName) ?? 0;
        var column = p_info?.GetColumn(colIdx);
        var lookup = MLookupFactory.Get(GetCtx(), 0, adColumnId,
            p_info?.GetColumnDisplayType(colIdx) ?? 0,
            Env.GetLanguage(GetCtx()), columnName ?? "",
            column?.AD_Reference_Value_ID ?? 0, column?.IsParent ?? false, column?.ValidationCode);
        return lookup.GetDisplay(keyValue);
    }

    /// <summary>Retrieves the window name in the base or the current language.</summary>
    private string? retrieveWindowName(int windowId)
    {
        var baseLanguage = Env.IsBaseLanguage(Env.GetCtx(), "AD_Window");
        var sql = baseLanguage ? SQL_WINDOW_NAME : SQL_WINDOW_NAME_TRL;

        var parameters = new List<object?> { windowId };
        if (!baseLanguage)
        {
            parameters.Add(Env.GetAD_Language(Env.GetCtx()));
        }
        using var pstmt = DB.PrepareStatement(sql, parameters, null);
        using var rs = pstmt.ExecuteReader();
        if (rs.Read())
        {
            return rs.GetString(0);
        }
        return null;
    }

    /// <summary>Evaluates the query result set.</summary>
    private static List<MRelationType> evalResultSet(PO po, int windowId, System.Data.Common.DbDataReader rs)
    {
        var result = new List<MRelationType>();

        var alreadySeen = new HashSet<int>();

        var relTypeOrdinal = rs.GetOrdinal(COLUMNNAME_AD_RelationType_ID);
        while (rs.Read())
        {
            var relTypeId = rs.GetInt32(relTypeOrdinal);
            if (!alreadySeen.Add(relTypeId))
            {
                continue;
            }

            var newType = new MRelationType(po.GetCtx(), relTypeId, po.Get_TrxName());

            // figure out which AD_reference is the destination relative to the given po and windowID
            if (newType.IsDirected == "Y")
            {
                // the type is directed, so the target reference is always the destination.
                newType.destinationRefId = newType.AD_Reference_Target_ID;
            }
            else if (newType.retrieveSourceTableName() == newType.retrieveTargetTableName())
            {
                var sourceRefTable = retrieveRefTable(po.GetCtx(),
                        newType.AD_Reference_Source_ID, po.Get_TrxName())!;

                if (windowId == newType.retrieveWindowID(po, sourceRefTable))
                {
                    newType.destinationRefId = newType.AD_Reference_Target_ID;
                }
                else
                {
                    newType.destinationRefId = newType.AD_Reference_Source_ID;
                }
            }
            else
            {
                if (po.Get_TableName() == newType.retrieveSourceTableName())
                {
                    newType.destinationRefId = newType.AD_Reference_Target_ID;
                }
                else
                {
                    newType.destinationRefId = newType.AD_Reference_Source_ID;
                }
            }
            result.Add(newType);
        }
        return result;
    }

    internal static bool whereClauseMatches(PO po, string? where)
    {
        if (global::Compiere.Util.Util.IsEmpty(where, true))
        {
            logger.Fine("whereClause is empty. Returning true");
            return true;
        }

        var parsedWhere = parseWhereClause(po, where);
        if (global::Compiere.Util.Util.IsEmpty(parsedWhere))
        {
            return false;
        }

        var result = MTable.Get(po.GetCtx(), po.Get_TableName())!
                .GetPO(parsedWhere, po.Get_TrxName());
        var match = result is not null;

        logger.Fine("whereClause='" + parsedWhere + "' matches po='" + po + "':" + match);
        return match;
    }

    /// <summary>
    /// Parses the where clause with a private context made of the PO's String and int values.
    /// </summary>
    public static string? parseWhereClause(PO po, string? where)
    {
        logger.Fine("building private ctx instance containing the PO's String and int values");

        var privateCtx = new Dictionary<string, object?>(po.GetCtx());
        for (var i = 0; i < po.Get_ColumnCount(); i++)
        {
            var val = po.Get_Value(i);

            if (val is null)
            {
                continue;
            }

            if (val is int intValue)
            {
                privateCtx["#" + po.Get_ColumnName(i)] = intValue;
            }
            else if (val is string stringValue)
            {
                privateCtx["#" + po.Get_ColumnName(i)] = stringValue;
            }
        }

        var parsedWhere = ParseContext(privateCtx, -1, where, false);

        logger.Fine("whereClause='" + where + "'; parsedWhere='" + parsedWhere + "'");

        return parsedWhere;
    }

    /// <summary>Checks that the destination reference is known.</summary>
    public void checkDestinationRefId()
    {
        if (destinationRefId == 0)
        {
            throw new InvalidOperationException(
                "Can't create a destination query when I don't know which one of the two AD_Reference_ID is the destination.");
        }
    }

    /// <summary>Retrieves the window id of the destination.</summary>
    public int retrieveWindowID(PO po, MRefTable refTable)
    {
        int windowId = refTable.AD_Window_ID;
        X_AD_Table? table = null;
        if (windowId == 0)
        {
            var tableId = refTable.AD_Table_ID;
            table = new X_AD_Table(po.GetCtx(), tableId, po.Get_TrxName());

            if (Env.IsSOTrx(po.GetCtx()))
            {
                windowId = table.AD_Window_ID;
            }
            else
            {
                windowId = table.PO_Window_ID;
            }
        }

        if (windowId == 0)
        {
            ThrowMissingWindowId(po,
                    new X_AD_Reference(GetCtx(), AD_Reference_Target_ID, Get_TrxName()).Name,
                    table?.Name, Env.IsSOTrx(po.GetCtx()));
        }
        return windowId;
    }

    /// <summary>Retrieves the reference table of a reference id.</summary>
    public static MRefTable? retrieveRefTable(IDictionary<string, object?> ctx, int referenceId, string? trxName)
    {
        var refTable = new Query(ctx, I_AD_Ref_Table.Table_Name,
                I_AD_Ref_Table.COLUMNNAME_AD_Reference_ID + "=?", trxName)
            .SetParameters(referenceId).First<MRefTable>();

        return refTable;
    }

    /// <summary>Retrieves the source table name.</summary>
    private string? retrieveSourceTableName()
    {
        return retrieveTableName(AD_Reference_Source_ID);
    }

    /// <summary>Retrieves the target table name.</summary>
    private string? retrieveTargetTableName()
    {
        return retrieveTableName(AD_Reference_Target_ID);
    }

    /// <summary>Retrieves the destination table name.</summary>
    public string? retrieveDestinationTableName()
    {
        return retrieveTableName(destinationRefId);
    }

    /// <summary>Retrieves the table name of a reference id.</summary>
    private string? retrieveTableName(int refId)
    {
        var refTable = retrieveRefTable(GetCtx(), refId, Get_TrxName())!;
        return MTable.Get(GetCtx(), refTable.AD_Table_ID)!.GetTableName();
    }

    /// <summary>Retrieves the destination key column name.</summary>
    public string? retrieveDestinationKeyColName()
    {
        var refTable = retrieveRefTable(GetCtx(), destinationRefId, Get_TrxName())!;
        var keyColumnId = refTable.AD_Key;
        return MColumn.GetColumnName(GetCtx(), keyColumnId);
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MRelationType[");
        //
        sb.Append(GetID());
        sb.Append(", Name=").Append(Name);
        sb.Append(", Type=").Append(Type);

        sb.Append(", AD_Reference_Destination_RefId=").Append(destinationRefId);

        sb.Append(", AD_Reference_Source_ID=").Append(AD_Reference_Source_ID);
        sb.Append(", Role_Source=").Append(Role_Source);

        sb.Append(", AD_Reference_Target_ID=").Append(AD_Reference_Target_ID);
        sb.Append(", Role_Target=").Append(Role_Target);

        sb.Append("]");

        return sb.ToString();
    }

    // ---------------------------------------------------------------- PORelationException substitutions

    /// <summary>
    /// Substitute for <c>PORelationException.throwWrongKeyColumnCount(po)</c> (that exception is not ported): the same
    /// AD message and the same appended key-column list, thrown as <see cref="AdempiereException"/>.
    /// </summary>
    private static void ThrowWrongKeyColumnCount(PO po)
    {
        logger.Fine("Invoked with po " + po);

        object?[] msgParams = { po.ToString(), po.Get_KeyColumns().Length };

        var msg = Msg.GetMsg(po.GetCtx(), "MRelationType_Err_KeyColumns_2P", msgParams);

        var sb = new StringBuilder(msg);

        foreach (var keyCol in po.Get_KeyColumns())
        {
            sb.Append("\n");
            sb.Append(keyCol);
        }

        throw new AdempiereException(sb.ToString());
    }

    /// <summary>
    /// Substitute for <c>PORelationException.throwMissingWindowId(po, referenceName, tableName, isSOTrx)</c> (that
    /// exception is not ported): the same AD message, thrown as <see cref="AdempiereException"/>.
    /// </summary>
    private static void ThrowMissingWindowId(PO po, string? referenceName, string? tableName, bool isSOTrx)
    {
        object?[] msgParams = { referenceName, tableName, isSOTrx ? "Y" : "N" };

        var msg = Msg.GetMsg(po.GetCtx(), "MRelationType_Err_Window_3P", msgParams);

        throw new AdempiereException(msg);
    }

    // ---------------------------------------------------------------- Env.parseContext substitute

    /// <summary>
    /// Temporary substitute for the unported <c>Env.parseContext(ctx, WindowNo, value, onlyWindow)</c> with
    /// <c>ignoreUnparsable = false</c>: the same behaviour-verbatim copy already used by
    /// <c>MLookup</c>/<c>MLookupFactory</c>/<c>GridField</c>/<c>GridTab</c>/<c>GridTable</c>, built on the ported
    /// <see cref="Env.GetContext"/> overloads. Delete it once <see cref="Env"/> gains <c>ParseContext</c>.
    /// </summary>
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
