using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Field Callout — fills the field definition from the selected column (Java
/// <c>org.adempiere.model.CalloutField</c>, 64 Java lines; Java package <c>org.adempiere.model</c> → C# namespace
/// <see cref="Compiere.Model"/>, the namespace the port keeps every callout in).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the <c>column</c>
/// method named by the <c>AD_Field.AD_Column_ID</c> column dispatches to <see cref="Column"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>Integer m_AD_Column_ID = (Integer) value</c> → <c>value as int?</c>: the Java cast NPEs on a
/// null value, while the Java guard (<c>null</c> or <c>&lt;= 0</c>) already treats it as "nothing selected"; the port
/// keeps the guard without the NPE (the same substitution the ported <see cref="CalloutColumn"/> documents).</description></item>
/// <item><description><c>column.getName()</c>/<c>column.isAllowCopy()</c> exist on the ported <see cref="MColumn"/> and
/// are used unchanged; <c>column.getDescription()</c>/<c>getHelp()</c>/<c>getEntityType()</c> are not exposed by the
/// <see cref="MColumn"/> slice, so they are read through the PO accessor
/// <see cref="PO.Get_ValueAsString(string?)"/> with the generated <see cref="X_AD_Column"/> column-name constants — the
/// exact columns those generated Java getters read.</description></item>
/// <item><description><c>mTab.setValue("IsAllowCopy", column.isAllowCopy())</c> passes a Java <c>boolean</c>; the port
/// writes the grid's Y/N representation explicitly (<c>column.IsAllowCopy() ? "Y" : "N"</c>) per the port's flag rule, so
/// the value stored in the Yes/No column is the same as what the Java grid coerces it to.</description></item>
/// <item><description><c>if (column != null)</c>: the ported <see cref="MColumn.Get"/> always returns an instance (its
/// <c>GetID()</c> is 0 when the column is missing) where Java returns <see langword="null"/>; the guard is kept in the
/// Java shape and is harmless — for a missing column the PO values are empty, exactly the Java outcome of skipping the
/// block.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutField : CalloutEngine
{
    /// <summary>
    /// Sets the field attributes from the column (Java <c>column</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value (the <c>AD_Column_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Column(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var adColumnId = value as int?;
        if (adColumnId is not { } columnId || columnId <= 0)
        {
            return "";
        }

        var column = MColumn.Get(ctx, columnId);
        //	Set values from column
        if (column is not null)
        {
            mTab.SetValue("Name", column.GetName());
            mTab.SetValue("Description", column.Get_ValueAsString(X_AD_Column.COLUMNNAME_Description));
            mTab.SetValue("Help", column.Get_ValueAsString(X_AD_Column.COLUMNNAME_Help));
            mTab.SetValue("EntityType", column.Get_ValueAsString(X_AD_Column.COLUMNNAME_EntityType));
            //	for Allow copy
            mTab.SetValue("IsAllowCopy", column.IsAllowCopy() ? "Y" : "N");
        }
        //	
        return "";
    }
}
