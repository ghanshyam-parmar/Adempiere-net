using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Model;

/// <summary>
/// CalloutParameter Callout.
/// Line-for-line port of <c>org.adempiere.model.CalloutParameter</c> (84 Java lines), Java package
/// <c>org.adempiere.model</c> -> C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere/Model/Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Staging\**\*.cs</c> from compilation, so this file is staged rather than built. The physical
/// folder is shared by the <c>Compiere.Model</c>, <c>Adempiere.Model</c> and <c>Adempiere.Eevolution.Model</c> files of
/// this batch; the namespace (not the folder) follows the Java package.</para>
/// <para><b>Base class</b>: Java <c>extends CalloutEngine</c>; the ported <see cref="CalloutEngine"/> is the base, so
/// the <c>element</c> method recorded on <c>AD_Column.Callout</c> dispatches to <see cref="Element"/> (Java
/// lowerCamelCase -> port PascalCase).</para>
/// <para><b>Ported dependencies</b>: <c>GridTabWrapper</c> (Adempiere.Model), the generated
/// <c>I_AD_Process_Para</c> interface (Adempiere.Core.Domains.Models), <c>MTable</c> (Compiere.Model),
/// <c>MProcess</c> (Compiere.Model.Process), <c>M_Element</c> (Compiere.Model) and <c>DisplayType</c>
/// (Compiere.Util) all exist in the port, so no member of the Java callout is omitted.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties</c> -> <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>GridTabWrapper.create(mTab, I_AD_Process_Para.class)</c> -> the generic
/// <see cref="GridTabWrapper.Create{T}(object?)"/> (the C# proxy must wrap an interface); the Java cast result is
/// non-null, so the ported call uses the same null-forgiving contract the ported <c>CalloutInventory</c> uses.</description></item>
/// <item><description><c>para.Table_ID</c>: in Java the generated interface constant is read through the instance
/// reference; C# forbids that for static members (CS0176), so the identical constant is read as
/// <c>I_AD_Process_Para.Table_ID</c>.</description></item>
/// <item><description><c>MTable.get(ctx, id)</c> returns <c>MTable?</c> in the port; the Java body dereferences it
/// unconditionally, so the same dereference is made with the null-forgiving operator. <c>table.get_TableName()</c> is
/// the ported instance method <see cref="MTable.GetTableName()"/>.</description></item>
/// <item><description><c>MProcess.get(ctx, id)</c> -> <see cref="MProcess.Get(IDictionary{string,object?},int)"/>
/// (non-null: a new, unsaved instance is returned when the id does not exist); <c>process.getEntityType()</c> is the
/// generated <c>AD_Process.EntityType</c> property.</description></item>
/// <item><description><c>BigDecimal</c>/<c>Integer</c> nowhere appear here; the tab bean properties are the generated
/// <c>I_AD_Process_Para</c> getters/setters, whose <c>int</c> values are compared exactly as Java's
/// <c>intValue()</c> results.</description></item>
/// <item><description><c>para.getColumnName() == null || para.getColumnName().length() &lt;= 0</c> (and the same idiom
/// for <c>Name</c>/<c>Description</c>/<c>Help</c>) is <c>Compiere.Util.Util.IsEmpty(...)</c>, the port's house
/// helper; it is identical for null and empty strings.</description></item>
/// <item><description><c>!columnName.equals(element.getColumnName())</c> is kept as
/// <c>!columnName.Equals(element.ColumnName)</c> (ordinal <see cref="string.Equals(string?)"/> semantics).</description></item>
/// </list>
/// </remarks>
public class CalloutParameter : CalloutEngine
{
    /// <summary>
    /// Set the default values from Element (Java <c>element</c>).
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="WindowNo">current window number.</param>
    /// <param name="mTab">model tab.</param>
    /// <param name="mField">model field.</param>
    /// <param name="value">the new value (the AD_Element_ID).</param>
    /// <returns>error message or <c>""</c>.</returns>
    public string Element(IDictionary<string, object?> ctx, int WindowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var adElementId = value as int?;
        if (adElementId is not { } elementId || elementId <= 0)
        {
            return "";
        }

        var para = GridTabWrapper.Create<I_AD_Process_Para>(mTab)!;
        var table = MTable.Get(ctx, I_AD_Process_Para.Table_ID)!;
        var process = MProcess.Get(ctx, para.AD_Process_ID);
        para.EntityType = process.EntityType;
        var element = new M_Element(ctx, elementId, null);
        if (element.AD_Reference_ID == DisplayType.ID)
        {
            var columnName = table.GetTableName() + "_ID";
            if (!columnName.Equals(element.ColumnName))
            {
                para.AD_Reference_ID = DisplayType.TableDir;
            }
        }

        if (global::Compiere.Util.Util.IsEmpty(para.ColumnName))
        {
            para.ColumnName = element.ColumnName;
        }
        if (para.FieldLength <= 0)
        {
            para.FieldLength = element.FieldLength;
        }
        if (para.AD_Reference_ID <= 0)
        {
            para.AD_Reference_ID = element.AD_Reference_ID;
        }
        if (para.AD_Reference_Value_ID <= 0)
        {
            para.AD_Reference_Value_ID = element.AD_Reference_Value_ID;
        }
        if (global::Compiere.Util.Util.IsEmpty(para.Name))
        {
            para.Name = element.Name;
        }
        if (global::Compiere.Util.Util.IsEmpty(para.Description))
        {
            para.Description = element.Description;
        }
        if (global::Compiere.Util.Util.IsEmpty(para.Help))
        {
            para.Help = element.Help;
        }

        return "";
    }
}
