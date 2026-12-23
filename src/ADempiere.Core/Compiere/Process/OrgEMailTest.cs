using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Org Test EMail.
/// Port of <c>org.compiere.process.OrgEMailTest</c> (46 Java lines) together with the parameter handling of its
/// generated parent <c>org.compiere.process.OrgEMailTestAbstract</c>.
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends <c>OrgEMailTestAbstract</c>. That generated parent is not on disk as a separate port, so its
/// single parameter (<c>AD_ORG_ID</c>), its <c>orgId</c> field and its <c>prepare()</c> body are folded into this class
/// (the same convention the sibling ports <c>Compiere.Process.DunningPrint</c> and
/// <c>Compiere.Process.InvoiceCreateFrom</c> use for their un-ported generated parents). The concrete class adds the
/// same <c>prepare()</c> override (which only called <c>super.prepare()</c>) and the same <c>doIt()</c> body; the
/// parent's unused process-id/value/name accessors are not reproduced (no unused members).
/// </para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/>/<see cref="SvrProcess.Get_TrxName"/>;
/// <c>getName()</c> → <see cref="SvrProcess.GetName"/>; <c>log.info(...)</c> → <see cref="CLogger.Info(string)"/>.</item>
/// <item><c>MOrgInfo.get(ctx, orgId, trxName)</c> → the ported <see cref="MOrgInfo"/>'s
/// <c>Get(ctx, orgId, trxName)</c>, which returns the same cached row or <see langword="null"/> (the Java
/// <c>!= null</c> guard is kept as <c>is not null</c>).</item>
/// <item>The generated <c>getEMail()</c>/<c>getRequestUserPW()</c>/<c>getAD_EMailConfig_ID()</c> accessors are the
/// inherited generated properties <c>EMail</c>, <c>RequestUserPW</c> and <c>AD_EMailConfig_ID</c> of
/// <see cref="MOrgInfo"/>'s generated base row; <c>EMail.validateMailDelivery(...)</c> →
/// <see cref="EMail.ValidateMailDelivery"/> with the same arguments and the same nullable return.</item>
/// <item>Java declares <c>doIt() throws Exception</c>; C# has no checked exceptions, so the override declares none and
/// failures propagate to <see cref="SvrProcess"/>'s caller exactly as Java's would.</item>
/// </list>
/// <para>Omitted Java members: the folded parent's <c>getProcessId()</c>/<c>getProcessValue()</c>/<c>getProcessName()</c>
/// (never called) and Java serialization identifiers.</para>
/// </remarks>
public class OrgEMailTest : SvrProcess
{
    /// <summary>Parameter Name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// The body of <c>OrgEMailTestAbstract.prepare()</c> (folding of the un-ported generated parent).
    /// </summary>
    protected override void Prepare()
    {
        orgId = GetParameterAsInt(AD_ORG_ID);
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var orgInfo = MOrgInfo.Get(GetCtx(), orgId, Get_TrxName());
        if (orgInfo is not null)
        {
            log.Info(orgInfo.ToString());
            return EMail.ValidateMailDelivery(GetCtx(), orgInfo.EMail, orgInfo.RequestUserPW,
                orgInfo.AD_EMailConfig_ID, GetName());
        }

        return "@AD_OrgInfo_ID@ @not.found@";
    }
}
