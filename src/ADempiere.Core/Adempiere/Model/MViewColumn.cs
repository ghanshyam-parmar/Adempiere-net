using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Model of a Smart View Column.
/// Line-for-line port of <c>org.adempiere.model.MViewColumn</c> (203 Java lines), Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace (not the folder) follows the Java
/// package.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>viewColumnCacheIds</c> (46), <c>get(MViewDefinition, MColumn)</c>
/// (53-61), the three constructors (72-109), <c>toString</c> (115-120), <c>getAD_Column</c> (125-130), <c>isKey</c>
/// (136-138), <c>isIdentifier</c> (144-146), <c>getAD_Element_ID</c> (153-159), <c>getAD_Reference_ID</c> (165-167),
/// <c>beforeDelete</c> (173-177) and <c>getById</c> (187-202). No Java member is omitted and none is invented.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>CCache&lt;Integer, MViewColumn&gt;</c>
/// → <see cref="CCache{TKey,TValue}"/> of <see cref="int"/>/<see cref="MViewColumn"/>; <c>getCtx()</c>/<c>get_TrxName()</c>
/// /<c>get_ID()</c> → <see cref="PO.GetCtx"/>/<see cref="PO.Get_TrxName"/>/<see cref="PO.GetID"/>;
/// <c>Query.first()</c> → <see cref="Query.First{T}()"/> (the ported query has no <c>firstOnly</c>, so uniqueness is not
/// enforced — as elsewhere in the port); <c>DB.executeUpdate(sql, parameter, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>.</para>
/// <para><b>Absent class — <c>MViewDefinition</c></b> (Java <c>org.adempiere.model.MViewDefinition</c>, not part of the
/// port): <see cref="Get"/> takes the generated <see cref="X_AD_View_Definition"/> row instead of the model, exactly as
/// the ported <see cref="MView"/> already reads the definitions from <see cref="X_AD_View_Definition"/>.
/// <c>viewDefinition.getAD_View_Definition_ID()</c> is the generated
/// <see cref="X_AD_View_Definition.AD_View_Definition_ID"/> property, which is the only member the Java method uses. When
/// <c>MViewDefinition</c> is ported, change the parameter type back and delete this note.</para>
/// <para><b>Absent <see cref="MColumn"/> members</b> (the ported <see cref="MColumn"/> is PO-based and emits no generated
/// properties/accessors for the whole Java <c>X_AD_Column</c>):</para>
/// <list type="bullet">
/// <item><c>column.getAD_Column_ID()</c> → <see cref="PO.GetID()"/> (the <c>AD_Column</c> key column, the same value the
/// generated getter returns).</item>
/// <item><c>column.getName()</c> → <see cref="MColumn.GetName"/>; <c>column.getDescription()</c>,
/// <c>column.getHelp()</c> and <c>column.getEntityType()</c> host no <see cref="MColumn"/> accessor, so they are read
/// through the generic value layer with the <see cref="X_AD_Column"/> column constants (the same technique the ported
/// <c>ExportFormatGenerator</c> uses for <c>column.IsIdentifier</c>).</item>
/// <item><c>column.isIdentifier()</c> → <c>Get_ValueAsBoolean(X_AD_Column.COLUMNNAME_IsIdentifier)</c>: the ported
/// <see cref="MColumn"/> exposes no <c>IsIdentifier()</c> accessor.</item>
/// <item><c>column.getAD_Element_ID()</c> → <c>Get_ValueAsInt(GetColumnIndex(X_AD_Column.COLUMNNAME_AD_Element_ID))</c>:
/// the ported <see cref="MColumn"/> exposes no <c>GetAD_Element_ID()</c> accessor (documented by the ported
/// <c>MBrowseField</c> for the same Java call).</item>
/// <item><c>I_AD_Column column = getAD_Column()</c> → a local typed <see cref="MColumn"/>: the ported
/// <see cref="MColumn"/> does not implement the generated <c>I_AD_Column</c> interface, and both Java statements only use
/// members that <see cref="MColumn"/> provides.</item>
/// </list>
/// <para><b>Getter-only generated column</b>: <c>AD_Column_ID</c> is emitted without a setter on
/// <see cref="X_AD_View_Column"/> (Java's generated <c>setAD_Column_ID</c> is a <c>set_ValueNoCheck</c>), so the
/// assignment in the <see cref="MColumn"/> constructor uses <see cref="PO.Set_ValueOfColumn"/> — the house rule for
/// getter-only columns. Java's <c>setIsActive(true)</c> is the generated Y/N text column written as <c>"Y"</c>.</para>
/// <para><b>Empty Java branches kept</b>: the <c>if (AD_ViewColumn_ID == 0) { }</c> branch of the standard constructor
/// has an empty body in Java; it is kept as an empty block with a comment so the shape of the source stays
/// visible.</para>
/// <para><b>Omitted Java member</b>: <c>serialVersionUID</c> (no Java serialization in the port).</para>
/// <para><b>Rebase note</b>: the compiled <c>MBrowseField</c> and <c>MBrowse</c> currently read and return the generated
/// <see cref="X_AD_View_Column"/> rows and document this class as missing; their <c>m_view_column</c> element type, the
/// <c>getAD_View_Column</c>/<c>getAD_View_Column_ID</c> return types and <see cref="MView.getViewColumns"/> can now be
/// rebased on <see cref="MViewColumn"/> without any persisted-column change.</para>
/// </remarks>
public class MViewColumn : X_AD_View_Column
{
    /// <summary>MColumn (Java <c>private MColumn m_column = null</c>).</summary>
    private MColumn? m_column;

    /// <summary>Static cache (Java <c>private static CCache&lt;Integer, MViewColumn&gt; viewColumnCacheIds</c>).</summary>
    private static readonly CCache<int, MViewColumn> viewColumnCacheIds = new(Table_Name, 30);

    /// <summary>Get View column based on Column (Java <c>get</c>).</summary>
    /// <param name="viewDefinition">view definition (Java's <c>MViewDefinition</c>, absent: generated row).</param>
    /// <param name="column">column.</param>
    /// <returns>View Column, or <see langword="null"/> when not found.</returns>
    public static MViewColumn? Get(X_AD_View_Definition viewDefinition, MColumn column)
    {
        const string WhereClause = COLUMNNAME_AD_View_Definition_ID + "=? AND "
                                   + COLUMNNAME_AD_Column_ID + "=?";

        return new Query(column.GetCtx(), Table_Name, WhereClause, column.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(viewDefinition.AD_View_Definition_ID, column.GetID())
            .First<MViewColumn>();
    }

    /// <summary>MViewColumn Constructor (Java <c>MViewColumn(Properties, int, String)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="adViewColumnId">AD_View_Column_ID.</param>
    /// <param name="trxName">transaction name.</param>
    public MViewColumn(IDictionary<string, object?> ctx, int adViewColumnId, string? trxName)
        : base(ctx, adViewColumnId, trxName)
    {
        if (adViewColumnId == 0)
        {
            //	Java keeps an empty default branch here.
        }
    }

    /// <summary>MViewColumn Constructor (Java <c>MViewColumn(Properties, int)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="adViewColumnId">View Column ID.</param>
    public MViewColumn(IDictionary<string, object?> ctx, int adViewColumnId)
        : this(ctx, adViewColumnId, null)
    {
    }

    /// <summary>get MViewColumn base on MColumn (Java <c>MViewColumn(MColumn)</c>).</summary>
    /// <param name="column">column.</param>
    public MViewColumn(MColumn column)
        : base(column.GetCtx(), 0, column.Get_TrxName())
    {
        Set_ValueOfColumn(COLUMNNAME_AD_Column_ID, column.GetID());
        Name = column.GetName();
        Description = column.Get_ValueAsString(X_AD_Column.COLUMNNAME_Description);
        Help = column.Get_ValueAsString(X_AD_Column.COLUMNNAME_Help);
        IsActive = "Y";
        EntityType = column.Get_ValueAsString(X_AD_Column.COLUMNNAME_EntityType);
    }

    /// <summary>Load Constructor (Java <c>MViewColumn(Properties, ResultSet, String)</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set record.</param>
    /// <param name="trxName">transaction.</param>
    public MViewColumn(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } // MViewColumn

    /// <summary>String representation (Java <c>toString</c>).</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MViewColumn[").Append(GetID())
            .Append("-").Append(Name).Append("]");
        return sb.ToString();
    } // toString

    /// <summary>get MColumn (Java <c>getAD_Column</c>).</summary>
    /// <returns>the column.</returns>
    public MColumn GetAD_Column()
    {
        if (m_column is null)
        {
            m_column = new MColumn(GetCtx(), AD_Column_ID, Get_TrxName());
        }

        return m_column;
    }

    /// <summary>Is Key from MColumn (Java <c>isKey</c>).</summary>
    /// <returns>the key flag of the column.</returns>
    public bool IsKey()
    {
        return GetAD_Column().IsKey();
    }

    /// <summary>Is Identifier (Java <c>isIdentifier</c>).</summary>
    /// <returns>the identifier flag of the column.</returns>
    public bool IsIdentifier()
    {
        return GetAD_Column().Get_ValueAsBoolean(X_AD_Column.COLUMNNAME_IsIdentifier);
    }

    /// <summary>get AD Element ID (Java <c>getAD_Element_ID</c>).</summary>
    /// <returns>int AD Element ID.</returns>
    public int GetAD_Element_ID()
    {
        MColumn column = GetAD_Column();
        if (column is not null)
        {
            return column.Get_ValueAsInt(column.GetColumnIndex(X_AD_Column.COLUMNNAME_AD_Element_ID));
        }

        return 0;
    }

    /// <summary>get AD Reference (Java <c>getAD_Reference_ID</c>).</summary>
    /// <returns>AD_Reference_ID.</returns>
    public int GetAD_Reference_ID()
    {
        return GetAD_Column().GetAD_Reference_ID();
    }

    /// <summary>Before Delete (Java <c>beforeDelete</c>).</summary>
    /// <returns><see langword="true"/> if it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        DB.ExecuteUpdate("DELETE FROM AD_View_Column_Trl WHERE AD_View_Column_ID=? ",
            new object?[] { AD_View_Column_ID }, Get_TrxName());
        return true;
    } //	beforeDelete

    /// <summary>Get/Load View Column [CACHED] (Java <c>getById</c>).</summary>
    /// <param name="ctx">context.</param>
    /// <param name="viewColumnId">view column id.</param>
    /// <param name="trxName">transaction name.</param>
    /// <returns>view column or <see langword="null"/>.</returns>
    public static MViewColumn? GetById(IDictionary<string, object?> ctx, int viewColumnId, string? trxName)
    {
        if (viewColumnId <= 0)
        {
            return null;
        }

        MViewColumn? viewColumn = viewColumnCacheIds.Get(viewColumnId);
        if (viewColumn is not null && viewColumn.GetID() > 0)
        {
            return viewColumn;
        }

        viewColumn = new Query(ctx, Table_Name, COLUMNNAME_AD_View_Column_ID + "=?", trxName)
            .SetParameters(viewColumnId)
            .First<MViewColumn>();
        if (viewColumn is not null && viewColumn.GetID() > 0)
        {
            viewColumnCacheIds.Put(viewColumn.GetID(), viewColumn);
        }

        return viewColumn;
    }
}
