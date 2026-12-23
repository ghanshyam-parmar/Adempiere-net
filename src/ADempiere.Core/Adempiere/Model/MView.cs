using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Model for a Smart View.
/// Line-for-line port of <c>org.adempiere.model.MView</c> (317 Java lines), Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage15</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Stage15\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace follows the Java package.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.util.List</c>/<c>ArrayList</c> → <see cref="List{T}"/>; <c>Util.isEmpty</c> →
/// <see cref="global::Compiere.Util.Util.IsEmpty(string?)"/>; <c>DB.executeUpdate(sql, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>.</para>
/// <para><b>Omitted Java member</b>: the Java <c>s_log</c> field
/// (<c>private static CLogger s_log = CLogger.getCLogger(MView.class)</c>) is dead code — no member of the Java class
/// reads it — so it is not emitted (the same rule that drops the dead <c>MBrowse.m_CriterialFields</c> cache).</para>
/// <para><b>Absent classes — <c>MViewDefinition</c> and <c>MViewColumn</c></b> (Java
/// <c>org.adempiere.model.MViewDefinition</c>/<c>MViewColumn</c>, not part of the port): the queries and results use the
/// generated <see cref="X_AD_View_Definition"/> and <see cref="X_AD_View_Column"/> rows of the same tables. The
/// <c>MViewDefinition</c> model only adds the reference loaders, which are replaced by explicit model loads:</para>
/// <list type="bullet">
/// <item><c>MViewDefinition.getAD_Table().getTableName()</c> →
/// <c>MTable.GetTableName(ctx, AD_Table_ID)</c> (or <see cref="MTable"/>'s instance
/// <see cref="MTable.GetTableName()"/> where Java constructs the table).</item>
/// <item><c>MViewColumn.getName()/getColumnName()/getColumnSQL()/get_ValueAsString(...)/get_Translation(...)</c> are the
/// generated <see cref="X_AD_View_Column"/> properties/methods; the <c>MViewColumn</c>-only accessors are not used by
/// this class.</item>
/// <item><c>Query.iterate()</c> → <see cref="Query.List{T}()"/> plus an indexed loop; the <c>hasNext()</c> separator
/// logic of <see cref="getJoinsTables"/> is reproduced by the loop bound.</item>
/// <item><c>Query.firstOnly()</c> → <see cref="Query.First{T}()"/> (the ported query has no <c>firstOnly</c>, uniqueness
/// is not enforced — as elsewhere in the port).</item>
/// <item>When <c>MViewDefinition</c>/<c>MViewColumn</c> are ported, change the three list element types and the two
/// return types back and delete this note.</item>
/// </list>
/// <para><b>Null/text normalization</b>: Java's <c>StringBuffer.append(String)</c> writes the text <c>"null"</c> for a
/// null argument while <see cref="StringBuilder.Append(string?)"/> writes nothing. The generated
/// <see cref="X_AD_View_Column"/> value strings and the <see cref="X_AD_View_Definition"/> join clauses are nullable, so
/// the SQL text built by <see cref="getSQLFromView"/> differs from Java only when a dictionary row holds a null (which
/// the required columns forbid). <see cref="ToString"/> is diagnostic text only.</para>
/// <para><b>Rebase note</b>: the compiled <c>MBrowse</c> returns the generated <see cref="X_AD_View"/> row from
/// <c>getAD_View()</c> and documents this class as missing; <c>MCommissionType</c>/<c>MCommissionRun</c> carry private
/// replicas of <c>getViewColumns()</c>/<c>getSQLFromView()</c> for the same reason. All three can now call this model
/// (no persisted-column change).</para>
/// </remarks>
public class MView : X_AD_View
{
    /// <summary>View columns.</summary>
    private List<X_AD_View_Column>? m_ViewColumn;

    /// <summary>Smart View Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_SmartView_ID">view id.</param>
    /// <param name="trxName">transaction name.</param>
    public MView(IDictionary<string, object?> ctx, int AD_SmartView_ID, string? trxName)
        : base(ctx, AD_SmartView_ID, trxName)
    {
        if (AD_SmartView_ID == 0)
        {
            //	Java keeps an empty default branch here.
        }
    }

    /// <summary>Smart View Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_SmartView_ID">view id.</param>
    public MView(IDictionary<string, object?> ctx, int AD_SmartView_ID)
        : this(ctx, AD_SmartView_ID, null)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set record.</param>
    /// <param name="trxName">transaction.</param>
    public MView(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } // MView

    /// <summary>Returns a string representation of the view.</summary>
    /// <returns>info.</returns>
    public override string ToString()
        => new StringBuilder("MInOutBound[").Append(GetID())
            .Append("-").Append(Name).Append("]").ToString();

    /// <summary>Returns the Smart View joins.</summary>
    /// <returns>view definitions.</returns>
    public List<X_AD_View_Definition> getViewDefinitions()
    {
        const string whereClause = COLUMNNAME_AD_View_ID + "= ?";
        return new Query(GetCtx(), X_AD_View_Definition.Table_Name, whereClause,
                Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy(X_AD_View_Definition.COLUMNNAME_SeqNo)
            .SetOnlyActiveRecords(true)
            .List<X_AD_View_Definition>();
    }

    /// <summary>Returns the Smart View joins.</summary>
    /// <returns>view joins.</returns>
    public string getJoinsTables()
    {
        const string whereClause = COLUMNNAME_AD_View_ID + "= ?";
        List<X_AD_View_Definition> joins = new Query(GetCtx(),
                X_AD_View_Definition.Table_Name, whereClause, Get_TrxName())
            .SetParameters(GetID())
            .SetOrderBy(X_AD_View_Definition.COLUMNNAME_SeqNo)
            .SetOnlyActiveRecords(true)
            .List<X_AD_View_Definition>();
        StringBuilder tables = new StringBuilder("");
        for (int i = 0; i < joins.Count; i++)
        {
            X_AD_View_Definition join = joins[i];
            tables.Append(MTable.GetTableName(GetCtx(), join.AD_Table_ID));
            if (i < joins.Count - 1)
            {
                tables.Append(",");
            }
        }

        return tables.ToString();
    }

    /// <summary>Returns the from clause.</summary>
    /// <returns>from clause.</returns>
    public string getFromClause()
    {
        string fromClause = " ";
        string joinClause = " ";
        foreach (X_AD_View_Definition join in getViewDefinitions())
        {
            string? joinClauseText = join.JoinClause;
            if (joinClauseText is null)
            {
                fromClause = fromClause + MTable.GetTableName(GetCtx(), join.AD_Table_ID)
                             + " " + join.TableAlias;
            }
            else if (joinClauseText.Length > 0)
            {
                joinClause = joinClause + joinClauseText + " ";
            }
        }

        return fromClause + joinClause;
    }

    /// <summary>Returns the view columns.</summary>
    /// <returns>view columns.</returns>
    public List<X_AD_View_Column> getViewColumns()
    {
        if (m_ViewColumn is not null)
        {
            return m_ViewColumn;
        }

        m_ViewColumn = new List<X_AD_View_Column>();
        MView view = new MView(Env.GetCtx(), AD_View_ID, Get_TrxName());

        foreach (X_AD_View_Definition def in view.getViewDefinitions())
        {
            const string whereClause = X_AD_View_Definition.COLUMNNAME_AD_View_Definition_ID
                                       + "=?";
            List<X_AD_View_Column> columns = new Query(Env.GetCtx(),
                    X_AD_View_Column.Table_Name, whereClause, Get_TrxName())
                .SetParameters(def.GetID())
                .SetOnlyActiveRecords(true)
                .List<X_AD_View_Column>();

            foreach (X_AD_View_Column col in columns)
            {
                m_ViewColumn.Add(col);
            }
        }

        return m_ViewColumn;
    }

    /// <summary>Returns the parent view join.</summary>
    /// <returns>view definition.</returns>
    public X_AD_View_Definition? getParentViewDefinition()
    {
        string whereClause = X_AD_View_Definition.COLUMNNAME_AD_View_ID + "=? AND "
                             + X_AD_View_Definition.COLUMNNAME_JoinClause + " IS NULL";

        X_AD_View_Definition? definition = new Query(GetCtx(),
                X_AD_View_Definition.Table_Name, whereClause, Get_TrxName())
            .SetParameters(AD_View_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_View_Definition.COLUMNNAME_SeqNo)
            .First<X_AD_View_Definition>();

        return definition;
    }

    /// <summary>Returns the parent entity name.</summary>
    /// <returns>table name.</returns>
    public string? getParentEntityName()
        => MTable.GetTableName(GetCtx(), getParentViewDefinition()!.AD_Table_ID);

    /// <summary>Returns the parent entity alias name.</summary>
    /// <returns>table alias.</returns>
    public string? getParentEntityAliasName()
        => getParentViewDefinition()!.TableAlias;

    /// <summary>Before Delete.</summary>
    /// <returns><see langword="true"/> if it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        DB.ExecuteUpdate("DELETE FROM AD_View_Trl WHERE AD_View_ID=? ",
            new object?[] { AD_View_ID }, Get_TrxName());
        return true;
    }	//	beforeDelete

    /// <summary>Returns the SQL of a view.</summary>
    /// <param name="viewId">view id.</param>
    /// <param name="trxName">transaction name.</param>
    /// <returns>SQL string.</returns>
    public static string getSQLFromView(int viewId, string? trxName)
        => getSQLFromView(viewId, null, trxName);

    /// <summary>Returns the SQL of a view with a custom column as alias.</summary>
    /// <param name="viewId">view id.</param>
    /// <param name="columnNameForAlias">column name used as alias.</param>
    /// <param name="trxName">transaction name.</param>
    /// <returns>SQL string.</returns>
    public static string getSQLFromView(int viewId, string? columnNameForAlias, string? trxName)
    {
        if (global::Compiere.Util.Util.IsEmpty(columnNameForAlias))
        {
            columnNameForAlias = I_AD_View_Column.COLUMNNAME_ColumnName;
        }

        bool isColumnName = string.Equals(columnNameForAlias,
            I_AD_View_Column.COLUMNNAME_ColumnName, StringComparison.Ordinal);
        StringBuilder sql = new StringBuilder();
        StringBuilder joins = new StringBuilder();
        StringBuilder cols = new StringBuilder();
        string from = "";
        MView view = new MView(Env.GetCtx(), viewId, null);

        sql.Append("SELECT ");
        bool co = false;
        foreach (X_AD_View_Definition def in view.getViewDefinitions())
        {
            List<X_AD_View_Column> columns = new Query(Env.GetCtx(),
                    X_AD_View_Column.Table_Name,
                    X_AD_View_Definition.COLUMNNAME_AD_View_Definition_ID + "=?",
                    trxName).SetParameters(def.GetID())
                .SetOnlyActiveRecords(true).List<X_AD_View_Column>();

            foreach (X_AD_View_Column col in columns)
            {
                if (co)
                {
                    cols.Append(",");
                }

                if (col.ColumnSQL is { Length: > 0 })
                {
                    cols.Append(col.ColumnSQL);
                    co = true;
                }
                else if (col.ColumnName is { Length: > 0 })
                {
                    cols.Append(def.TableAlias + "." + col.ColumnName);
                    co = true;
                }

                //	Add Alias
                if (isColumnName)
                {
                    cols.Append(" AS \"" + col.Get_ValueAsString(columnNameForAlias) + "\"");
                }
                else
                {
                    cols.Append(" AS \"" + col.Get_Translation(columnNameForAlias,
                        Env.GetAD_Language(Env.GetCtx())) + "\"");
                }
            }

            MTable table = new MTable(Env.GetCtx(), def.AD_Table_ID, null);
            string? joinClauseText = def.JoinClause;

            if (joinClauseText is { Length: > 0 })
            {
                string jc = joinClauseText;

                joins.Append(" ").Append(jc).Append(" ");
            }
            else
            {
                from = table.GetTableName() + " " + def.TableAlias;
            }
        }

        sql.Append(cols).Append(" FROM ").Append(from).Append(" ")
            .Append(joins);

        return sql.ToString();
    }

    /// <summary>Checks whether a view column value is valid.</summary>
    /// <param name="AD_View_ID">view id.</param>
    /// <param name="ColumnName">column name.</param>
    /// <param name="Value">value.</param>
    /// <returns><see langword="true"/> when valid.</returns>
    public static bool isValidValue(int AD_View_ID, string ColumnName,
        object? Value)
    {
        bool valid = false;
        string whereClause = "Name = ? and AD_View_Definition_ID IN "
                             + "(SELECT AD_View_Definition_ID FROM AD_View_Definition WHERE AD_View_ID = ?)";
        X_AD_View_Column? column = new Query(Env.GetCtx(), X_AD_View_Column.Table_Name,
                whereClause, null).SetParameters(ColumnName, AD_View_ID)
            .First<X_AD_View_Column>();

        if (column is not null)
        {
            if (column.Get_ValueAsBoolean("IsMandatory"))
            {
                if (Value is not null)
                {
                    valid = true;
                }
            }
            else
            {
                valid = true;
            }
        }

        return valid;
    }
}
