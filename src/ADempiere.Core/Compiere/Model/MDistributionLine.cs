using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// GL distribution line: percentage/amount of a <see cref="MDistribution"/> and the dimension overwrites applied when
/// the distribution posts.
/// Port of <c>org.compiere.model.MDistributionLine</c> (286 lines).
/// </summary>
/// <remarks>
/// Java-to-C# mapping used by this port:
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/> to
/// <see cref="object"/>; <c>ResultSet rs</c> → <see cref="DbDataReader"/>.</item>
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; Java's generated numeric getters return <c>Env.ZERO</c> for a
/// NULL column, so <c>?? 0m</c> is used where the generated C# property is null.</item>
/// <item><c>Env.ZERO</c>/<c>Env.ONEHUNDRED</c> are written as <c>0m</c>/<c>100m</c> (the ported
/// <see cref="Env"/> declares no arithmetic constants). <c>BigDecimal.divide(divisor, RoundingMode.HALF_UP)</c> keeps
/// the dividend's scale and is ported as <c>Math.Round(dividend / divisor, DecimalScale(dividend),
/// MidpointRounding.AwayFromZero)</c> (the CLR nearest to HALF_UP), exactly as the other ported models do.</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>Msg.parseTranslation</c> →
/// <c>Msg.ParseTranslation</c>.</item>
/// <item>The generated base class is <see cref="X_GL_DistributionLine"/> (there is no <c>X_M_DistributionLine</c> in
/// this port); its boolean columns are <see cref="string"/>? <c>"Y"</c>/<c>"N"</c> properties, so Java's
/// <c>isOverwriteAcct()</c>/<c>isInvertAccountSign()</c>/<c>isActive()</c> become <c>== "Y"</c> comparisons.</item>
/// </list>
/// <para>No Java member is omitted. <c>MDistributionRun</c>/<c>MDistributionRunDetail</c>/<c>MBPartner</c> are not
/// referenced by this class, so no generic dictionary read was needed.</para>
/// </remarks>
public class MDistributionLine : X_GL_DistributionLine
{
    /// <summary>The class logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDistributionLine));

    /// <summary>The parent.</summary>
    private MDistribution? m_parent;

    /// <summary>The amount.</summary>
    private decimal? m_amount;

    /// <summary>The quantity.</summary>
    private decimal? m_quantity;

    /// <summary>The base account (Java initializes it to null and dereferences it in <see cref="GetAccount"/>).</summary>
    private MAccount m_account = null!;

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="glDistributionLineId">GL_DistributionLine_ID.</param>
    /// <param name="trxName">Transaction.</param>
    public MDistributionLine(IDictionary<string, object?> ctx, int glDistributionLineId, string? trxName = null)
        : base(ctx, glDistributionLineId, trxName)
    {
        if (glDistributionLineId == 0)
        {
            //	setGL_Distribution_ID (0);		//	Parent
            //	setLine (0);
            //
            OverwriteAcct = "N";
            OverwriteActivity = "N";
            OverwriteBPartner = "N";
            OverwriteCampaign = "N";
            OverwriteLocFrom = "N";
            OverwriteLocTo = "N";
            OverwriteOrg = "N";
            OverwriteOrgTrx = "N";
            OverwriteProduct = "N";
            OverwriteProject = "N";
            OverwriteSalesRegion = "N";
            OverwriteUser1 = "N";
            OverwriteUser2 = "N";
            //
            Percent = 0m; //	Env.ZERO
        }
    }

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reader">Result set positioned on the row.</param>
    /// <param name="trxName">Transaction.</param>
    public MDistributionLine(IDictionary<string, object?> ctx, DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>
    /// Get Parent.
    /// </summary>
    /// <returns>The parent.</returns>
    public MDistribution GetParent()
    {
        if (m_parent is null)
            m_parent = new MDistribution(GetCtx(), GL_Distribution_ID, Get_TrxName());
        return m_parent;
    }

    /// <summary>
    /// Set Parent.
    /// </summary>
    /// <param name="parent">The parent to set.</param>
    public void SetParent(MDistribution parent)
    {
        m_parent = parent;
    }

    /// <summary>
    /// Set Account.
    /// </summary>
    /// <param name="acct">Account.</param>
    public void SetAccount(MAccount acct)
    {
        m_account = acct;
    }

    /// <summary>
    /// Get Account Combination based on Account and Overwrite.
    /// </summary>
    /// <returns>Account.</returns>
    public MAccount? GetAccount()
    {
        var account = m_account;
        return MAccount.Get(GetCtx(),
            account.AD_Client_ID,
            OverwriteOrg == "Y" && Org_ID != 0 ? Org_ID : account.AD_Org_ID,
            account.C_AcctSchema_ID,
            OverwriteAcct == "Y" && Account_ID != 0 ? Account_ID : account.Account_ID,
            account.C_SubAcct_ID,
            //
            OverwriteProduct == "Y" ? M_Product_ID : account.M_Product_ID,
            OverwriteBPartner == "Y" ? C_BPartner_ID : account.C_BPartner_ID,
            OverwriteOrgTrx == "Y" ? AD_OrgTrx_ID : account.AD_OrgTrx_ID,
            OverwriteLocFrom == "Y" ? C_LocFrom_ID : account.C_LocFrom_ID,
            OverwriteLocTo == "Y" ? C_LocTo_ID : account.C_LocTo_ID,
            OverwriteSalesRegion == "Y" ? C_SalesRegion_ID : account.C_SalesRegion_ID,
            OverwriteProject == "Y" ? C_Project_ID : account.C_Project_ID,
            OverwriteCampaign == "Y" ? C_Campaign_ID : account.C_Campaign_ID,
            OverwriteActivity == "Y" ? C_Activity_ID : account.C_Activity_ID,
            OverwriteUser1 == "Y" ? User1_ID : account.User1_ID,
            OverwriteUser2 == "Y" ? User2_ID : account.User2_ID,
            OverwriteUser3 == "Y" ? User3_ID : account.User3_ID,
            OverwriteUser4 == "Y" ? User4_ID : account.User4_ID,
            account.UserElement1_ID,
            account.UserElement2_ID, Get_TrxName());
    }

    /// <summary>
    /// Get Distribution Amount.
    /// </summary>
    /// <returns>The amount.</returns>
    public decimal? GetAmt()
    {
        return m_amount;
    }

    /// <summary>
    /// Set Distribution Amount.
    /// </summary>
    /// <param name="amt">The amount to set.</param>
    public void SetAmt(decimal? amt)
    {
        m_amount = amt;
    }

    /// <summary>
    /// Get Distribution Quantity.
    /// </summary>
    /// <returns>The quantity.</returns>
    public decimal? GetQty()
    {
        return m_quantity;
    }

    /// <summary>
    /// Set Distribution Quantity.
    /// </summary>
    /// <param name="qty">The quantity.</param>
    public void SetQty(decimal? qty)
    {
        m_quantity = qty;
    }

    /// <summary>
    /// Set Distribution Amount (Java: <c>amt.multiply(getPercent()).divide(Env.ONEHUNDRED, precision, HALF_UP)</c>).
    /// </summary>
    /// <param name="amt">The amount to set to be multiplied by percent.</param>
    /// <param name="precision">Precision.</param>
    public void CalculateAmt(decimal? amt, int precision)
    {
        m_amount = (amt ?? 0m) * (Percent ?? 0m);
        m_amount = Math.Round((m_amount ?? 0m) / 100m, precision, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Set Distribution Quantity (Java: <c>qty.multiply(getPercent()).divide(Env.ONEHUNDRED, HALF_UP)</c>).
    /// </summary>
    /// <param name="qty">The quantity to set to be multiplied by percent.</param>
    public void CalculateQty(decimal? qty)
    {
        var quantity = (qty ?? 0m) * (Percent ?? 0m);
        //	Java's two-argument divide keeps this.scale(), i.e. the scale of the product.
        m_quantity = Math.Round(quantity / 100m, DecimalScale(quantity), MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <returns>true</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (Line == 0)
        {
            const string sql = "SELECT COALESCE(MAX(Line),0)+10 FROM GL_DistributionLine WHERE GL_Distribution_ID=?";
            var ii = DB.GetSQLValue(Get_TrxName(), sql, GL_Distribution_ID);
            Line = ii;
        }

        //	Reset not selected Overwrite
        if (OverwriteAcct != "Y" && Account_ID != 0)
            Account_ID = 0;
        if (OverwriteActivity != "Y" && C_Activity_ID != 0)
            C_Activity_ID = 0;
        if (OverwriteBPartner != "Y" && C_BPartner_ID != 0)
            C_BPartner_ID = 0;
        if (OverwriteCampaign != "Y" && C_Campaign_ID != 0)
            C_Campaign_ID = 0;
        if (OverwriteLocFrom != "Y" && C_LocFrom_ID != 0)
            C_LocFrom_ID = 0;
        if (OverwriteLocTo != "Y" && C_LocTo_ID != 0)
            C_LocTo_ID = 0;
        if (OverwriteOrg != "Y" && Org_ID != 0)
            Org_ID = 0;
        if (OverwriteOrgTrx != "Y" && AD_OrgTrx_ID != 0)
            AD_OrgTrx_ID = 0;
        if (OverwriteProduct != "Y" && M_Product_ID != 0)
            M_Product_ID = 0;
        if (OverwriteProject != "Y" && C_Project_ID != 0)
            C_Project_ID = 0;
        if (OverwriteSalesRegion != "Y" && C_SalesRegion_ID != 0)
            C_SalesRegion_ID = 0;
        if (OverwriteUser1 != "Y" && User1_ID != 0)
            User1_ID = 0;
        if (OverwriteUser2 != "Y" && User2_ID != 0)
            User2_ID = 0;
        if (OverwriteUser3 != "Y" && User3_ID != 0)
            User3_ID = 0;
        if (OverwriteUser4 != "Y" && User4_ID != 0)
            User4_ID = 0;

        //	Account Overwrite cannot be 0
        if (OverwriteAcct == "Y" && Account_ID == 0)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Account_ID@ = 0"));
            return false;
        }

        //	Org Overwrite cannot be 0
        if (OverwriteOrg == "Y" && Org_ID == 0)
        {
            Log.SaveError("Error", Msg.ParseTranslation(GetCtx(), "@Org_ID@ = 0"));
            return false;
        }

        return true;
    }

    /// <summary>
    /// After Save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <param name="success">Success.</param>
    /// <returns>success</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        var parent = GetParent();
        parent.Validate();
        parent.SaveEx();
        return success;
    }

    /// <summary>The number of decimal places of a decimal value (Java's <c>BigDecimal.scale()</c>).</summary>
    private static int DecimalScale(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
