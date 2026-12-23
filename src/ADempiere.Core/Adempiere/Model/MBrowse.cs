using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Model for a Smart Browse.
/// Port of <c>org.adempiere.model.MBrowse</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>; <c>ResultSet</c> →
/// <see cref="System.Data.Common.DbDataReader"/>.</item>
/// <item><b><c>MBrowseField</c> is not part of the port yet.</b> The Java class is a thin proxy of the generated
/// <c>X_AD_Browse_Field</c> (only constructors and <c>getSeqNoGrid</c>-style accessors), so this class returns the
/// generated <see cref="X_AD_Browse_Field"/> rows instead of <c>MBrowseField</c>, and reads the column constants from
/// that class. When <c>MBrowseField</c> is ported, change the element type of the five field lists and of
/// <see cref="getField"/> / <see cref="getFieldKey"/> and delete this note.</item>
/// <item><b><c>MView</c> is not part of the port yet.</b> <see cref="getAD_View"/> returns the generated
/// <see cref="X_AD_View"/> row built from <c>AD_View_ID</c> (the Java method returns an <c>MView</c> model over the same
/// table). Change the return type when <c>MView</c> is ported.</item>
/// <item><c>Query.list()</c> → <see cref="Query.List{T}"/>; <c>Query.firstOnly()</c> → <see cref="Query.First{T}"/>
/// (the ported query has no <c>firstOnly</c>, uniqueness is not enforced — as elsewhere in the port).</item>
/// <item>Java's <c>Properties</c>-based <c>CCache</c> is the ported <see cref="CCache{K,V}"/>: <c>get</c> →
/// <see cref="CCache{K,V}.Get"/>, <c>put</c> → <see cref="CCache{K,V}.Put"/>.</item>
/// <item>Boolean query parameters: Java's <c>DB.setParameter</c> binds <see cref="bool"/> as <c>"Y"</c>/<c>"N"</c>; the
/// port's binder does not perform that conversion, so the equivalent strings are bound here (as in <c>ImportBudget</c>).</item>
/// <item><c>Env.getCtx()</c>/<c>Env.isBaseLanguage</c> → <see cref="Env.GetCtx"/>/
/// <see cref="Env.IsBaseLanguage(IDictionary{string,object?}?,string?)"/>; <c>DB.getSQLValueString</c> →
/// <see cref="DB.GetSQLValueStringEx"/>; <c>DB.executeUpdate</c> → <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>.
/// </item>
/// <item><c>PO.get_ID()</c> → <see cref="PO.GetID"/>; <c>super.clone()</c> → <see cref="PO.ShallowClone"/> (the ported
/// <see cref="PO"/> is the equivalent of Java's <c>Cloneable</c> PO; <c>CloneNotSupportedException</c> has no CLR
/// counterpart and is kept as a catch-all that logs, see <see cref="getDuplicated"/>).</item>
/// <item><c>PO.log.warning</c> → the class logger <c>s_log</c> (the ported <see cref="PO"/> has no protected logger
/// field).</item>
/// <item>The Java <c>serialVersionUID</c> field is omitted (as in every ported model class).</item>
/// </list>
/// </remarks>
public class MBrowse : X_AD_Browse
{
    /// <summary>Logger.</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBrowse));

    private X_AD_View? m_view;
    private string? m_title;
    private List<X_AD_Browse_Field>? m_Fields;
    private List<X_AD_Browse_Field>? m_DisplayFields;
    //	Java's m_CriterialFields cache field is dead code: getCriteriaFields() returns the query result without ever
    //	assigning the field (so it is always null and the "cache" never works). The field is therefore not emitted.
    private List<X_AD_Browse_Field>? m_IdentifierFields;
    private List<X_AD_Browse_Field>? m_OrderByFields;
    private X_AD_Browse_Field? m_fieldKey;
    /// <summary>Cache.</summary>
    private static readonly CCache<int, MBrowse> s_cache = new("AD_Browse", 20);

    /// <summary>Standard constructor.</summary>
    public MBrowse(IDictionary<string, object?> ctx, int AD_SmartBrowse_ID, string? trxName = null)
        : base(ctx, AD_SmartBrowse_ID, trxName)
    {
        if (AD_SmartBrowse_ID == 0)
        {
            //	Java leaves the generated defaults in place.
        }
    }

    /// <summary>Discontinued constructor - do not use (but do not delete either).</summary>
    public MBrowse(IDictionary<string, object?> ctx, int AD_SmartBrowse_ID)
        : this(ctx, AD_SmartBrowse_ID, null)
    {
    }

    /// <summary>Load constructor.</summary>
    public MBrowse(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName = null)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>String representation.</summary>
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder(" MSmartBrowse[").Append(GetID())
            .Append("-").Append(Name).Append("]");
        return sb.ToString();
    }

    /// <summary>Gets the criteria fields.</summary>
    /// <returns>Browse fields.</returns>
    public List<X_AD_Browse_Field> getCriteriaFields()
    {
        var whereClause = new System.Text.StringBuilder(
            X_AD_Browse_Field.COLUMNNAME_AD_Browse_ID);
        whereClause.Append("=? AND ")
                .Append(X_AD_Browse_Field.COLUMNNAME_IsQueryCriteria)
                .Append("=?");

        return new Query(GetCtx(), X_AD_Browse_Field.Table_Name,
                whereClause.ToString(), Get_TrxName())
                .SetParameters(GetID(), "Y").SetOnlyActiveRecords(true)
                //	FR [ 267 ] Add SeqNoGrid
                .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SeqNoGrid).List<X_AD_Browse_Field>();
    }

    /// <summary>Gets the fields.</summary>
    public List<X_AD_Browse_Field> getFields()
    {
        if (m_Fields is null)
        {
            var whereClause = new System.Text.StringBuilder(
                X_AD_Browse_Field.COLUMNNAME_AD_Browse_ID).Append("=?");
            m_Fields = new Query(GetCtx(), X_AD_Browse_Field.Table_Name,
                    whereClause.ToString(), Get_TrxName())
                    .SetParameters(GetID()).SetOnlyActiveRecords(true)
                    .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SeqNo).List<X_AD_Browse_Field>();
        }
        return m_Fields;
    }

    /// <summary>Gets the identifier fields.</summary>
    public List<X_AD_Browse_Field> getIdentifierFields()
    {
        if (m_IdentifierFields is null)
        {
            var whereClause = new System.Text.StringBuilder(
                X_AD_Browse_Field.COLUMNNAME_AD_Browse_ID);
            whereClause.Append("=? AND ")
                    .Append(X_AD_Browse_Field.COLUMNNAME_IsIdentifier).Append("=?");
            m_IdentifierFields = new Query(GetCtx(), X_AD_Browse_Field.Table_Name,
                    whereClause.ToString(), Get_TrxName())
                    .SetParameters(GetID()).SetOnlyActiveRecords(true)
                    .SetParameters(AD_Browse_ID, "Y")
                    .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SeqNo).List<X_AD_Browse_Field>();
        }
        return m_IdentifierFields;
    }

    /// <summary>Gets the display fields.</summary>
    public List<X_AD_Browse_Field> getDisplayFields()
    {
        if (m_DisplayFields is null)
        {
            var whereClause = new System.Text.StringBuilder(
                X_AD_Browse_Field.COLUMNNAME_AD_Browse_ID);
            whereClause.Append(" = ? AND ")
                    .Append("(")
                    .Append(X_AD_Browse_Field.COLUMNNAME_IsDisplayed).Append(" = ? ")
                    .Append("OR ")
                    .Append(X_AD_Browse_Field.COLUMNNAME_IsIdentifier).Append(" = ?")
                    .Append(")");
            m_DisplayFields = new Query(GetCtx(), X_AD_Browse_Field.Table_Name,
                    whereClause.ToString(), Get_TrxName())
                    .SetParameters(GetID(), "Y", "Y")
                    .SetOnlyActiveRecords(true)
                    .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SeqNo).List<X_AD_Browse_Field>();
        }
        return m_DisplayFields;
    }

    /// <summary>Gets the order-by fields.</summary>
    public List<X_AD_Browse_Field> getOrderByFields()
    {
        if (m_OrderByFields is null)
        {
            var whereClause = new System.Text.StringBuilder(
                X_AD_Browse_Field.COLUMNNAME_AD_Browse_ID);
            whereClause.Append("=? AND ")
            .Append(X_AD_Browse_Field.COLUMNNAME_IsOrderBy)
            .Append("=? AND ")
            .Append(X_AD_Browse_Field.COLUMNNAME_IsDisplayed).Append("=? ");
            m_OrderByFields = new Query(GetCtx(), X_AD_Browse_Field.Table_Name,
                    whereClause.ToString(), Get_TrxName())
            .SetParameters(GetID(), "Y", "Y").SetOnlyActiveRecords(true)
            .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SortNo).List<X_AD_Browse_Field>();
        }
        return m_OrderByFields;
    }

    /// <summary>Gets the fields that are not read-only.</summary>
    public List<X_AD_Browse_Field> getNotReadOnlyFields()
    {
        var whereClause = new System.Text.StringBuilder(
            X_AD_Browse_Field.COLUMNNAME_AD_Browse_ID);
        whereClause.Append("=? AND ")
                .Append(X_AD_Browse_Field.COLUMNNAME_IsDisplayed).Append("=? AND ")
                .Append(X_AD_Browse_Field.COLUMNNAME_IsReadOnly).Append("=? ");
        return new Query(GetCtx(), X_AD_Browse_Field.Table_Name,
                whereClause.ToString(), Get_TrxName())
                .SetParameters(GetID(), "Y", "N").SetOnlyActiveRecords(true)
                .SetOrderBy(X_AD_Browse_Field.COLUMNNAME_SeqNo).List<X_AD_Browse_Field>();
    }

    /// <summary>Gets a field using its name.</summary>
    /// <param name="name">Field name.</param>
    public X_AD_Browse_Field? getField(string name)
    {
        foreach (var field in getFields())
        {
            if (field.Name == name)
            {
                return field;
            }
        }
        return null;
    }

    /// <summary>Gets the key field.</summary>
    public X_AD_Browse_Field? getFieldKey()
    {
        if (m_fieldKey is not null)
        {
            return m_fieldKey;
        }

        var whereClause = COLUMNNAME_AD_Browse_ID + "=? AND "
            + X_AD_Browse_Field.COLUMNNAME_IsKey + "=? AND "
            + X_AD_Browse_Field.COLUMNNAME_Name + "!=? ";
        m_fieldKey = new Query(GetCtx(), X_AD_Browse_Field.Table_Name, whereClause,
                Get_TrxName()).SetParameters(AD_Browse_ID, "Y",
                Name).First<X_AD_Browse_Field>();
        return m_fieldKey;
    }

    /// <summary>Gets the view of the browse.</summary>
    public X_AD_View getAD_View()
    {
        m_view ??= new X_AD_View(GetCtx(), AD_View_ID, Get_TrxName());
        return m_view;
    }

    /// <summary>Before delete.</summary>
    /// <returns><see langword="true"/> if it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        DB.ExecuteUpdate("DELETE FROM AD_Browse_Access WHERE AD_Browse_ID=? ",
                new object?[] { AD_Browse_ID }, Get_TrxName());
        DB.ExecuteUpdate("DELETE FROM AD_Browse_Trl WHERE AD_Browse_ID=? ",
                new object?[] { AD_Browse_ID }, Get_TrxName());
        return true;
    }

    /// <summary>Gets the translated title.</summary>
    public string? getTitle()
    {
        if (m_title is not null)
        {
            return m_title;
        }

        var baseLanguage = Env.IsBaseLanguage(Env.GetCtx(), "AD_Browse");
        var sql = "SELECT Name FROM AD_Browse_Trl WHERE AD_Browse_ID=? AND AD_LANGUAGE=?";
        m_title = baseLanguage ? Name : DB.GetSQLValueStringEx(null, sql,
                AD_Browse_ID, Env.GetAD_Language(Env.GetCtx()));
        return m_title;
    }

    /// <summary>Gets the MBrowse from its ID (cached).</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="AD_Browse_ID">Browse id.</param>
    /// <returns>MBrowse or <see langword="null"/>.</returns>
    public static MBrowse get(IDictionary<string, object?> ctx, int AD_Browse_ID)
    {
        var key = AD_Browse_ID;
        var retValue = s_cache.Get(key);
        if (retValue is not null)
        {
            return retValue;
        }
        //	Get from disk
        s_log.Fine("AD_Browse_ID = " + AD_Browse_ID + " get from disk no cache");
        retValue = new MBrowse(ctx, AD_Browse_ID, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(key, retValue);
        }
        //	Return
        return retValue;
    }

    /// <summary>Duplicates the browse (shallow copy with the transaction cleared).</summary>
    public MBrowse? getDuplicated()
    {
        try
        {
            return (MBrowse)ShallowClone();
        }
        catch (Exception e)
        {
            s_log.Warning("Error " + e.Message);
        }
        //	Default
        return null;
    }
}
