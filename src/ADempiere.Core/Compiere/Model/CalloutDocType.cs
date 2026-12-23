namespace Compiere.Model;

/// <summary>
/// Document Type callouts (Java <c>org.compiere.model.CalloutDocType</c>, 52 Java lines; Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the <c>docBaseType</c>
/// method defined by the <c>C_DocType.Callout</c> string dispatches to <see cref="DocBaseType"/>.</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Integer C_DocBaseType_ID = (Integer)value</c> → <c>value as int?</c>: the Java cast NPEs on a
/// null value, while the Java guard already treats <c>null</c> as "no base type"; the port keeps the guard without the
/// NPE.</description></item>
/// <item><description><c>Optional.ofNullable(MDocBaseType.get(id).getDocBaseType()).orElse("")</c> → the ported
/// <see cref="MDocBaseType.Get(int)"/> is nullable (<see cref="MDocBaseType"/>?) instead of returning a record that the
/// Java code dereferences unconditionally, so the lookup is written <c>MDocBaseType.Get(id)?.DocBaseType ?? ""</c>. The
/// Java <c>Optional</c> only guarded the <c>DocBaseType</c> value, not the missing record.</description></item>
/// <item><description><c>MDocType.COLUMNNAME_DocBaseType</c> is the identical public constant of the ported
/// <see cref="MDocType"/> (<c>"DocBaseType"</c>), used unchanged.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Stage20</c> and then flattened by the
/// workspace's stage integration into <c>Compiere/Model</c>, so this file is part of the compiled project.</para>
/// </remarks>
public class CalloutDocType : CalloutEngine
{
    /// <summary>
    /// Set Document Base Type (Java <c>docBaseType</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value (the <c>C_DocBaseType_ID</c>).</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string DocBaseType(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value)
    {
        var docBaseType = "";
        var cDocBaseTypeId = value as int?;
        if (cDocBaseTypeId is { } baseTypeId && baseTypeId > 0)
        {
            docBaseType = MDocBaseType.Get(baseTypeId)?.DocBaseType ?? "";
        }

        mTab.SetValue(MDocType.COLUMNNAME_DocBaseType, docBaseType);
        return "";
    }
}
