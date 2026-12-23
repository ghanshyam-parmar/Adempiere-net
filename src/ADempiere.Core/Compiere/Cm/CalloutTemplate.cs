using Compiere.Model;

namespace Compiere.Cm;

/// <summary>
/// Template Callout: when the record is a summary, clears its validity flag.
/// Line-for-line port of <c>org.compiere.cm.CalloutTemplate</c> (55 Java lines); Java package
/// <c>org.compiere.cm</c> → C# namespace <see cref="Compiere.Cm"/>.
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>), whose
/// <see cref="CalloutEngine.Start"/> dispatches the <c>AD_Column.Callout</c> method name to <see cref="Invalidate"/>
/// (Java <c>invalidate</c>; the port's member name is PascalCase and <see cref="CalloutEngine.GetMethod"/> accepts both
/// forms, as documented there).</para>
/// <para><b>Documented substitutions</b>: <c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>mTab.getValue("IsSummary")</c> →
/// <see cref="GridTab.GetValue(string?)"/>; <c>mTab.setValue("IsValid", false)</c> →
/// <see cref="GridTab.SetValue(string?,object?)"/>.</para>
/// </remarks>
public class CalloutTemplate : CalloutEngine
{
    /// <summary>
    /// Invoice Line - Charge (Java <c>invalidate</c>). The Java javadoc describes the charge/price behaviour of another
    /// callout but the body only performs the summary check below; the port keeps the body as it is.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window no.</param>
    /// <param name="gridTab">Model tab.</param>
    /// <param name="gridField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string Invalidate(IDictionary<string, object?> ctx, int windowNo, GridTab gridTab, GridField gridField,
        object? value)
    {
        //	Summary ?
        if (gridTab.GetValue("IsSummary") is not null)
        {
            gridTab.SetValue("IsValid", false);
            return "";
        }
        return "";
    }
}
