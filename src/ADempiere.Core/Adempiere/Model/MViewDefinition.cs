using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Model for a Smart View definition (the join/table rows of a view).
/// Line-for-line port of <c>org.adempiere.model.MViewDefinition</c> (187 Java lines), Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of the same batch; the namespace
/// (not the folder) follows the Java package.</para>
/// <para><b>Ported members</b> (Java line ranges): <c>get(Properties, int)</c> (53-68), the three constructors (87-113),
/// <c>toString</c> (119-124), <c>getAD_View</c> (130-136), <c>getAD_Table</c> (143-149), <c>getSelectClause</c>
/// (151-159), <c>getEntityAttributes</c> (166-173) and <c>getADViewColumns</c> (180-186).</para>
/// <para><b>Base class</b>: Java <c>extends X_AD_View_Definition</c> (the generated row from
/// <c>org.adempiere.core.domains.models</c>); the ported generated <see cref="X_AD_View_Definition"/> is the base, so
/// <c>Table_Name</c> and the <c>COLUMNNAME_*</c> constants are inherited unchanged. The Java generated getters used by
/// the class become the generated properties: <c>getAD_View_Definition_ID()</c> →
/// <see cref="X_AD_View_Definition.AD_View_Definition_ID"/>, <c>getAD_View_ID()</c> →
/// <see cref="X_AD_View_Definition.AD_View_ID"/>, <c>getAD_Table_ID()</c> →
/// <see cref="X_AD_View_Definition.AD_Table_ID"/>, <c>getTableAlias()</c> →
/// <see cref="X_AD_View_Definition.TableAlias"/>, <c>get_ID()</c> → <see cref="PO.GetID"/>.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>java.util.List</c> →
/// <see cref="List{T}"/>; <c>CCache&lt;Integer, MViewDefinition&gt;</c> →
/// <see cref="CCache{TKey,TValue}"/> of <see cref="int"/>/<see cref="MViewDefinition"/> (<c>get/put</c> →
/// <c>Get/Put</c>); <c>Query.list()</c> → <see cref="Query.List{T}()"/>; <c>MColumn.COLUMNNAME_AD_Table_ID</c>,
/// <c>MViewColumn.COLUMNNAME_AD_View_Definition_ID</c> and <c>Table_Name</c> are the constants inherited from the
/// generated base classes of the ported models.</para>
/// <para><b>Generated relation getters</b> (the ported generated rows expose the foreign-key columns only, not Java's
/// <c>getX()</c> loaders):</para>
/// <list type="bullet">
/// <item><c>super.getAD_View()</c> (the generated <c>MView</c> load by <c>AD_View_ID</c>) → a fresh
/// <see cref="MView"/> load with the same id, cached in <c>m_view</c> exactly where Java caches it.</item>
/// <item><c>MTable.get(getCtx(), getAD_Table_ID())</c> → <see cref="MTable.Get(IDictionary{string,object?},int)"/>. The
/// generated Java getter declares a non-null <c>MTable</c>; the ported <see cref="MTable.Get"/> returns
/// <see langword="null"/> when the dictionary row is missing, so <see cref="GetAD_Table"/> is declared nullable and
/// documents that difference. No member of this class calls it.</item>
/// </list>
/// <para><b>Absent classes</b>: none — both <see cref="MView"/> and <see cref="MViewColumn"/> are ported (the latter into
/// <c>Adempiere\Model</c>), so the Java return types are kept as they are.</para>
/// <para><b>Omitted Java members</b>: <c>serialVersionUID</c> (no Java serialization in the port) and the
/// <c>private static CLogger s_log = CLogger.getCLogger(MViewDefinition.class)</c> field, which no member of the Java
/// class reads (the same rule that drops the dead <c>MView.s_log</c>).</para>
/// <para><b>Empty Java branch kept</b>: the <c>if (AD_View_Definition_ID == 0) { }</c> branch of the standard constructor
/// has an empty body in Java; it is kept as an empty block with a comment so the shape of the source stays
/// visible.</para>
/// <para><b>Rebase note</b>: the compiled <see cref="MView"/>, <see cref="MViewColumn"/>, <c>MBrowseField</c> and the
/// <c>CreateViewColumn</c> process currently read the generated <see cref="X_AD_View_Definition"/> rows and carry private
/// replicas of <c>getEntityAttributes()</c>/<c>getSelectClause()</c> because this class was missing. They can now be
/// rebased on <see cref="MViewDefinition"/> without changing any persisted column.</para>
/// </remarks>
public class MViewDefinition : X_AD_View_Definition
{
    /// <summary>Cache (Java <c>private static CCache&lt;Integer, MViewDefinition&gt; s_cache</c>).</summary>
    private static readonly CCache<int, MViewDefinition> s_cache = new(Table_Name, 100);

    /// <summary>Parent view (Java <c>private MView m_view = null</c>).</summary>
    private MView? m_view;

    /// <summary>Join table (Java <c>private MTable m_table = null</c>).</summary>
    private MTable? m_table;

    /// <summary>
    /// Get view definition (Java <c>get(Properties ctx, int AD_View_Definition_ID)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_View_Definition_ID">view definition id.</param>
    /// <returns>the cached definition, or <see langword="null"/> when the id is not positive or no row is loaded.</returns>
    public static MViewDefinition? Get(IDictionary<string, object?> ctx, int AD_View_Definition_ID)
    {
        if (AD_View_Definition_ID <= 0)
        {
            return null;
        }
        //
        MViewDefinition? definition = s_cache.Get(AD_View_Definition_ID);
        if (definition is not null)
        {
            return definition;
        }
        //
        definition = new MViewDefinition(ctx, AD_View_Definition_ID, null);
        if (definition.GetID() == AD_View_Definition_ID)
        {
            s_cache.Put(AD_View_Definition_ID, definition);
        }
        else
        {
            definition = null;
        }
        return definition;
    }

    /// <summary>
    /// MViewDefinition Constructor (Java <c>MViewDefinition(Properties, int, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_View_Definition_ID">view definition id.</param>
    /// <param name="trxName">transaction name.</param>
    public MViewDefinition(IDictionary<string, object?> ctx, int AD_View_Definition_ID,
        string? trxName)
        : base(ctx, AD_View_Definition_ID, trxName)
    {
        if (AD_View_Definition_ID == 0)
        {
            //	Java keeps an empty default branch here.
        }
    }

    /// <summary>
    /// MViewDefinition Constructor (Java <c>MViewDefinition(Properties, int)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_View_Definition_ID">view definition id.</param>
    public MViewDefinition(IDictionary<string, object?> ctx, int AD_View_Definition_ID)
        : this(ctx, AD_View_Definition_ID, null)
    {
    }

    /// <summary>
    /// Load Constructor (Java <c>MViewDefinition(Properties, ResultSet, String)</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set record.</param>
    /// <param name="trxName">transaction.</param>
    public MViewDefinition(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } // MViewDefinition

    /// <summary>
    /// String representation (Java <c>toString</c>).
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MViewDefinition[").Append(GetID())
            .Append("-").Append("").Append("]");
        return sb.ToString();
    } // toString

    /// <summary>
    /// Get Parent View (Java <c>getAD_View</c>).
    /// </summary>
    /// <returns>the parent view.</returns>
    /// <remarks>Java calls the generated <c>super.getAD_View()</c>; the ported generated row exposes only
    /// <c>AD_View_ID</c>, so the same record is loaded with <see cref="MView"/> and cached in the Java field.</remarks>
    public MView GetAD_View()
    {
        if (m_view is null)
        {
            m_view = new MView(GetCtx(), AD_View_ID, Get_TrxName());
        }

        return m_view;
    }

    /// <summary>
    /// Get Parent View's table (Java <c>getAD_Table</c>).
    /// </summary>
    /// <returns>the table, or <see langword="null"/> when the dictionary has no such table row.</returns>
    public MTable? GetAD_Table()
    {
        if (m_table is null)
        {
            m_table = MTable.Get(GetCtx(), AD_Table_ID);
        }

        return m_table;
    }

    /// <summary>
    /// Returns the comma-separated select list of the definition (Java <c>getSelectClause</c>).
    /// </summary>
    /// <returns>the select clause.</returns>
    public string GetSelectClause()
    {
        var selectClause = new StringBuilder();
        List<MColumn> atts = GetEntityAttributes();
        foreach (MColumn attr in atts)
        {
            selectClause.Append(TableAlias).Append(attr.GetColumnName())
                .Append(",");
        }
        return selectClause.ToString();
    }

    /// <summary>
    /// Get List MColumn (Java <c>getEntityAttributes</c>).
    /// </summary>
    /// <returns>the table columns that do not have a view column yet.</returns>
    public List<MColumn> GetEntityAttributes()
    {
        const string WhereClause = MColumn.COLUMNNAME_AD_Table_ID + "=? AND NOT EXISTS(SELECT 1 FROM AD_View_Column "
                                   + "WHERE AD_View_Column.AD_Column_ID=AD_Column.AD_Column_ID AND AD_View_Column.AD_View_Definition_ID=?)";

        return new Query(GetCtx(), MColumn.Table_Name, WhereClause,
                Get_TrxName()).SetParameters(AD_Table_ID, AD_View_Definition_ID)
            .SetOnlyActiveRecords(true).List<MColumn>();
    }

    /// <summary>
    /// Get List View Column (Java <c>getADViewColumns</c>).
    /// </summary>
    /// <returns>the view columns of this definition.</returns>
    public List<MViewColumn> GetADViewColumns()
    {
        const string WhereClause = MViewColumn.COLUMNNAME_AD_View_Definition_ID
                                   + "=?";

        return new Query(GetCtx(), MViewColumn.Table_Name, WhereClause,
            Get_TrxName()).SetParameters(AD_View_Definition_ID).List<MViewColumn>();
    }
}
