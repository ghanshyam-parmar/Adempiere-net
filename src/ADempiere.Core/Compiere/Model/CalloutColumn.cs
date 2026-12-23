using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Column callout — fills the column definition from the selected <c>AD_Element</c>.
/// Line-for-line port of <c>org.adempiere.model.CalloutColumn</c> (45 Java lines), Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Compiere.Model"/> (the port keeps the class in the
/// <c>Compiere.Model</c> namespace shared by the other callouts; the Java package differs only because the file was
/// contributed to <c>org.adempiere.model</c>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the <c>element</c>
/// method named by the <c>AD_Column.Callout</c> string dispatches to <see cref="Element"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><b>Bean wrapper</b>: Java writes
/// <c>I_AD_Column column = GridTabWrapper.create(mTab, I_AD_Column.class)</c> and passes that bean to
/// <c>MColumn.setAD_Column</c>. The ported <see cref="Adempiere.Model.GridTabWrapper"/> is a dispatch proxy whose
/// invocation handler still resolves the Java accessor names (<c>getColumnName</c>/<c>setColumnName</c>), while the
/// generated interfaces expose C# properties (<c>get_ColumnName</c>/<c>set_ColumnName</c>), so wrapping the tab would not
/// reach the columns. <see cref="SetAD_Column"/> therefore performs the same reads/writes directly through
/// <see cref="GridTab.GetValue(string?)"/>/<see cref="GridTab.SetValue(string?, object?)"/> on the generated
/// <see cref="I_AD_Column"/> column-name constants — exactly the delegation the wrapper performs.</description></item>
/// <item><description><c>Integer AD_Element_ID = (Integer)value</c> → <c>value as int?</c>: the Java cast NPEs on a null
/// value, while the Java guard (<c>null</c> or <c>&lt;= 0</c>) already treats it as "nothing selected"; the port keeps
/// the guard without the NPE.</description></item>
/// <item><description><c>MColumn.setAD_Column(ctx, column, trxName)</c> is not a member of the ported
/// <see cref="MColumn"/> (its slice covers identity, naming, display type and DDL only), so
/// <see cref="SetAD_Column"/> reproduces the Java static method verbatim over the tab; it uses only ported members:
/// <see cref="MTable.Get"/>/<see cref="MTable.GetTableID"/>/<see cref="MTable.GetEntityType"/>,
/// <see cref="M_Element"/>, <see cref="DisplayType"/> and the <see cref="I_AD_Column"/> column names.</description></item>
/// <item><description><c>MTable.ENTITYTYPE_Dictionary</c> is not declared by the ported <see cref="MTable"/> (Java
/// inherits the protected constant <c>"D"</c> from <c>PO</c>), so it is redeclared privately with the identical
/// value.</description></item>
/// <item><description><c>column.getAD_Table()</c> → <c>MTable.Get(ctx, AD_Table_ID)</c>: the Java bean resolves the
/// referenced table from that same id column, so the id is read from the tab and resolved through the ported
/// <see cref="MTable"/> cache.</description></item>
/// <item><description><c>AdempiereException</c> → <see cref="AdempiereException"/> (namespace
/// <c>Adempiere.Exceptions</c>); <c>Util.isEmpty</c> → <c>global::Compiere.Util.Util.IsEmpty</c>;
/// <c>String.replace("_ID", "")</c> → <see cref="string.Replace(string,string,StringComparison)"/> with
/// <see cref="StringComparison.Ordinal"/> (Java's <c>String.replace</c> is ordinal and replaces every occurrence).
/// Java's <c>element.getColumnName().replace(...)</c> would NPE on a null column name; the port falls back to
/// <c>""</c>.</description></item>
/// <item><description><b>Return value</b>: Java's <c>setAD_Column</c> returns the same <c>I_AD_Column</c> bean; its only
/// caller discards it, so <see cref="SetAD_Column"/> is <see langword="void"/> (no unused return value).</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Stage20</c> and then flattened by the
/// workspace's stage integration into <c>Compiere/Model</c>, so this file is part of the compiled project.</para>
/// </remarks>
public class CalloutColumn : CalloutEngine
{
    /// <summary>Entity type <c>D</c> — dictionary maintained (Java <c>MTable.ENTITYTYPE_Dictionary</c>).</summary>
    private const string ENTITYTYPE_Dictionary = "D";

    /// <summary>
    /// Element — fills the column definition from the selected element (Java <c>element</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value (the <c>AD_Element_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Element(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var adElementId = value as int?;
        if (adElementId is not { } elementId || elementId <= 0)
        {
            return "";
        }

        SetAD_Column(ctx, mTab, null);
        return "";
    }

    /// <summary>
    /// Sets the column defaults from the selected element (port of
    /// <c>MColumn.setAD_Column(Properties, I_AD_Column, String)</c>, FR [ 3426134 ]).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="mTab">Model tab holding the <c>AD_Column</c> row.</param>
    /// <param name="trxName">Transaction name.</param>
    /// <exception cref="AdempiereException">The table of the column has no entity type.</exception>
    private static void SetAD_Column(IDictionary<string, object?> ctx, GridTab mTab, string? trxName)
    {
        var adTableId = mTab.GetValue(I_AD_Column.COLUMNNAME_AD_Table_ID) as int? ?? 0;
        var table = MTable.Get(ctx, adTableId)!;
        var adElementId = mTab.GetValue(I_AD_Column.COLUMNNAME_AD_Element_ID) as int? ?? 0;
        var element = new M_Element(ctx, adElementId, trxName);
        if (element.AD_Reference_ID == DisplayType.ID)
        {
            var columnName = (table.GetTableName() ?? "") + "_ID";
            var tableDir = element.ColumnName?.Replace("_ID", "", StringComparison.Ordinal) ?? "";
            if (columnName != element.ColumnName && MTable.GetTableID(tableDir) > 0)
            {
                mTab.SetValue(I_AD_Column.COLUMNNAME_AD_Reference_ID, DisplayType.TableDir);
            }
        }

        var entityType = table.GetEntityType();
        if (entityType is null)
        {
            throw new AdempiereException("@EntityType@ @@AD_Table_ID@ @NotFound@");
        }

        if (entityType != ENTITYTYPE_Dictionary)
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_EntityType, entityType);
        }

        if (global::Compiere.Util.Util.IsEmpty(mTab.GetValue(I_AD_Column.COLUMNNAME_ColumnName) as string))
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_ColumnName, element.ColumnName);
        }

        if ((mTab.GetValue(I_AD_Column.COLUMNNAME_FieldLength) as int? ?? 0) <= 0)
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_FieldLength, element.FieldLength);
        }

        if ((mTab.GetValue(I_AD_Column.COLUMNNAME_AD_Reference_ID) as int? ?? 0) <= 0)
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_AD_Reference_ID, element.AD_Reference_ID);
        }

        if ((mTab.GetValue(I_AD_Column.COLUMNNAME_AD_Reference_Value_ID) as int? ?? 0) <= 0)
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_AD_Reference_Value_ID, element.AD_Reference_Value_ID);
        }

        if (global::Compiere.Util.Util.IsEmpty(mTab.GetValue(I_AD_Column.COLUMNNAME_Name) as string))
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_Name, element.Name);
        }

        if (global::Compiere.Util.Util.IsEmpty(mTab.GetValue(I_AD_Column.COLUMNNAME_Description) as string))
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_Description, element.Description);
        }

        if (global::Compiere.Util.Util.IsEmpty(mTab.GetValue(I_AD_Column.COLUMNNAME_Help) as string))
        {
            mTab.SetValue(I_AD_Column.COLUMNNAME_Help, element.Help);
        }
    }
}
