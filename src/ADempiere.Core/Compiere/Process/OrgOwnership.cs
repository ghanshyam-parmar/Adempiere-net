using System.Text;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Org Ownership Process.
/// Port of <c>org.compiere.process.OrgOwnership</c> (302 Java lines).
/// </summary>
/// <remarks>
/// <para>Language mappings (house rules):</para>
/// <list type="bullet">
/// <item><c>BigDecimal</c> → <see cref="decimal"/>?; the numeric parameters are read with the port's
/// <c>ProcessInfoParameter.GetParameterAsInt()</c> instead of casting the parameter to <c>BigDecimal</c> and calling
/// <c>intValue()</c>, which is the same value.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>DB.executeUpdate(sql, get_TrxName())</c> →
/// <see cref="DB.ExecuteUpdate"/> with <c>parameters: null</c> (the port's second positional parameter is the
/// parameter list, not the transaction name).</item>
/// <item><c>IllegalArgumentException</c> → <see cref="ArgumentException"/>, the CLR equivalent already used elsewhere in
/// the port.</item>
/// <item><c>Msg.translate(getCtx(), ...)</c> → <see cref="Msg.Translate(IDictionary{string, object?}, string?)"/>;
/// <c>log.info</c>/<c>log.fine</c>/<c>log.log(Level.SEVERE, ...)</c> →
/// <see cref="CLogger.Info(string)"/>/<see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Log(LogLevel, string)"/>.</item>
/// </list>
/// </remarks>
public class OrgOwnership : SvrProcess
{
    /// <summary>Organization Parameter.</summary>
    private int p_AD_Org_ID = -1;

    /// <summary>Warehouse Parameter.</summary>
    private int p_M_Warehouse_ID = -1;

    /// <summary>Product Category Parameter.</summary>
    private int p_M_Product_Category_ID = -1;

    /// <summary>Product Parameter.</summary>
    private int p_M_Product_ID = -1;

    /// <summary>Business Partner Group Parameter.</summary>
    private int p_C_BP_Group_ID = -1;

    /// <summary>Business Partner Parameter.</summary>
    private int p_C_BPartner_ID = -1;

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
                //  Nothing to do
            }
            else if ("AD_Org_ID".Equals(name))
            {
                p_AD_Org_ID = para[i].GetParameterAsInt();
            }
            else if ("M_Warehouse_ID".Equals(name))
            {
                p_M_Warehouse_ID = para[i].GetParameterAsInt();
            }
            else if ("M_Product_Category_ID".Equals(name))
            {
                p_M_Product_Category_ID = para[i].GetParameterAsInt();
            }
            else if ("M_Product_ID".Equals(name))
            {
                p_M_Product_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BP_Group_ID".Equals(name))
            {
                p_C_BP_Group_ID = para[i].GetParameterAsInt();
            }
            else if ("C_BPartner_ID".Equals(name))
            {
                p_C_BPartner_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
            }
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message (clear text).</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - AD_Org_ID=" + p_AD_Org_ID);
        if (p_AD_Org_ID < 0)
        {
            throw new ArgumentException("OrgOwnership - invalid AD_Org_ID=" + p_AD_Org_ID);
        }

        GeneralOwnership();

        if (p_M_Warehouse_ID > 0)
        {
            return WarehouseOwnership();
        }

        if (p_M_Product_ID > 0 || p_M_Product_Category_ID > 0)
        {
            return ProductOwnership();
        }

        if (p_C_BPartner_ID > 0 || p_C_BP_Group_ID > 0)
        {
            return BPartnerOwnership();
        }

        return "* Not supported * **";
    }	//	doIt

    /// <summary>
    /// Set Warehouse Ownership.
    /// </summary>
    /// <returns>Empty string.</returns>
    private string WarehouseOwnership()
    {
        log.Info("warehouseOwnership - M_Warehouse_ID=" + p_M_Warehouse_ID);
        if (p_AD_Org_ID == 0)
        {
            throw new ArgumentException("Warehouse - Org cannot be * (0)");
        }

        //	Set Warehouse
        var sql = new StringBuilder();
        sql.Append("UPDATE M_Warehouse "
                   + "SET AD_Org_ID=").Append(p_AD_Org_ID)
            .Append(" WHERE M_Warehouse_ID=").Append(p_M_Warehouse_ID)
            .Append(" AND AD_Client_ID=").Append(GetAD_Client_ID())
            .Append(" AND AD_Org_ID<>").Append(p_AD_Org_ID);
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "M_Warehouse_ID"));

        //	Set Accounts
        sql = new StringBuilder();
        sql.Append("UPDATE M_Warehouse_Acct "
                   + "SET AD_Org_ID=").Append(p_AD_Org_ID)
            .Append(" WHERE M_Warehouse_ID=").Append(p_M_Warehouse_ID)
            .Append(" AND AD_Client_ID=").Append(GetAD_Client_ID())
            .Append(" AND AD_Org_ID<>").Append(p_AD_Org_ID);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_AcctSchema_ID"));

        //	Set Locators
        sql = new StringBuilder();
        sql.Append("UPDATE M_Locator "
                   + "SET AD_Org_ID=").Append(p_AD_Org_ID)
            .Append(" WHERE M_Warehouse_ID=").Append(p_M_Warehouse_ID)
            .Append(" AND AD_Client_ID=").Append(GetAD_Client_ID())
            .Append(" AND AD_Org_ID<>").Append(p_AD_Org_ID);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "M_Locator_ID"));

        //	Set Storage
        sql = new StringBuilder();
        sql.Append("UPDATE M_Storage s "
                   + "SET AD_Org_ID=").Append(p_AD_Org_ID)
            .Append(" WHERE EXISTS "
                    + "(SELECT * FROM M_Locator l WHERE l.M_Locator_ID=s.M_Locator_ID"
                    + " AND l.M_Warehouse_ID=").Append(p_M_Warehouse_ID)
            .Append(") AND AD_Client_ID=").Append(GetAD_Client_ID())
            .Append(" AND AD_Org_ID<>").Append(p_AD_Org_ID);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "Storage"));

        return "";
    }	//	warehouseOwnership

    /// <summary>
    /// Product Ownership.
    /// </summary>
    /// <returns>Empty string.</returns>
    private string ProductOwnership()
    {
        log.Info("productOwnership - M_Product_Category_ID=" + p_M_Product_Category_ID
                 + ", M_Product_ID=" + p_M_Product_ID);

        var set = " SET AD_Org_ID=" + p_AD_Org_ID;
        if (p_M_Product_Category_ID > 0)
        {
            set += " WHERE EXISTS (SELECT * FROM M_Product p"
                   + " WHERE p.M_Product_ID=x.M_Product_ID AND p.M_Product_Category_ID="
                   + p_M_Product_Category_ID + ")";
        }
        else
        {
            set += " WHERE M_Product_ID=" + p_M_Product_ID;
        }

        set += " AND AD_Client_ID=" + GetAD_Client_ID() + " AND AD_Org_ID<>" + p_AD_Org_ID;
        log.Fine("productOwnership - " + set);

        //	Product
        var sql = "UPDATE M_Product x " + set;
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "M_Product_ID"));

        //	Acct
        sql = "UPDATE M_Product_Acct x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_AcctSchema_ID"));

        //	BOM
        sql = "UPDATE M_Product_BOM x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "M_Product_BOM_ID"));

        //	PO
        sql = "UPDATE M_Product_PO x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "PO"));

        //	Trl
        sql = "UPDATE M_Product_Trl x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "AD_Language"));

        return "";
    }	//	productOwnership

    /// <summary>
    /// Business Partner Ownership.
    /// </summary>
    /// <returns>Empty string.</returns>
    private string BPartnerOwnership()
    {
        log.Info("bPartnerOwnership - C_BP_Group_ID=" + p_C_BP_Group_ID
                 + ", C_BPartner_ID=" + p_C_BPartner_ID);

        var set = " SET AD_Org_ID=" + p_AD_Org_ID;
        if (p_C_BP_Group_ID > 0)
        {
            set += " WHERE EXISTS (SELECT * FROM C_BPartner bp WHERE bp.C_BPartner_ID=x.C_BPartner_ID AND bp.C_BP_Group_ID=" + p_C_BP_Group_ID + ")";
        }
        else
        {
            set += " WHERE C_BPartner_ID=" + p_C_BPartner_ID;
        }

        set += " AND AD_Client_ID=" + GetAD_Client_ID() + " AND AD_Org_ID<>" + p_AD_Org_ID;
        log.Fine("bPartnerOwnership - " + set);

        //	BPartner
        var sql = "UPDATE C_BPartner x " + set;
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_BPartner_ID"));

        //	Acct xxx
        sql = "UPDATE C_BP_Customer_Acct x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_AcctSchema_ID"));
        sql = "UPDATE C_BP_Employee_Acct x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_AcctSchema_ID"));
        sql = "UPDATE C_BP_Vendor_Acct x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_AcctSchema_ID"));

        //	Location
        sql = "UPDATE C_BPartner_Location x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_BPartner_Location_ID"));

        //	Contcat/User
        sql = "UPDATE AD_User x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "AD_User_ID"));

        //	BankAcct
        sql = "UPDATE C_BP_BankAccount x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, Msg.Translate(GetCtx(), "C_BP_BankAccount_ID"));

        return "";
    }	//	bPartnerOwnership

    /// <summary>
    /// Set General Ownership (i.e. Org to 0).
    /// In general for items with two parents.
    /// </summary>
    private void GeneralOwnership()
    {
        var set = "SET AD_Org_ID=0 WHERE AD_Client_ID=" + GetAD_Client_ID()
                  + " AND AD_Org_ID<>0";

        //	R_ContactInterest
        var sql = "UPDATE R_ContactInterest " + set;
        var no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("generalOwnership - R_ContactInterest=" + no);
        }

        //	AD_User_Roles
        sql = "UPDATE AD_User_Roles " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("generalOwnership - AD_User_Roles=" + no);
        }

        //	C_BPartner_Product
        sql = "UPDATE C_BPartner_Product " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("generalOwnership - C_BPartner_Product=" + no);
        }

        //	Withholding
        sql = "UPDATE C_BP_Withholding x " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("generalOwnership - C_BP_Withholding=" + no);
        }

        //	Costing
        sql = "UPDATE M_Product_Costing " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("generalOwnership - M_Product_Costing=" + no);
        }

        //	Replenish
        sql = "UPDATE M_Replenish " + set;
        no = DB.ExecuteUpdate(sql, parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Fine("generalOwnership - M_Replenish=" + no);
        }
    }	//	generalOwnership
}	//	OrgOwnership
