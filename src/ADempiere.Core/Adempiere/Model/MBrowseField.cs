using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// Model for a Browse Field (Smart Browser).
/// Line-for-line port of <c>org.adempiere.model.MBrowseField</c> (318 Java lines), Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage15</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Stage15\**\*.cs</c> from compilation, so this file is staged rather than built. The physical folder
/// is shared with the <c>Compiere.Model</c> files of the same batch; the namespace (not the folder) follows the Java
/// package.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="System.Text.StringBuilder"/>; <c>java.lang.String</c> → <see cref="string"/>?;
/// <c>Util.isEmpty</c> → <see cref="global::Compiere.Util.Util.IsEmpty(string?)"/>; the inherited Java <c>log</c> field
/// → the private <see cref="s_log"/> logger (the ported <see cref="PO"/> has no protected instance logger);
/// <c>serialVersionUID</c> is omitted (no Java serialization in the port).</para>
/// <para><b>Absent class — <c>MViewColumn</c></b> (Java <c>org.adempiere.model.MViewColumn</c>, not part of the port):
/// <see cref="getAD_View_Column"/> returns the generated <see cref="X_AD_View_Column"/> row instead, and the
/// <c>MViewColumn</c> methods that are not generated columns are recovered from the referenced
/// <see cref="Compiere.Model.MColumn"/>:</para>
/// <list type="bullet">
/// <item><c>MViewColumn.getAD_Column()</c> → <c>MColumn.Get(ctx, AD_View_Column_ID)</c> (see <see cref="GetAD_Column"/>).</item>
/// <item><c>MViewColumn.getAD_Element_ID()</c> → <c>MColumn.Get_ValueAsInt(AD_Element_ID)</c> because the ported
/// <see cref="Compiere.Model.MColumn"/> exposes no <c>GetAD_Element_ID()</c> accessor (the column is read through the
/// generic <see cref="PO"/> accessor, as elsewhere in the port).</item>
/// <item><c>MViewColumn.getAD_Reference_ID()</c> → <c>MColumn.GetAD_Reference_ID()</c>;
/// <c>MViewColumn.isIdentifier()</c> → <c>MColumn.Get_ValueAsBoolean("IsIdentifier")</c> (the ported
/// <see cref="Compiere.Model.MColumn"/> exposes no <c>IsIdentifier()</c> accessor); <c>getAD_View_Column_ID()</c>,
/// <c>getColumnName()</c>, <c>getColumnSQL()</c>, <c>getName()</c>/<c>getDescription()</c>/<c>getHelp()</c> are the
/// generated <see cref="X_AD_View_Column"/> properties.</item>
/// <item>When <c>MViewColumn</c>/<c>MViewDefinition</c> are ported, change the parameter type of the two-argument
/// constructor and of <see cref="get"/> back to <c>MViewColumn</c> and delete this note.</item>
/// </list>
/// <para><b>Generated getter/setter mapping</b>: Java's <c>getName()</c>, <c>getDescription()</c>, <c>getHelp()</c>,
/// <c>isDisplayed()</c>, <c>isReadOnly()</c>, <c>isMandatory()</c>, <c>isKey()</c>, <c>isRange()</c>, … are properties on
/// the generated <see cref="X_AD_Browse_Field"/>; the <c>Y</c>/<c>N</c> flags are therefore read as
/// <c>field.IsXxx == "Y"</c>/<c>"N"</c> and written with the equivalent <c>"Y"</c>/<c>"N"</c> strings. The three
/// overridden translation getters of the Java class (<c>getName</c>/<c>getDescription</c>/<c>getHelp</c>) become
/// <see cref="GetName"/>/<see cref="GetDescription"/>/<see cref="GetHelp"/> (C# properties of the generated base class
/// are not virtual).</para>
/// <para><b>Other substitutions</b>: <c>Query.first()</c> → <see cref="Query.First{T}()"/> (the ported query has no
/// <c>firstOnly</c>, uniqueness is not enforced — as elsewhere in the port); <c>Query.firstIdOnly()</c> → the first
/// element of <see cref="Query.GetIDsAsList"/> or <c>-1</c> when nothing matches (the Java contract minus the
/// "more than one record" exception, which the port never raises); <c>DB.executeUpdate(sql, trxName)</c> →
/// <see cref="DB.ExecuteUpdate(string,IReadOnlyList{object?}?,string?,int)"/>; <c>field.getAD_Val_Rule().getCode()</c> →
/// <c>MValRule.Get(ctx, AD_Val_Rule_ID).Code</c> because the generated class only exposes the foreign-key column;
/// <c>super.clone()</c> → <see cref="PO.ShallowClone"/>; <c>env.getAD_Language(getCtx())</c> →
/// <see cref="Env.GetAD_Language(IDictionary{string,object?}?)"/>; <c>valueObject.initFinish()</c> →
/// <see cref="GridFieldVO.InitFinish"/>.</para>
/// <para><b>Null normalization</b>: the <see cref="GridFieldVO"/> target fields are non-nullable
/// <see cref="string"/>, so JDBC/dictionary <c>null</c> is normalized to <c>""</c> on assignment (the same rule as
/// <see cref="GridFieldVO"/> itself). Java's <c>StringBuffer.append(null)</c> wrote the text <c>"null"</c> while
/// <see cref="System.Text.StringBuilder"/> writes nothing; only the diagnostic <see cref="ToString"/> text is affected,
/// and it never receives a null id/name in practice.</para>
/// <para><b>Omitted Java members</b>: <c>serialVersionUID</c>. The Java <c>CloneNotSupportedException</c> catch in
/// <see cref="getDuplicated"/> is kept as a catch-all because the CLR clone cannot fail (same rule as
/// <c>MBrowse.getDuplicated</c>).</para>
/// <para><b>Rebase note</b>: the compiled <c>MBrowse</c>, <c>ASPUtil</c>, <c>BrowserRow</c> and
/// <c>BrowseElementHandler</c> currently read the generated <see cref="X_AD_Browse_Field"/> rows and document this
/// class as missing; their element types, the <c>getField</c>/<c>getFieldKey</c> return types and
/// <c>ASPUtil</c>'s <c>GetBrowseRow</c>/<c>GetBrowseFields</c> family can now be rebased on
/// <see cref="MBrowseField"/> without any persisted-column change.</para>
/// </remarks>
public class MBrowseField : X_AD_Browse_Field
{
    /// <summary>Prefix of the context table alias of the browse field.</summary>
    private const string CONTEXT_TABLE_PREFIX = "Table_";

    /// <summary>Optional Column Name for Save Selection.</summary>
    private string? columnNameForSelection;

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MBrowseField));

    /// <summary>Element.</summary>
    private M_Element? m_element;

    /// <summary>View column (generated <see cref="X_AD_View_Column"/>; Java's <c>MViewColumn</c>).</summary>
    private X_AD_View_Column? m_view_column;

    /// <summary>Returns the column name used to save the selection.</summary>
    /// <returns>the column name for selection.</returns>
    public string? getColumnNameForSelection()
    {
        if (!global::Compiere.Util.Util.IsEmpty(columnNameForSelection))
        {
            return columnNameForSelection;
        }

        //	Default
        return getAD_View_Column().ColumnName;
    }

    /// <summary>Sets the column name used to save the selection.</summary>
    /// <param name="columnNameForSelection">the columnNameForSelection to set.</param>
    public void setColumnNameForSelection(string? columnNameForSelection)
        => this.columnNameForSelection = columnNameForSelection;

    /// <summary>Creates a grid field value object for a browse field.</summary>
    /// <param name="field">browse field.</param>
    /// <param name="windowNo">window number.</param>
    /// <returns>the grid field.</returns>
    public static GridField createGridFieldVO(MBrowseField field, int windowNo)
    {
        GridFieldVO valueObject = GridFieldVO.CreateStdField(field.GetCtx(), windowNo, 0, 0, 0, false, false, false);
        //
        string uniqueName = field.getAD_View_Column().ColumnName ?? "";
        valueObject.isProcess = true;
        valueObject.IsDisplayed = field.IsDisplayed == "Y";
        valueObject.IsReadOnly = field.IsReadOnly == "Y";
        valueObject.IsUpdateable = true;
        valueObject.WindowNo = windowNo;
        //	BR [ 318 ]
        if (field.getAD_View_Column().AD_Column_ID > 0)
        {
            MColumn adColumn = GetAD_Column(field.getAD_View_Column());
            valueObject.ColumnName = adColumn.GetColumnName() ?? "";
            valueObject.AD_Column_ID = field.getAD_View_Column().AD_Column_ID;
            valueObject.AD_Table_ID = adColumn.GetAD_Table_ID();
        }
        else
        {
            valueObject.ColumnName = field.getAD_View_Column().ColumnSQL ?? "";
        }

        //	Add Alias
        //	BR [ 340 ]
        valueObject.ColumnNameAlias = CONTEXT_TABLE_PREFIX + uniqueName;
        //
        valueObject.displayType = field.AD_Reference_ID;
        valueObject.AD_Reference_Value_ID = field.AD_Reference_Value_ID;
        valueObject.IsMandatory = field.IsMandatory == "Y";
        valueObject.IsAlwaysUpdateable = false;
        valueObject.IsKey = field.IsKey == "Y";
        valueObject.DefaultValue = field.DefaultValue ?? "";
        valueObject.DefaultValue2 = field.DefaultValue2 ?? "";
        valueObject.InfoFactoryClass = field.InfoFactoryClass;
        valueObject.FieldLength = field.FieldLength;
        valueObject.ReadOnlyLogic = field.ReadOnlyLogic ?? "";
        valueObject.DisplayLogic = field.DisplayLogic ?? "";
        valueObject.VFormat = field.VFormat ?? "";
        valueObject.ValueMin = field.ValueMin ?? "";
        valueObject.ValueMax = field.ValueMax ?? "";
        valueObject.ValidationCode = MValRule.Get(field.GetCtx(), field.AD_Val_Rule_ID).Code ?? "";
        valueObject.IsRange = field.IsRange == "Y";
        try
        {
            valueObject.Description = field.GetDescription() ?? "";
        }
        catch (ArgumentException)
        {
            valueObject.Description = (string?)field.Get_Value("Description") ?? "";
        }

        if (field.getAD_View_Column().AD_Column_ID <= 0 && field.IsReadOnly == "Y")
        {
            valueObject.ColumnSQL = uniqueName;
        }

        valueObject.Help = uniqueName;
        try
        {
            valueObject.Header = field.GetName() ?? "";
        }
        catch (ArgumentException)
        {
            valueObject.Header = (string?)field.Get_Value("Name") ?? "";
        }

        valueObject.Callout = field.Callout ?? "";
        valueObject.InitFinish();

        GridField gridField = new GridField(valueObject);
        if (gridField.IsLookup())
        {
            gridField.LookupLoadComplete();
        }

        if (!gridField.IsReadOnly())
        {
            object? defaultObject = gridField.GetDefault();
            gridField.SetValue(defaultObject, true);
        }

        return gridField;
    }

    /// <summary>Gets the browse field based on the view column.</summary>
    /// <param name="browse">browse.</param>
    /// <param name="column">view column (generated row; Java takes an <c>MViewColumn</c>).</param>
    /// <returns>the browse field or <see langword="null"/>.</returns>
    public static MBrowseField? get(MBrowse browse, X_AD_View_Column column)
    {
        string whereClause = MBrowseField.COLUMNNAME_AD_Browse_ID + "=? AND "
                             + MBrowseField.COLUMNNAME_AD_View_Column_ID + "=?";
        return new Query(column.GetCtx(), MBrowseField.Table_Name, whereClause,
                column.Get_TrxName())
            .SetOnlyActiveRecords(true)
            .SetParameters(browse.AD_Browse_ID,
                column.AD_View_Column_ID)
            .First<MBrowseField>();
    }

    /// <summary>Gets the browse field id by column name.</summary>
    /// <param name="browse">browse.</param>
    /// <param name="columnName">column name.</param>
    /// <returns>the browse field id or <c>-1</c>.</returns>
    public static int getIdByColumnName(MBrowse browse, string columnName)
    {
        string whereClause = MBrowseField.COLUMNNAME_AD_Browse_ID + "=? AND EXISTS (SELECT 1 FROM AD_View_Column vc WHERE vc.AD_View_Column_ID=AD_Browse_Field.AD_View_Column_ID AND vc.ColumnName=?)";
        List<int> ids = new Query(browse.GetCtx(), MBrowseField.Table_Name, whereClause,
                browse.Get_TrxName())
            .SetParameters(browse.AD_Browse_ID, columnName)
            .GetIDsAsList();
        return ids.Count > 0 ? ids[0] : -1;
    }

    /// <summary>Browse Field Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_SmartBrowseField_ID">browse field id.</param>
    /// <param name="trxName">transaction name.</param>
    public MBrowseField(IDictionary<string, object?> ctx, int AD_SmartBrowseField_ID,
        string? trxName)
        : base(ctx, AD_SmartBrowseField_ID, trxName)
    {
        if (AD_SmartBrowseField_ID == 0)
        {
            //	Java keeps an empty default branch here.
        }
    }

    /// <summary>Browse Field Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_SmartBrowseField_ID">browse field id.</param>
    public MBrowseField(IDictionary<string, object?> ctx, int AD_SmartBrowseField_ID)
        : this(ctx, AD_SmartBrowseField_ID, null)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MBrowseField(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>Creates a browse field from a view column.</summary>
    /// <param name="browse">browse.</param>
    /// <param name="column">view column (generated row; Java takes an <c>MViewColumn</c>).</param>
    public MBrowseField(MBrowse browse, X_AD_View_Column column)
        : base(browse.GetCtx(), 0, browse.Get_TrxName())
    {
        Set_ValueOfColumn("AD_Browse_ID", browse.AD_Browse_ID);
        if (column.GetID() > 0)
        {
            AD_View_Column_ID = column.AD_View_Column_ID;
        }

        MColumn adColumn = GetAD_Column(column);
        if (adColumn.Get_ValueAsInt(adColumn.GetColumnIndex("AD_Element_ID")) > 0)
        {
            AD_Element_ID = adColumn.Get_ValueAsInt(adColumn.GetColumnIndex("AD_Element_ID"));
            AD_Reference_ID = adColumn.GetAD_Reference_ID();
            AD_Reference_Value_ID = adColumn.GetAD_Reference_Value_ID();
            FieldLength = adColumn.GetFieldLength();
        }

        Name = column.Name;
        Description = column.Description;
        Help = column.Help;
        SetIsActive(true);
        IsIdentifier = adColumn.Get_ValueAsBoolean("IsIdentifier") ? "Y" : "N";
        IsRange = "N";
        IsQueryCriteria = "N";
        IsKey = "N";
        IsDisplayed = "Y";
        m_view_column = column;
    }

    /// <summary>Before Delete.</summary>
    /// <returns><see langword="true"/> if it can be deleted.</returns>
    protected override bool BeforeDelete()
    {
        DB.ExecuteUpdate("DELETE FROM AD_Browse_Field_Trl WHERE AD_Browse_Field_ID=? ",
            new object?[] { AD_Browse_Field_ID }, Get_TrxName());
        return true;
    }	//	beforeDelete

    /// <summary>Gets the element.</summary>
    /// <returns>element.</returns>
    public M_Element getElement()
    {
        if (m_element is null)
        {
            m_element = new M_Element(GetCtx(), AD_Element_ID,
                Get_TrxName());
        }

        return m_element;
    }

    /// <summary>Gets the view column (generated row; Java's <c>MViewColumn</c>).</summary>
    /// <returns>view column.</returns>
    public X_AD_View_Column getAD_View_Column()
    {
        if (m_view_column is null)
        {
            m_view_column = new X_AD_View_Column(GetCtx(), AD_View_Column_ID,
                Get_TrxName());
        }

        return m_view_column;
    }

    /// <summary>Returns a string representation of the browse field.</summary>
    /// <returns>info.</returns>
    public override string ToString()
        => new StringBuilder("MSmartBrowseField")
            .Append(GetID()).Append("-").Append(GetName()).Append("]").ToString();

    /// <summary>Returns the translated name.</summary>
    /// <returns>name.</returns>
    public string? GetName() => Get_Translation(COLUMNNAME_Name, Env.GetAD_Language(GetCtx()));

    /// <summary>Returns the translated description.</summary>
    /// <returns>description.</returns>
    public string? GetDescription() => Get_Translation(COLUMNNAME_Description, Env.GetAD_Language(GetCtx()));

    /// <summary>Returns the translated help text.</summary>
    /// <returns>help.</returns>
    public string? GetHelp() => Get_Translation(COLUMNNAME_Help, Env.GetAD_Language(GetCtx()));

    /// <summary>Duplicates the browse field.</summary>
    /// <returns>the duplicate, or <see langword="null"/>.</returns>
    public MBrowseField? getDuplicated()
    {
        try
        {
            return (MBrowseField)ShallowClone();
        }
        catch (Exception e)
        {
            s_log.Warning("Error " + e.Message);
        }

        //	Default
        return null;
    }

    /// <summary>
    /// Returns the <see cref="MColumn"/> of a view column (Java <c>MViewColumn.getAD_Column()</c>).
    /// </summary>
    /// <param name="viewColumn">view column.</param>
    /// <returns>the referenced column, or an empty <see cref="MColumn"/> for id <c>0</c>.</returns>
    private static MColumn GetAD_Column(X_AD_View_Column viewColumn)
        => MColumn.Get(viewColumn.GetCtx(), viewColumn.AD_Column_ID);
}
