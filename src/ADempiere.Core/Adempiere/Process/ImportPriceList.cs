using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Import Price Lists from I_PriceList.
/// Port of <c>org.adempiere.process.ImportPriceList</c> (477 lines).
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>AdempiereUserError</c> is not ported as a separate type; the failure is thrown as
/// <see cref="AdempiereException"/> with the same message (the substitution used across this port).</item>
/// <item><c>((BigDecimal)parameter).intValue()</c> for <c>AD_Client_ID</c> → <see cref="ProcessInfoParameter.GetParameterAsInt"/>
/// and <c>"Y".equals(parameter)</c> → <see cref="ProcessInfoParameter.GetParameterAsString"/> comparison, as the other
/// ported import processes do.</item>
/// <item>Java keeps the <c>SELECT * FROM I_PriceList</c> <c>ResultSet</c> open while it saves records and updates the same
/// rows through the same transaction. ADO.NET allows one active reader per connection, so the import rows are materialized
/// first and then processed in the same order (the deviation already used by <c>ImportProduct</c>). Java's
/// <c>finally</c> that closes the statements is replaced by the <c>using</c> scopes.</item>
/// <item>Java prepares the "set imported" statement once and re-binds it with <c>setInt</c> per row; the port's
/// <see cref="SqlStatement"/> has no parameter setters, so the same UPDATE is executed per row with a parameter array
/// (the deviation already used by <c>ImportProduct</c>).</item>
/// <item>The generated <c>X_M_ProductPriceVendorBreak</c> of this port exposes <c>M_PriceList_Version_ID</c>,
/// <c>C_BPartner_ID</c>, <c>M_Product_ID</c> and <c>BreakValue</c> as getter-only; those values are written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>, which writes the same columns Java's generated setters write.</item>
/// <item><see cref="MProductPrice"/> takes <see cref="decimal"/> (non-nullable) prices, so Java's
/// <c>p_importPriceList ? imp.getPriceList() : Env.ZERO</c> becomes <c>p_importPriceList ? imp.PriceList ?? 0m : 0m</c>
/// (<c>Env.ZERO</c> → <c>0m</c>: the port has no <c>Env.ZERO</c>; the null normalization only covers the case in which Java
/// would pass <see langword="null"/> into <c>setPrices</c> and fail there).</item>
/// <item>Java's <c>Timestamp</c> string concatenation in <c>pricelist.getName() + " " + imp.getValidFrom()</c> uses the
/// invariant <c>yyyy-MM-dd HH:mm:ss.f</c> shape of <c>Timestamp.toString()</c> (<c>PInstanceLogElement</c> establishes the
/// same shape in this port), and the literal <c>"null"</c> when the date is missing, exactly as Java's concatenation
/// renders a null <c>Timestamp</c>.</item>
/// <item>Java's checked <c>SQLException</c> and <c>throws Exception</c> have no C# counterpart; failures propagate
/// unchecked. <c>Level.SEVERE</c> → <see cref="LogLevel.Severe"/>.</item>
/// </list>
/// </remarks>
public class ImportPriceList : SvrProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Delete old Imported.</summary>
    private bool m_deleteOldImported;

    private bool p_importPriceList = true;
    private bool p_importPriceStd = true;
    private bool p_importPriceLimit = true;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        ProcessInfoParameter[] para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (name == "AD_Client_ID")
            {
                m_AD_Client_ID = para[i].GetParameterAsInt();
            }
            else if (name == "DeleteOldImported")
            {
                m_deleteOldImported = para[i].GetParameterAsString() == "Y";
            }
            else if (name == "IsImportPriceList")
            {
                p_importPriceList = para[i].GetParameterAsString() == "Y";
            }
            else if (name == "IsImportPriceStd")
            {
                p_importPriceStd = para[i].GetParameterAsString() == "Y";
            }
            else if (name == "IsImportPriceLimit")
            {
                p_importPriceLimit = para[i].GetParameterAsString() == "Y";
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
    /// <returns>Message (empty; the results are added as process log lines).</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + m_AD_Client_ID;

        var m_discountschema_id = DB.GetSQLValue(Get_TrxName(),
            "SELECT MIN(M_DiscountSchema_ID) FROM M_DiscountSchema WHERE DiscountType='P' AND IsActive='Y' AND AD_Client_ID=?",
            m_AD_Client_ID);
        if (m_discountschema_id <= 0)
        {
            throw new AdempiereException("Price List Schema not configured");
        }

        //	****	Prepare	****

        //	Delete Old Imported
        if (m_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_PriceList "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Info("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated, EnforcePriceLimit, IsSOPriceList, IsTaxIncluded, PricePrecision
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID, ").Append(m_AD_Client_ID).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID, 0),")
            .Append(" IsActive = COALESCE (IsActive, 'Y'),")
            .Append(" Created = COALESCE (Created, SysDate),")
            .Append(" CreatedBy = COALESCE (CreatedBy, 0),")
            .Append(" Updated = COALESCE (Updated, SysDate),")
            .Append(" UpdatedBy = COALESCE (UpdatedBy, 0),")
            .Append(" EnforcePriceLimit = COALESCE (EnforcePriceLimit, 'N'),")
            .Append(" IsSOPriceList = COALESCE (IsSOPriceList, 'N'),")
            .Append(" IsTaxIncluded = COALESCE (IsTaxIncluded, 'N'),")
            .Append(" PricePrecision = COALESCE (PricePrecision, 2),")
            .Append(" I_ErrorMsg = ' ',")
            .Append(" I_IsImported = 'N' ")
            .Append("WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Reset=" + no);

        //	Set Optional BPartner
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET C_BPartner_ID=(SELECT C_BPartner_ID FROM C_BPartner p")
            .Append(" WHERE I_PriceList.BPartner_Value=p.Value AND I_PriceList.AD_Client_ID=p.AD_Client_ID) ")
            .Append("WHERE C_BPartner_ID IS NULL AND BPartner_Value IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("BPartner=" + no);
        //
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid BPartner,' ")
            .Append("WHERE C_BPartner_ID IS NULL AND BPartner_Value IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid BPartner=" + no);
        }

        //	Product
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET M_Product_ID=(SELECT MAX(M_Product_ID) FROM M_Product p")
            .Append(" WHERE I_PriceList.ProductValue=p.Value AND I_PriceList.AD_Client_ID=p.AD_Client_ID) ")
            .Append("WHERE M_Product_ID IS NULL AND ProductValue IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Product from Value=" + no);
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Product, ' ")
            .Append("WHERE M_Product_ID IS NULL AND (ProductValue IS NOT NULL)")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Product=" + no);
        }

        //	****	Find Price List
        //	Name
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET M_PriceList_ID=(SELECT M_PriceList_ID FROM M_PriceList p")
            .Append(" WHERE I_PriceList.Name=p.Name AND I_PriceList.AD_Client_ID=p.AD_Client_ID) ")
            .Append("WHERE M_PriceList_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Price List Existing Value=" + no);

        //	****	Find Price List Version
        //	List Name (ID) + ValidFrom
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET M_PriceList_Version_ID=(SELECT M_PriceList_Version_ID FROM M_PriceList_Version p")
            .Append(" WHERE I_PriceList.ValidFrom=p.ValidFrom AND I_PriceList.M_PriceList_ID=p.M_PriceList_ID) ")
            .Append("WHERE M_PriceList_ID IS NOT NULL AND M_PriceList_Version_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Price List Version Existing Value=" + no);

        /* UOM For Future USE
        //	Set UOM (System/own)
        sql = new StringBuilder ("UPDATE I_PriceList ")
            .Append("SET X12DE355 = ")
            ...
        */

        //	Set Currency
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET ISO_Code=(SELECT ISO_Code FROM C_Currency c")
            .Append(" INNER JOIN C_AcctSchema a ON (a.C_Currency_ID=c.C_Currency_ID)")
            .Append(" INNER JOIN AD_ClientInfo ci ON (a.C_AcctSchema_ID=ci.C_AcctSchema1_ID)")
            .Append(" WHERE ci.AD_Client_ID=I_PriceList.AD_Client_ID) ")
            .Append("WHERE C_Currency_ID IS NULL AND ISO_Code IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Currency Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET C_Currency_ID=(SELECT C_Currency_ID FROM C_Currency c")
            .Append(" WHERE I_PriceList.ISO_Code=c.ISO_Code AND c.AD_Client_ID IN (0,I_PriceList.AD_Client_ID)) ")
            .Append("WHERE C_Currency_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("doIt- Set Currency=" + no);
        //
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Currency,' ")
            .Append("WHERE C_Currency_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Currency=" + no);
        }

        //	Mandatory Name or PriceListID
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Mandatory Name or PriceListID,' ")
            .Append("WHERE Name IS NULL AND M_PriceList_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Mandatory Name=" + no);
        }

        //	Mandatory ValidFrom or PriceListVersionID
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Mandatory ValidFrom or PriceListVersionID,' ")
            .Append("WHERE ValidFrom IS NULL AND M_PriceList_Version_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Mandatory ValidFrom=" + no);
        }

        //	Mandatory BreakValue if BPartner set
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Mandatory BreakValue,' ")
            .Append("WHERE BreakValue IS NULL AND (C_BPartner_ID IS NOT NULL OR BPartner_Value IS NOT NULL)")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Mandatory BreakValue=" + no);
        }

        CommitEx();

        //	-------------------------------------------------------------------
        var noInsertpp = 0;
        var noUpdatepp = 0;
        var noInsertppvb = 0;
        var noUpdateppvb = 0;
        var noInsertpl = 0;
        var noInsertplv = 0;

        //	Go through Records
        log.Fine("start inserting/updating ...");
        sql = new StringBuilder("SELECT * FROM I_PriceList WHERE I_IsImported='N'")
            .Append(clientCheck);

        //	Java keeps this ResultSet open while it saves/updates rows through the same transaction; ADO.NET allows a
        //	single active reader per connection, so the rows are materialized first (see the type remarks).
        var importRecords = new List<X_I_PriceList>();
        using (var pstmtImport = DB.PrepareStatement(sql.ToString(), null, Get_TrxName()))
        using (var rsImport = pstmtImport.ExecuteReader())
        {
            while (rsImport.Read())
            {
                importRecords.Add(new X_I_PriceList(GetCtx(), rsImport, Get_TrxName()));
            }
        }

        foreach (var imp in importRecords)
        {
            var I_PriceList_ID = imp.I_PriceList_ID;
            var M_PriceList_ID = imp.M_PriceList_ID;
            if (M_PriceList_ID == 0)
            {
                // try to obtain the ID directly from DB
                M_PriceList_ID = DB.GetSQLValue(Get_TrxName(),
                    "SELECT M_PriceList_ID FROM M_PriceList WHERE IsActive='Y' AND AD_Client_ID=? AND Name=?",
                    m_AD_Client_ID, imp.Name);
                if (M_PriceList_ID < 0)
                {
                    M_PriceList_ID = 0;
                }
            }

            var newPriceList = M_PriceList_ID == 0;
            log.Fine("I_PriceList_ID=" + I_PriceList_ID + ", M_PriceList_ID=" + M_PriceList_ID);

            MPriceList pricelist;
            //	PriceList
            if (newPriceList)			//	Insert new Price List
            {
                pricelist = new MPriceList(imp);
                if (pricelist.Save())
                {
                    M_PriceList_ID = pricelist.M_PriceList_ID;
                    log.Finer("Insert Price List");
                    noInsertpl++;
                }
                else
                {
                    var sql0 = new StringBuilder("UPDATE I_PriceList i "
                                                 + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                        .Append(DB.To_String("Insert Price List failed"))
                        .Append("WHERE I_PriceList_ID=").Append(I_PriceList_ID);
                    DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                    continue;
                }
            }
            else
            {
                // NOTE no else clause - if the price list already exists it's not updated
                pricelist = new MPriceList(GetCtx(), M_PriceList_ID, Get_TrxName());
            }

            var M_PriceList_Version_ID = imp.M_PriceList_Version_ID;
            if (M_PriceList_Version_ID == 0)
            {
                // try to obtain the ID directly from DB
                M_PriceList_Version_ID = DB.GetSQLValue(Get_TrxName(),
                    "SELECT M_PriceList_Version_ID FROM M_PriceList_Version WHERE IsActive='Y' AND ValidFrom=? AND M_PriceList_ID=?",
                    imp.ValidFrom, M_PriceList_ID);
                if (M_PriceList_Version_ID < 0)
                {
                    M_PriceList_Version_ID = 0;
                }
            }

            var newPriceListVersion = M_PriceList_Version_ID == 0;
            log.Fine("I_PriceList_ID=" + I_PriceList_ID + ", M_PriceList_Version_ID=" + M_PriceList_Version_ID);

            MPriceListVersion pricelistversion;
            //	PriceListVersion
            if (newPriceListVersion)			//	Insert new Price List Version
            {
                pricelistversion = new MPriceListVersion(pricelist);
                pricelistversion.ValidFrom = imp.ValidFrom;
                //	Java concatenates the Timestamp, see the type remarks for the format.
                pricelistversion.Name = pricelist.Name + " " + (imp.ValidFrom is DateTime validFrom
                    ? validFrom.ToString("yyyy-MM-dd HH:mm:ss.f", CultureInfo.InvariantCulture)
                    : "null");
                pricelistversion.M_DiscountSchema_ID = m_discountschema_id;
                if (pricelistversion.Save())
                {
                    M_PriceList_Version_ID = pricelistversion.M_PriceList_Version_ID;
                    log.Finer("Insert Price List Version");
                    noInsertplv++;
                }
                else
                {
                    var sql0 = new StringBuilder("UPDATE I_PriceList i "
                                                 + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                        .Append(DB.To_String("Insert Price List Version failed"))
                        .Append("WHERE I_PriceList_ID=").Append(I_PriceList_ID);
                    DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                    continue;
                }
            }
            else
            {
                // NOTE no else clause - if the price list version already exists it's not updated
                pricelistversion = new MPriceListVersion(GetCtx(), M_PriceList_Version_ID, Get_TrxName());
            }

            // @TODO: C_UOM is intended for future USE - not useful at this moment

            // If bpartner then insert/update into M_ProductPriceVendorBreak, otherwise insert/update M_ProductPrice
            if (imp.C_BPartner_ID > 0)
            {
                // M_ProductPriceVendorBreak
                var M_ProductPriceVendorBreak_ID = DB.GetSQLValue(Get_TrxName(),
                    "SELECT M_ProductPriceVendorBreak_ID " +
                    "FROM M_ProductPriceVendorBreak " +
                    "WHERE M_PriceList_Version_ID=? AND " +
                    "IsActive='Y' AND " +
                    "C_BPartner_ID=? AND " +
                    "M_Product_ID=? AND " +
                    "BreakValue=?",
                    pricelistversion.M_PriceList_Version_ID, imp.C_BPartner_ID, imp.M_Product_ID, imp.BreakValue);
                if (M_ProductPriceVendorBreak_ID < 0)
                {
                    M_ProductPriceVendorBreak_ID = 0;
                }

                var ppvb = new X_M_ProductPriceVendorBreak(GetCtx(), M_ProductPriceVendorBreak_ID, Get_TrxName());
                var isInsert = false;
                if (M_ProductPriceVendorBreak_ID == 0)
                {
                    //	These columns are getter-only in the ported generated class; Java's generated setters write the
                    //	same columns (see the type remarks).
                    ppvb.Set_ValueOfColumn(X_M_ProductPriceVendorBreak.COLUMNNAME_M_PriceList_Version_ID,
                        pricelistversion.M_PriceList_Version_ID);
                    ppvb.Set_ValueOfColumn(X_M_ProductPriceVendorBreak.COLUMNNAME_C_BPartner_ID, imp.C_BPartner_ID);
                    ppvb.Set_ValueOfColumn(X_M_ProductPriceVendorBreak.COLUMNNAME_M_Product_ID, imp.M_Product_ID);
                    ppvb.Set_ValueOfColumn(X_M_ProductPriceVendorBreak.COLUMNNAME_BreakValue, imp.BreakValue);
                    isInsert = true;
                }

                if (p_importPriceLimit)
                {
                    ppvb.PriceLimit = imp.PriceLimit;
                }

                if (p_importPriceList)
                {
                    ppvb.PriceList = imp.PriceList;
                }

                if (p_importPriceStd)
                {
                    ppvb.PriceStd = imp.PriceStd;
                }

                if (ppvb.Save())
                {
                    if (isInsert)
                    {
                        noInsertppvb++;
                    }
                    else
                    {
                        noUpdateppvb++;
                    }

                    log.Finer("Insert/Update Product Price Vendor Break");
                }
                else
                {
                    var sql0 = new StringBuilder("UPDATE I_PriceList i "
                                                 + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                        .Append(DB.To_String("Insert/Update Product Price Vendor Break Version failed"))
                        .Append("WHERE I_PriceList_ID=").Append(I_PriceList_ID);
                    DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                    continue;
                }
            }
            else
            {
                // M_ProductPrice
                var pp = MProductPrice.Get(GetCtx(), pricelistversion.M_PriceList_Version_ID, imp.M_Product_ID,
                    Get_TrxName());
                var isInsert = false;
                if (pp is not null)
                {
                    if (p_importPriceLimit)
                    {
                        pp.PriceLimit = imp.PriceLimit;
                    }

                    if (p_importPriceList)
                    {
                        pp.PriceList = imp.PriceList;
                    }

                    if (p_importPriceStd)
                    {
                        pp.PriceStd = imp.PriceStd;
                    }
                }
                else
                {
                    pp = new MProductPrice(pricelistversion, imp.M_Product_ID
                        , p_importPriceList ? imp.PriceList ?? 0m : 0m
                        , p_importPriceStd ? imp.PriceStd ?? 0m : 0m
                        , p_importPriceLimit ? imp.PriceLimit ?? 0m : 0m);
                    isInsert = true;
                }

                if (pp.Save())
                {
                    log.Finer("Insert/Update Product Price");
                    if (isInsert)
                    {
                        noInsertpp++;
                    }
                    else
                    {
                        noUpdatepp++;
                    }
                }
                else
                {
                    var sql0 = new StringBuilder("UPDATE I_PriceList i "
                                                 + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||")
                        .Append(DB.To_String("Insert/Update Product Price failed"))
                        .Append("WHERE I_PriceList_ID=").Append(I_PriceList_ID);
                    DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                    continue;
                }
            }

            //	Update I_PriceList
            //	Java re-binds its prepared statement with setInt(1..3) and executes it; see the type remarks.
            no = DB.ExecuteUpdate(
                "UPDATE I_PriceList SET I_IsImported='Y', M_PriceList_ID=?, M_PriceList_Version_ID=?, "
                + "Updated=SysDate, Processed='Y' WHERE I_PriceList_ID=?",
                new object?[] { M_PriceList_ID, M_PriceList_Version_ID, I_PriceList_ID }, Get_TrxName());
            //
            CommitEx();
        }	//	for all I_PriceList

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_PriceList ")
            .Append("SET I_IsImported='N', Updated=SysDate ")
            .Append("WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        AddLog(0, null, noInsertpl, "@M_PriceList_ID@: @Inserted@");
        AddLog(0, null, noInsertplv, "@M_PriceList_Version_ID@: @Inserted@");
        AddLog(0, null, noInsertpp, "Product Price: @Inserted@");
        AddLog(0, null, noUpdatepp, "Product Price: @Updated@");
        AddLog(0, null, noInsertppvb, "@M_ProductPriceVendorBreak_ID@: @Inserted@");
        AddLog(0, null, noUpdateppvb, "@M_ProductPriceVendorBreak_ID@: @Updated@");
        return "";
    }	//	doIt
}	//	ImportProduct
