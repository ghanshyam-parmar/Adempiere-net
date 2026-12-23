using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// BPartnerLocation Callouts (Java <c>org.adempiere.model.CalloutBPartnerLocation</c>, 85 Java lines; Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Compiere.Model"/>, the namespace the port keeps every callout
/// in).
/// </summary>
/// <remarks>
/// <para><b>Base class</b>: derives from <see cref="CalloutEngine"/> (Java <c>extends CalloutEngine</c>); the inherited
/// <see cref="CalloutEngine.Start"/> is the entry point used by <c>GridTab.ProcessCallout</c>, so the
/// <c>formatPhone</c> name held by the <c>C_BPartner_Location.C_Location_ID</c> column dispatches to
/// <see cref="FormatPhone"/> (6-argument callout).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><description><c>Properties</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>? (the port's context type).</description></item>
/// <item><description><c>Integer location_int = (Integer) mField.getValue()</c> → <c>mField.GetValue() as int?</c>:
/// the Java cast NPEs on a null value, while the Java guard only tests the result for <see langword="null"/>, so the
/// port keeps the guard without the NPE.</description></item>
/// <item><description><c>DB.getSQLValueString(null, sql, location_int)</c> → the ported
/// <see cref="DB.GetSQLValueStringEx(string?,string,object?[])"/> (same Java semantics: first column of the first row,
/// or <see langword="null"/>).</description></item>
/// <item><description><c>Env.getCtx()</c> → <see cref="Env.GetCtx()"/> (the port's per-async-flow context).</description></item>
/// <item><description><c>MColumn.getVFormat()</c> is not exposed by the ported <see cref="MColumn"/> (its slice covers
/// identity, naming, display type and DDL), so the value is read through the PO accessor
/// <see cref="PO.Get_ValueAsString(string?)"/> with the generated <see cref="X_AD_Column.COLUMNNAME_VFormat"/> constant —
/// the same column the Java getter reads. <c>getVFormat() == null || getVFormat().length() == 0</c> →
/// <see cref="string.IsNullOrEmpty(string?)"/>.</description></item>
/// <item><description><c>colPhone != null</c> guards: the ported <see cref="MColumn.Get"/> returns a column instance even
/// when the id is not found (its <c>GetID()</c> is then 0), where Java returns <see langword="null"/>; the guards are
/// kept in the Java shape and only the VFormat test can fail, so the observable behaviour of a missing column is the same
/// (no format applied when a format exists; the country format is applied when the empty one is found).</description></item>
/// <item><description><c>mTab.getField(name)</c> → <see cref="GridTab.GetField(string?)"/>; <c>fPhone.setVFormat(...)</c>
/// → <see cref="GridField.SetVFormat(string?)"/>.</description></item>
/// <item><description><c>MBPartnerLocation.COLUMNNAME_Phone</c>/<c>_Phone2</c>/<c>_Fax</c> are the identical inherited
/// constants of the ported generated <see cref="X_C_BPartner_Location"/>.</description></item>
/// </list>
/// <para><b>Location</b>: written into the staging folder <c>Compiere/Model/Staging</c>; the lead relocates it into the
/// compiled <c>Compiere/Model</c> folder (the staging folder is compile-isolated in <c>ADempiere.Core.csproj</c>).</para>
/// </remarks>
public class CalloutBPartnerLocation : CalloutEngine
{
    /// <summary>
    /// Format Phone No based on Country. Called from <c>C_BPartnerLocation.C_Location_ID</c> (Java <c>formatPhone</c>).
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="windowNo">Current window number.</param>
    /// <param name="mTab">Model tab.</param>
    /// <param name="mField">Model field.</param>
    /// <param name="value">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>Error message or <c>""</c>.</returns>
    public string FormatPhone(IDictionary<string, object?> ctx, int windowNo, GridTab mTab, GridField mField,
        object? value, object? oldValue)
    {
        Log.Info("");
        // Called from C_Location_ID field
        var locationInt = mField.GetValue() as int?;

        string? phoneFrm = null;
        if (locationInt is not null)
        {
            // take the phone format from country
            phoneFrm = DB.GetSQLValueStringEx(null,
                "SELECT ExpressionPhone FROM C_Country c, C_Location l WHERE c.C_Country_ID = l.C_Country_ID AND l.C_location_ID = ?",
                locationInt);
        }

        var fPhone = mTab.GetField(MBPartnerLocation.COLUMNNAME_Phone);
        MColumn? colPhone = null;
        if (fPhone is not null)
        {
            colPhone = MColumn.Get(Env.GetCtx(), fPhone.GetAD_Column_ID());
        }
        var fPhone2 = mTab.GetField(MBPartnerLocation.COLUMNNAME_Phone2);
        MColumn? colPhone2 = null;
        if (fPhone2 is not null)
        {
            colPhone2 = MColumn.Get(Env.GetCtx(), fPhone2.GetAD_Column_ID());
        }
        var fFax = mTab.GetField(MBPartnerLocation.COLUMNNAME_Fax);
        MColumn? colFax = null;
        if (fFax is not null)
        {
            colFax = MColumn.Get(Env.GetCtx(), fFax.GetAD_Column_ID());
        }

        // Apply the country format if the column doesn't have format
        if (colPhone is not null && string.IsNullOrEmpty(colPhone.Get_ValueAsString(X_AD_Column.COLUMNNAME_VFormat)))
        {
            fPhone!.SetVFormat(phoneFrm);
        }
        if (colPhone2 is not null && string.IsNullOrEmpty(colPhone2.Get_ValueAsString(X_AD_Column.COLUMNNAME_VFormat)))
        {
            fPhone2!.SetVFormat(phoneFrm);
        }
        if (colFax is not null && string.IsNullOrEmpty(colFax.Get_ValueAsString(X_AD_Column.COLUMNNAME_VFormat)))
        {
            fFax!.SetVFormat(phoneFrm);
        }

        return "";
    } //	FormatPhone
}
