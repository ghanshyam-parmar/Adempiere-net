using Adempiere.Apps;
using Adempiere.Exceptions;

namespace Adempiere.Spin.Process;

/// <summary>
/// Test Connection, used for the (Registration Test) process.
/// Port of <c>org.spin.process.TestAppRegistration</c> (45 Java lines) plus its generated parent
/// <c>org.spin.process.TestAppRegistrationAbstract</c> (52 Java lines, ported in
/// <see cref="TestAppRegistrationAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>doIt() throws Exception</c> → <c>SvrProcess.DoIt</c>
/// (<see cref="string"/>? because Java may return <see langword="null"/>).</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>org.spin.util.support.IAppSupport</c> and <c>AppSupportHandler</c> are already ported as
/// <see cref="IAppSupport"/> and <see cref="AppSupportHandler"/> in the <c>Adempiere.Apps</c> namespace;
/// <c>AppSupportHandler.getInstance()</c> → <see cref="AppSupportHandler.GetInstance"/> and
/// <c>getAppSupport(...)</c> → <see cref="AppSupportHandler.GetAppSupport"/> (the registration argument is nullable
/// there because <see cref="MADAppRegistration.GetById"/> answers <see langword="null"/> for a missing row, which the
/// handler tolerates — same behaviour as Java's null check inside it).</item>
/// <item><c>MADAppRegistration.getById(ctx, id, trxName)</c> → <see cref="MADAppRegistration.GetById"/>.</item>
/// <item><c>AdempiereException</c> → <see cref="AdempiereException"/> (<c>Adempiere.Exceptions</c>); Java's
/// <c>null</c> comparison → <see langword="is null"/>.</item>
/// <item><c>supportedApi.testConnection()</c> → <see cref="IAppSupport.TestConnection"/>.</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class TestAppRegistration : TestAppRegistrationAbstract
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        //	Validate Config
        if (GetRecord_ID() <= 0)
        {
            throw new AdempiereException("@AD_AppRegistration_ID@ @NotFound@");
        }

        //	
        var supportedApi = AppSupportHandler.GetInstance()
            .GetAppSupport(MADAppRegistration.GetById(GetCtx(), GetRecord_ID(), Get_TrxName()));
        if (supportedApi is null)
        {
            throw new AdempiereException("@AD_AppSupport_ID@ @NotFound@");
        }

        //	
        return supportedApi.TestConnection();
    }
}
