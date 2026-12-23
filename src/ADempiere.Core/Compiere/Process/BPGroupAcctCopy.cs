using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy BP Group default Accounts.
/// Port of <c>org.compiere.process.BPGroupAcctCopy</c> (154 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java empty “ignore null value”
/// branch is inverted to <c>if (para[i].GetParameter() is not null)</c> (CS0642 is an error under
/// <c>-warnaserror</c>). <c>getParameterName()</c> → <see cref="ProcessInfoParameter.GetParameterName"/>;
/// <c>getParameterAsInt()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt()"/>; Java's textual
/// <c>String.equals</c> → <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>log.info</c> → <see cref="CLogger.Info(string)"/>; <c>log.log(Level.SEVERE, …)</c> →
/// <see cref="CLogger.Log(LogLevel, string)"/> with <see cref="LogLevel.Severe"/>.</item>
/// <item><c>MAcctSchema.get(ctx, id)</c> → <c>MAcctSchema.Get(IDictionary&lt;string, object?&gt;, int)</c>;
/// <c>as.get_ID()</c> → <c>PO.GetID()</c>. The Java local is named <c>as</c>, which is a C# keyword, so it is
/// renamed <c>acctSchema</c>; the object is the same.</item>
/// <item><c>AdempiereSystemError</c> is ported (<c>Compiere.Util.AdempiereSystemError</c>, a subclass of
/// <c>AdempiereException</c>), so the same messages are thrown with the same type.</item>
/// <item><c>DB.executeUpdate(sql, get_TrxName())</c> → <c>DB.ExecuteUpdate(sql, null, Get_TrxName())</c> (the ported
/// overload takes the bind parameters second). <c>addLog(0, null, new BigDecimal(n), …)</c> →
/// <c>AddLog(0, null, n, …)</c>, where the <see cref="int"/> widens to the <see cref="decimal"/> parameter with the
/// same value. Java's <c>sql = null;</c> declaration is kept as an unassigned <c>string sql;</c>.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>; the <c>throws Exception</c> declaration.</para>
/// </remarks>
public class BPGroupAcctCopy : SvrProcess
{
    /// <summary>BP Group.</summary>
    private int p_C_BP_Group_ID = 0;

    /// <summary>Acct Schema.</summary>
    private int p_C_AcctSchema_ID = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: if (para[i].getParameter() == null) ; else if ...
            if (para[i].GetParameter() is not null)
            {
                if ("C_BP_Group_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_C_BP_Group_ID = para[i].GetParameterAsInt();
                }
                else if ("C_AcctSchema_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_C_AcctSchema_ID = para[i].GetParameterAsInt();
                }
                else
                {
                    log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
                }
            }
        }
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("C_AcctSchema_ID=" + p_C_AcctSchema_ID);
        if (p_C_AcctSchema_ID == 0)
        {
            throw new AdempiereSystemError("C_AcctSchema_ID=0");
        }

        var acctSchema = MAcctSchema.Get(GetCtx(), p_C_AcctSchema_ID);
        if (acctSchema.GetID() == 0)
        {
            throw new AdempiereSystemError("Not Found - C_AcctSchema_ID=" + p_C_AcctSchema_ID);
        }

        //
        string sql;
        var updatedTotal = 0;
        var createdTotal = 0;

        //	Update existing Customers
        sql = "UPDATE C_BP_Customer_Acct ca "
              + "SET (C_Receivable_Acct,C_Receivable_Services_Acct,C_PrePayment_Acct)="
              + " (SELECT C_Receivable_Acct,C_Receivable_Services_Acct,C_PrePayment_Acct "
              + " FROM C_BP_Group_Acct"
              + " WHERE C_BP_Group_ID=" + p_C_BP_Group_ID
              + " AND C_AcctSchema_ID=" + p_C_AcctSchema_ID
              + "), Updated=SysDate, UpdatedBy=0 "
              + "WHERE ca.C_AcctSchema_ID=" + p_C_AcctSchema_ID
              + " AND EXISTS (SELECT * FROM C_BPartner p "
              + "WHERE p.C_BPartner_ID=ca.C_BPartner_ID"
              + " AND p.C_BP_Group_ID=" + p_C_BP_Group_ID + ")";
        var updated = DB.ExecuteUpdate(sql, null, Get_TrxName());
        AddLog(0, null, updated, "@Updated@ @C_BPartner_ID@ @IsCustomer@");
        updatedTotal += updated;

        //	Insert new Customer
        sql = "INSERT INTO C_BP_Customer_Acct "
              + "(C_BPartner_ID, C_AcctSchema_ID,"
              + " AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, Updated, UpdatedBy,"
              + " C_Receivable_Acct, C_Receivable_Services_Acct, C_PrePayment_Acct) "
              + "SELECT p.C_BPartner_ID, acct.C_AcctSchema_ID,"
              + " p.AD_Client_ID, p.AD_Org_ID, 'Y', SysDate, 0, SysDate, 0,"
              + " acct.C_Receivable_Acct, acct.C_Receivable_Services_Acct, acct.C_PrePayment_Acct "
              + "FROM C_BPartner p"
              + " INNER JOIN C_BP_Group_Acct acct ON (acct.C_BP_Group_ID=p.C_BP_Group_ID)"
              + "WHERE acct.C_AcctSchema_ID=" + p_C_AcctSchema_ID			//	#
              + " AND p.C_BP_Group_ID=" + p_C_BP_Group_ID
              + " AND NOT EXISTS (SELECT * FROM C_BP_Customer_Acct ca "
              + "WHERE ca.C_BPartner_ID=p.C_BPartner_ID"
              + " AND ca.C_AcctSchema_ID=acct.C_AcctSchema_ID)";
        var created = DB.ExecuteUpdate(sql, null, Get_TrxName());
        AddLog(0, null, created, "@Created@ @C_BPartner_ID@ @IsCustomer@");
        createdTotal += created;

        //	Update existing Vendors
        sql = "UPDATE C_BP_Vendor_Acct va "
              + "SET (V_Liability_Acct,V_Liability_Services_Acct,V_PrePayment_Acct)="
              + " (SELECT V_Liability_Acct,V_Liability_Services_Acct,V_PrePayment_Acct "
              + " FROM C_BP_Group_Acct"
              + " WHERE C_BP_Group_ID=" + p_C_BP_Group_ID
              + " AND C_AcctSchema_ID=" + p_C_AcctSchema_ID
              + "), Updated=SysDate, UpdatedBy=0 "
              + "WHERE va.C_AcctSchema_ID=" + p_C_AcctSchema_ID
              + " AND EXISTS (SELECT * FROM C_BPartner p "
              + "WHERE p.C_BPartner_ID=va.C_BPartner_ID"
              + " AND p.C_BP_Group_ID=" + p_C_BP_Group_ID + ")";
        updated = DB.ExecuteUpdate(sql, null, Get_TrxName());
        AddLog(0, null, updated, "@Updated@ @C_BPartner_ID@ @IsVendor@");
        updatedTotal += updated;

        //	Insert new Vendors
        sql = "INSERT INTO C_BP_Vendor_Acct "
              + "(C_BPartner_ID, C_AcctSchema_ID,"
              + " AD_Client_ID, AD_Org_ID, IsActive, Created, CreatedBy, Updated, UpdatedBy,"
              + " V_Liability_Acct, V_Liability_Services_Acct, V_PrePayment_Acct) "
              + "SELECT p.C_BPartner_ID, acct.C_AcctSchema_ID,"
              + " p.AD_Client_ID, p.AD_Org_ID, 'Y', SysDate, 0, SysDate, 0,"
              + " acct.V_Liability_Acct, acct.V_Liability_Services_Acct, acct.V_PrePayment_Acct "
              + "FROM C_BPartner p"
              + " INNER JOIN C_BP_Group_Acct acct ON (acct.C_BP_Group_ID=p.C_BP_Group_ID)"
              + "WHERE acct.C_AcctSchema_ID=" + p_C_AcctSchema_ID			//	#
              + " AND p.C_BP_Group_ID=" + p_C_BP_Group_ID
              + " AND NOT EXISTS (SELECT * FROM C_BP_Vendor_Acct va "
              + "WHERE va.C_BPartner_ID=p.C_BPartner_ID AND va.C_AcctSchema_ID=acct.C_AcctSchema_ID)";
        created = DB.ExecuteUpdate(sql, null, Get_TrxName());
        AddLog(0, null, created, "@Created@ @C_BPartner_ID@ @IsVendor@");
        createdTotal += created;

        return "@Created@=" + createdTotal + ", @Updated@=" + updatedTotal;
    }   //	doIt
}   //	BPGroupAcctCopy
