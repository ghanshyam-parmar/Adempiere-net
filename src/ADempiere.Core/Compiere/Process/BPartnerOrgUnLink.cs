using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// UnLink Business Partner from Organization.
/// Port of <c>org.compiere.process.BPartnerOrgUnLink</c> (76 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>getCtx()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, ...)</c> -&gt;
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> -&gt;
/// <see cref="ProcessInfoParameter.GetParameterAsInt()"/> (the house conversion for id parameters).</item>
/// <item><c>new MBPartner(...)</c> -&gt; the ported <see cref="MBPartner"/>; <c>get_AD_OrgBP_ID_Int()</c> -&gt;
/// <see cref="MBPartner.GetAD_OrgBP_ID_Int"/>; <c>setAD_OrgBP_ID(null)</c> -&gt;
/// <see cref="MBPartner.SetAD_OrgBP_ID"/> with <c>0</c> (the port stores the unlinked state as <see langword="null"/>,
/// and the setter maps <c>0</c> onto it); <c>save()</c> -&gt; <see cref="PO.Save()"/>.</item>
/// <item><c>IllegalArgumentException</c> -&gt; <see cref="ArgumentException"/>, with the same messages. Java's
/// <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class BPartnerOrgUnLink : SvrProcess
{
    /// <summary>Business Partner.</summary>
    private int p_C_BPartner_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                continue;
            }

            if (name == "C_BPartner_ID")
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (text with variables).</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - C_BPartner_ID=" + p_C_BPartner_ID);
        if (p_C_BPartner_ID == 0)
        {
            throw new ArgumentException("No Business Partner ID");
        }

        var bp = new MBPartner(GetCtx(), p_C_BPartner_ID, Get_TrxName());
        if (bp.GetID() == 0)
        {
            throw new ArgumentException("Business Partner not found - C_BPartner_ID=" + p_C_BPartner_ID);
        }
        //
        if (bp.GetAD_OrgBP_ID_Int() == 0)
        {
            throw new ArgumentException("Business Partner not linked to an Organization");
        }

        bp.SetAD_OrgBP_ID(0);	//	Java: setAD_OrgBP_ID(null)
        if (!bp.Save())
        {
            throw new ArgumentException("Business Partner not changed");
        }

        return "OK";
    }	//	doIt
}	//	BPartnerOrgUnLink
