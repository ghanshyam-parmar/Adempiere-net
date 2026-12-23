using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Products from I_Product.
/// Port of <c>org.compiere.process.ImportProduct</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>ModelValidationEngine.get().fireImportValidate(...)</c> (before and after validation, and after import) is
/// omitted: the engine is not ported (see <c>ModelValidator</c>), so there is no import-validation hook to call.</item>
/// <item><c>MProductPrice</c> is not on disk; price-list rows are read and written through the generated
/// <see cref="X_M_ProductPrice"/> on <c>M_Product_Price</c>. Java's <c>setPrices</c> rounds the three prices to the
/// price-list precision; that needs <c>MPriceListVersion</c>/<c>MPriceList</c>, which are not ported, so the prices are
/// stored unscaled.</item>
/// <item>Java keeps the <c>ResultSet</c> open while saving records; ADO.NET allows a single active reader per
/// connection, so the <c>I_Product</c> rows are materialized first and then processed in the same order.</item>
/// <item>Java prepares the <c>M_Product_PO</c> insert and the <c>I_Product</c> "imported" update once and re-binds them
/// with <c>setInt</c> per row; the port executes the same SQL with a parameter array per row.</item>
/// <item>Java's <c>catch (SQLException)</c>/<c>throw new Exception(...)</c> have no checked counterpart; the affected
/// blocks catch <see cref="Exception"/>.</item>
/// </list>
/// </remarks>
public class ImportProduct : SvrProcess, ImportProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Delete old Imported.</summary>
    private bool m_deleteOldImported;

    /// <summary>Effective.</summary>
    private DateTime? m_DateValue;

    /// <summary>Pricelist to Update.</summary>
    private int p_M_PriceList_Version_ID;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (name == "AD_Client_ID")
            {
                m_AD_Client_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "DeleteOldImported")
            {
                m_deleteOldImported = parameters[i].GetParameterAsString() == "Y";
            }
            else if (name == "M_PriceList_Version_ID")
            {
                p_M_PriceList_Version_ID = parameters[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        m_DateValue ??= DateTime.Now;
    }   //	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = GetWhereClause() ?? "";

        //	****	Prepare	****

        //	Delete Old Imported
        if (m_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_Product "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Info("Delete Old Imported =" + no);
        }

        //	Set Client, Org, IaActive, Created/Updated, 	ProductType
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID, ").Append(m_AD_Client_ID).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID, 0),")
            .Append(" IsActive = COALESCE (IsActive, 'Y'),")
            .Append(" Created = COALESCE (Created, SysDate),")
            .Append(" CreatedBy = COALESCE (CreatedBy, 0),")
            .Append(" Updated = COALESCE (Updated, SysDate),")
            .Append(" UpdatedBy = COALESCE (UpdatedBy, 0),")
            .Append(" ProductType = COALESCE (ProductType, 'I'),")
            .Append(" I_ErrorMsg = ' ', ")
            .Append(" I_IsImported = 'N' ")
            .Append("WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Reset=" + no);

        // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_BEFORE_VALIDATE);
        //	omitted: the validation engine is not ported.

        //	Set Optional BPartner
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET C_BPartner_ID=(SELECT C_BPartner_ID FROM C_BPartner p")
            .Append(" WHERE i.BPartner_Value=p.Value AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE C_BPartner_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("BPartner=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid BPartner,' ")
            .Append("WHERE C_BPartner_ID IS NULL AND BPartner_Value IS NOT NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid BPartner=" + no);
        }

        //	****	Find Product
        //	EAN/UPC
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_ID=(SELECT M_Product_ID FROM M_Product p")
            .Append(" WHERE i.UPC=p.UPC AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE M_Product_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Product Existing UPC=" + no);

        //	Value
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_ID=(SELECT M_Product_ID FROM M_Product p")
            .Append(" WHERE i.Value=p.Value AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE M_Product_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Product Existing Value=" + no);

        //	BP ProdNo
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_ID=(SELECT M_Product_ID FROM M_Product_po p")
            .Append(" WHERE i.C_BPartner_ID=p.C_BPartner_ID")
            .Append(" AND i.VendorProductNo=p.VendorProductNo AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE M_Product_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Product Existing Vendor ProductNo=" + no);

        //	Set Product Category
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET ProductCategory_Value=(SELECT MAX(Value) FROM M_Product_Category")
            .Append(" WHERE IsDefault='Y' AND AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductCategory_Value IS NULL AND M_Product_Category_ID IS NULL")
            .Append(" AND M_Product_ID IS NULL")	//	set category only if product not found
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Category Default Value=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_Category_ID=(SELECT M_Product_Category_ID FROM M_Product_Category c")
            .Append(" WHERE i.ProductCategory_Value=c.Value AND c.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductCategory_Value IS NOT NULL AND M_Product_Category_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Set Category=" + no);

        //	Since 3.8.1 - Set Product Class
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET ProductClass_Value=(SELECT MAX(Value) FROM M_Product_Class")
            .Append(" WHERE IsDefault='Y' AND AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductClass_Value IS NULL AND M_Product_Class_ID IS NULL")
            .Append(" AND M_Product_ID IS NULL")	//	set class only if product not found
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Class Default Value=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_Class_ID=(SELECT M_Product_Class_ID FROM M_Product_Class c")
            .Append(" WHERE i.ProductClass_Value=c.Value AND c.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductClass_Value IS NOT NULL AND M_Product_Class_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Set Class=" + no);

        //	Since 3.8.1 - Set Product Classification
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET ProductClassification_Value=(SELECT MAX(Value) FROM M_Product_Classification")
            .Append(" WHERE IsDefault='Y' AND AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductClassification_Value IS NULL AND M_Product_Classification_ID IS NULL")
            .Append(" AND M_Product_ID IS NULL")	//	set Classification only if product not found
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Classification Default Value=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_Classification_ID=(SELECT M_Product_Classification_ID FROM M_Product_Classification c")
            .Append(" WHERE i.ProductClassification_Value=c.Value AND c.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductClassification_Value IS NOT NULL AND M_Product_Classification_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Set Classification=" + no);

        //	Since 3.8.1 - Set Product Group
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET ProductGroup_Value=(SELECT MAX(Value) FROM M_Product_Group")
            .Append(" WHERE IsDefault='Y' AND AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductGroup_Value IS NULL AND M_Product_Group_ID IS NULL")
            .Append(" AND M_Product_ID IS NULL")	//	set Group only if product not found
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Group Default Value=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET M_Product_Group_ID=(SELECT M_Product_Group_ID FROM M_Product_Group c")
            .Append(" WHERE i.ProductGroup_Value=c.Value AND c.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
            .Append("WHERE ProductGroup_Value IS NOT NULL AND M_Product_Group_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Set Group=" + no);

        //	Copy From Product if Import does not have value
        var strFields = new[]
        {
            "Value", "Name", "Description", "DocumentNote", "Help",
            "UPC", "SKU", "Classification", "ProductType",
            "Discontinued", "DiscontinuedBy", "DiscontinuedAt", "ImageURL", "DescriptionURL",
        };
        for (var i = 0; i < strFields.Length; i++)
        {
            sql = new StringBuilder("UPDATE I_Product i ")
                .Append("SET ").Append(strFields[i]).Append(" = (SELECT ").Append(strFields[i]).Append(" FROM M_Product p")
                .Append(" WHERE i.M_Product_ID=p.M_Product_ID AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
                .Append("WHERE M_Product_ID IS NOT NULL")
                .Append(" AND ").Append(strFields[i]).Append(" IS NULL")
                .Append(" AND I_IsImported='N'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no != 0)
            {
                log.Fine(strFields[i] + " - default from existing Product=" + no);
            }
        }

        var numFields = new[]
        {
            "C_UOM_ID", "M_Product_Category_ID",
            "M_Product_Class_ID", "M_Product_Classification_ID", "M_Product_Group_ID",
            "Volume", "Weight", "ShelfWidth", "ShelfHeight", "ShelfDepth", "UnitsPerPallet",
        };
        for (var i = 0; i < numFields.Length; i++)
        {
            sql = new StringBuilder("UPDATE I_PRODUCT i ")
                .Append("SET ").Append(numFields[i]).Append(" = (SELECT ").Append(numFields[i]).Append(" FROM M_Product p")
                .Append(" WHERE i.M_Product_ID=p.M_Product_ID AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
                .Append("WHERE M_Product_ID IS NOT NULL")
                .Append(" AND (").Append(numFields[i]).Append(" IS NULL OR ").Append(numFields[i]).Append("=0)")
                .Append(" AND I_IsImported='N'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no != 0)
            {
                log.Fine(numFields[i] + " default from existing Product=" + no);
            }
        }

        //	Copy From Product_PO if Import does not have value
        var strFieldsPO = new[]
        {
            "UPC",
            "PriceEffective", "VendorProductNo", "VendorCategory", "Manufacturer",
            "Discontinued", "DiscontinuedBy", "DiscontinuedAt",
        };
        for (var i = 0; i < strFieldsPO.Length; i++)
        {
            sql = new StringBuilder("UPDATE I_PRODUCT i ")
                .Append("SET ").Append(strFieldsPO[i]).Append(" = (SELECT ").Append(strFieldsPO[i])
                .Append(" FROM M_Product_PO p")
                .Append(" WHERE i.M_Product_ID=p.M_Product_ID AND i.C_BPartner_ID=p.C_BPartner_ID AND p.AD_Client_ID=").Append(m_AD_Client_ID).Append(") ")
                .Append("WHERE M_Product_ID IS NOT NULL AND C_BPartner_ID IS NOT NULL")
                .Append(" AND ").Append(strFieldsPO[i]).Append(" IS NULL")
                .Append(" AND I_IsImported='N'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no != 0)
            {
                log.Fine(strFieldsPO[i] + " default from existing Product PO=" + no);
            }
        }

        var numFieldsPO = new[]
        {
            "C_UOM_ID", "C_Currency_ID",
            "PriceList", "PricePO", "RoyaltyAmt",
            "Order_Min", "Order_Pack", "CostPerOrder", "DeliveryTime_Promised",
        };
        for (var i = 0; i < numFieldsPO.Length; i++)
        {
            sql = new StringBuilder("UPDATE I_PRODUCT i ")
                .Append("SET ").Append(numFieldsPO[i]).Append(" = (SELECT ").Append(numFieldsPO[i])
                .Append(" FROM M_Product_PO p")
                .Append(" WHERE i.M_Product_ID=p.M_Product_ID AND i.C_BPartner_ID=p.C_BPartner_ID AND i.AD_Client_ID=p.AD_Client_ID) ")
                .Append("WHERE M_Product_ID IS NOT NULL AND C_BPartner_ID IS NOT NULL")
                .Append(" AND (").Append(numFieldsPO[i]).Append(" IS NULL OR ").Append(numFieldsPO[i]).Append("=0)")
                .Append(" AND I_IsImported='N'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            if (no != 0)
            {
                log.Fine(numFieldsPO[i] + " default from existing Product PO=" + no);
            }
        }

        //	Invalid Category
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid ProdCategory,' ")
            .Append("WHERE M_Product_Category_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Category=" + no);
        }

        //	Set UOM (System/own)
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET X12DE355 = ")
            .Append("(SELECT MAX(X12DE355) FROM C_UOM u WHERE u.IsDefault='Y' AND u.AD_Client_ID IN (0,i.AD_Client_ID)) ")
            .Append("WHERE X12DE355 IS NULL AND C_UOM_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set UOM Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET C_UOM_ID = (SELECT C_UOM_ID FROM C_UOM u WHERE u.X12DE355=i.X12DE355 AND u.AD_Client_ID IN (0,i.AD_Client_ID)) ")
            .Append("WHERE C_UOM_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("Set UOM=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid UOM, ' ")
            .Append("WHERE C_UOM_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid UOM=" + no);
        }

        //	Set Currency
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET ISO_Code=(SELECT ISO_Code FROM C_Currency c")
            .Append(" INNER JOIN C_AcctSchema a ON (a.C_Currency_ID=c.C_Currency_ID)")
            .Append(" INNER JOIN AD_ClientInfo ci ON (a.C_AcctSchema_ID=ci.C_AcctSchema1_ID)")
            .Append(" WHERE ci.AD_Client_ID=i.AD_Client_ID) ")
            .Append("WHERE C_Currency_ID IS NULL AND ISO_Code IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Currency Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET C_Currency_ID=(SELECT C_Currency_ID FROM C_Currency c")
            .Append(" WHERE i.ISO_Code=c.ISO_Code AND c.AD_Client_ID IN (0,i.AD_Client_ID)) ")
            .Append("WHERE C_Currency_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("doIt- Set Currency=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Currency,' ")
            .Append("WHERE C_Currency_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid Currency=" + no);
        }

        //	Verify ProductType
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid ProductType,' ")
            .Append("WHERE ProductType NOT IN ('E','I','R','S')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Invalid ProductType=" + no);
        }

        //	Unique UPC/Value
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Value not unique,' ")
            .Append("WHERE I_IsImported<>'Y'")
            .Append(" AND Value IN (SELECT Value FROM I_Product ii WHERE ii.AD_Client_ID=").Append(m_AD_Client_ID).Append(" GROUP BY Value HAVING COUNT(*) > 1)").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Not Unique Value=" + no);
        }
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=UPC not unique,' ")
            .Append("WHERE I_IsImported<>'Y'")
            .Append(" AND UPC IN (SELECT UPC FROM I_Product ii WHERE ii.AD_Client_ID=").Append(m_AD_Client_ID).Append(" GROUP BY UPC HAVING COUNT(*) > 1)").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Not Unique UPC=" + no);
        }

        //	Mandatory Value
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Mandatory Value,' ")
            .Append("WHERE Value IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("No Mandatory Value=" + no);
        }

        //	Vendor Product No
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET VendorProductNo=Value ")
            .Append("WHERE C_BPartner_ID IS NOT NULL AND VendorProductNo IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Info("VendorProductNo Set to Value=" + no);
        //
        sql = new StringBuilder("UPDATE I_Product i ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=VendorProductNo not unique,' ")
            .Append("WHERE I_IsImported<>'Y'")
            .Append(" AND C_BPartner_ID IS NOT NULL")
            .Append(" AND (C_BPartner_ID, VendorProductNo) IN ")
            .Append(" (SELECT C_BPartner_ID, VendorProductNo FROM I_Product ii WHERE ii.AD_Client_ID=").Append(m_AD_Client_ID).Append(" GROUP BY C_BPartner_ID, VendorProductNo HAVING COUNT(*) > 1)")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        if (no != 0)
        {
            log.Warning("Not Unique VendorProductNo=" + no);
        }

        //	Get Default Tax Category
        var c_TaxCategory_ID = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(
                "SELECT C_TaxCategory_ID FROM C_TaxCategory WHERE IsDefault='Y'" + clientCheck,
                trxName: Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                c_TaxCategory_ID = rs.GetInt32(0);
            }
        }
        catch (Exception e)
        {
            throw new Exception("TaxCategory", e);
        }

        log.Fine("C_TaxCategory_ID=" + c_TaxCategory_ID);

        // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_AFTER_VALIDATE);
        //	omitted: the validation engine is not ported.

        CommitEx();

        //	-------------------------------------------------------------------
        var noInsert = 0;
        var noUpdate = 0;
        var noInsertPO = 0;
        var noUpdatePO = 0;

        //  Check for new Product Class, Classification or Group

        //	Go through Records
        log.Fine("start inserting/updating ...");
        sql = new StringBuilder("SELECT * FROM I_Product WHERE I_IsImported='N'")
            .Append(clientCheck);
        try
        {
            // Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
            var imports = new List<X_I_Product>();
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    imports.Add(new X_I_Product(GetCtx(), rs, Get_TrxName()));
                }
            }

            //	Insert Product from Import (M_Product_PO)
            //	Java prepares this statement once and re-binds its three parameters per row.
            const string InsertProductPoSql = "INSERT INTO M_Product_PO (M_Product_ID,C_BPartner_ID, "
                                              + "AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                                              + "IsCurrentVendor,C_UOM_ID,C_Currency_ID,UPC,"
                                              + "PriceList,PricePO,RoyaltyAmt,PriceEffective,"
                                              + "VendorProductNo,VendorCategory,Manufacturer,"
                                              + "Discontinued,DiscontinuedBy, DiscontinuedAt, Order_Min,Order_Pack,"
                                              + "CostPerOrder,DeliveryTime_Promised) "
                                              + "SELECT ?,?, "
                                              + "AD_Client_ID,AD_Org_ID,'Y',SysDate,CreatedBy,SysDate,UpdatedBy,"
                                              + "'Y',C_UOM_ID,C_Currency_ID,UPC,"
                                              + "PriceList,PricePO,RoyaltyAmt,PriceEffective,"
                                              + "VendorProductNo,VendorCategory,Manufacturer,"
                                              + "Discontinued,DiscontinuedBy, DiscontinuedAt, Order_Min,Order_Pack,"
                                              + "CostPerOrder,DeliveryTime_Promised "
                                              + "FROM I_Product "
                                              + "WHERE I_Product_ID=?";

            //	Set Imported = Y
            const string SetImportedSql = "UPDATE I_Product SET I_IsImported='Y', M_Product_ID=?, "
                                           + "Updated=SysDate, Processed='Y' WHERE I_Product_ID=?";

            foreach (var imp in imports)
            {
                var i_Product_ID = imp.I_Product_ID;
                var m_Product_ID = imp.M_Product_ID;
                var c_BPartner_ID = imp.C_BPartner_ID;
                var newProduct = m_Product_ID == 0;
                log.Fine("I_Product_ID=" + i_Product_ID + ", M_Product_ID=" + m_Product_ID
                         + ", C_BPartner_ID=" + c_BPartner_ID);

                // Since 3.8.1 Check and add product Class, Classification and Group
                var saveNeeded = false;
                // Class
                if (imp.M_Product_Class_ID == 0
                    && !global::Compiere.Util.Util.IsEmpty(imp.ProductClass_Value)
                    && !global::Compiere.Util.Util.IsEmpty(imp.ProductClass_Name))
                {
                    var value = imp.ProductClass_Value;
                    var whereClause = "VALUE= '" + value + "'";
                    // Have we already added it?
                    var pClass = MTable.Get(GetCtx(), X_M_Product_Class.Table_ID)!
                        .CreateQuery(whereClause, Get_TrxName())  // will lock the table
                        .SetOnlyActiveRecords(true)
                        .SetClient_ID()
                        .First<X_M_Product_Class>();
                    if (pClass is null)
                    {
                        pClass = new X_M_Product_Class(GetCtx(), 0, Get_TrxName());
                        pClass.Value = imp.ProductClass_Value;
                        pClass.Name = imp.ProductClass_Name;
                        pClass.SetIsActive(true);
                        pClass.IsDefault = "N";
                        pClass.SaveEx();
                    }

                    imp.M_Product_Class_ID = pClass.M_Product_Class_ID;
                    pClass = null;
                    saveNeeded = true;
                }

                // Classification
                if (imp.M_Product_Classification_ID == 0
                    && !global::Compiere.Util.Util.IsEmpty(imp.ProductClassification_Value)
                    && !global::Compiere.Util.Util.IsEmpty(imp.ProductClassification_Name))
                {
                    var value = imp.ProductClassification_Value;
                    var whereClause = "VALUE= '" + value + "'";
                    // Have we already added it?
                    var pClassification = MTable.Get(GetCtx(), X_M_Product_Classification.Table_ID)!
                        .CreateQuery(whereClause, Get_TrxName())  // will lock the table
                        .SetOnlyActiveRecords(true)
                        .SetClient_ID()
                        .First<X_M_Product_Classification>();
                    if (pClassification is null)
                    {
                        pClassification = new X_M_Product_Classification(GetCtx(), 0, Get_TrxName());
                        pClassification.Value = imp.ProductClassification_Value;
                        pClassification.Name = imp.ProductClassification_Name;
                        pClassification.SetIsActive(true);
                        pClassification.IsDefault = "N";
                        pClassification.SaveEx();
                    }

                    imp.M_Product_Classification_ID = pClassification.M_Product_Classification_ID;
                    pClassification = null;
                    saveNeeded = true;
                }

                // Group
                if (imp.M_Product_Group_ID == 0
                    && !global::Compiere.Util.Util.IsEmpty(imp.ProductGroup_Value)
                    && !global::Compiere.Util.Util.IsEmpty(imp.ProductGroup_Name))
                {
                    var value = imp.ProductGroup_Value;
                    var whereClause = "VALUE= '" + value + "'";
                    // Have we already added it?
                    var pGroup = MTable.Get(GetCtx(), X_M_Product_Group.Table_ID)!
                        .CreateQuery(whereClause, Get_TrxName())  // will lock the table
                        .SetOnlyActiveRecords(true)
                        .SetClient_ID()
                        .First<X_M_Product_Group>();
                    if (pGroup is null)
                    {
                        pGroup = new X_M_Product_Group(GetCtx(), 0, Get_TrxName());
                        pGroup.Value = imp.ProductGroup_Value;
                        pGroup.Name = imp.ProductGroup_Name;
                        pGroup.SetIsActive(true);
                        pGroup.IsDefault = "N";
                        pGroup.SaveEx();
                    }

                    imp.M_Product_Group_ID = pGroup.M_Product_Group_ID;
                    pGroup = null;
                    saveNeeded = true;
                }

                if (saveNeeded)
                {
                    imp.SaveEx();
                }

                //	Product
                if (newProduct)			//	Insert new Product
                {
                    var product = new MProduct(imp);
                    product.C_TaxCategory_ID = c_TaxCategory_ID;
                    // ModelValidationEngine.get().fireImportValidate(this, imp, product, ImportValidator.TIMING_AFTER_IMPORT);
                    //	omitted: the validation engine is not ported.
                    if (product.Save())
                    {
                        m_Product_ID = product.M_Product_ID;
                        log.Finer("Insert Product");
                        noInsert++;
                    }
                    else
                    {
                        var sql0 = new StringBuilder("UPDATE I_Product i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||").Append(DB.To_String("Insert Product failed"))
                            .Append("WHERE I_Product_ID=").Append(i_Product_ID);
                        DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                        continue;
                    }
                }
                else					//	Update Product
                {
                    var sqlt = "UPDATE M_PRODUCT "
                               + "SET (Value,Name,Description,DocumentNote,Help,"
                               + "UPC,SKU,C_UOM_ID,M_Product_Category_ID,Classification,ProductType,"
                               + "M_Product_Class_ID, M_Product_Classification_ID, M_Product_Group_ID,"
                               + "Volume,Weight,ShelfWidth,ShelfHeight,ShelfDepth,UnitsPerPallet,"
                               + "Discontinued,DiscontinuedBy, DiscontinuedAt, Updated,UpdatedBy)= "
                               + "(SELECT Value,Name,Description,DocumentNote,Help,"
                               + "UPC,SKU,C_UOM_ID,M_Product_Category_ID,Classification,ProductType,"
                               + "M_Product_Class_ID, M_Product_Classification_ID, M_Product_Group_ID,"
                               + "Volume,Weight,ShelfWidth,ShelfHeight,ShelfDepth,UnitsPerPallet,"
                               + "Discontinued,DiscontinuedBy, DiscontinuedAt, SysDate,UpdatedBy"
                               + " FROM I_Product WHERE I_Product_ID=" + i_Product_ID + ") "
                               + "WHERE M_Product_ID=" + m_Product_ID;

                    try
                    {
                        no = DB.ExecuteUpdateEx(sqlt, Get_TrxName());
                        log.Finer("Update Product = " + no);
                        noUpdate++;
                    }
                    catch (Exception ex)
                    {
                        log.Warning("Update Product - " + ex);
                        var sql0 = new StringBuilder("UPDATE I_Product i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||").Append(DB.To_String("Update Product: " + ex))
                            .Append("WHERE I_Product_ID=").Append(i_Product_ID);
                        DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                        continue;
                    }
                }

                //	Do we have PO Info
                if (c_BPartner_ID != 0)
                {
                    no = 0;
                    //	If Product existed, Try to Update first
                    if (!newProduct)
                    {
                        var sqlt = "UPDATE M_Product_PO "
                                   + "SET (IsCurrentVendor,C_UOM_ID,C_Currency_ID,UPC,"
                                   + "PriceList,PricePO,RoyaltyAmt,PriceEffective,"
                                   + "VendorProductNo,VendorCategory,Manufacturer,"
                                   + "Discontinued,DiscontinuedBy, DiscontinuedAt, Order_Min,Order_Pack,"
                                   + "CostPerOrder,DeliveryTime_Promised,Updated,UpdatedBy)= "
                                   + "(SELECT CAST('Y' AS CHAR),C_UOM_ID,C_Currency_ID,UPC,"	//jz fix EDB unknown datatype error
                                   + "PriceList,PricePO,RoyaltyAmt,PriceEffective,"
                                   + "VendorProductNo,VendorCategory,Manufacturer,"
                                   + "Discontinued,DiscontinuedBy, DiscontinuedAt, Order_Min,Order_Pack,"
                                   + "CostPerOrder,DeliveryTime_Promised,SysDate,UpdatedBy"
                                   + " FROM I_Product"
                                   + " WHERE I_Product_ID=" + i_Product_ID + ") "
                                   + "WHERE M_Product_ID=" + m_Product_ID + " AND C_BPartner_ID=" + c_BPartner_ID;
                        try
                        {
                            no = DB.ExecuteUpdateEx(sqlt, Get_TrxName());
                            log.Finer("Update Product_PO = " + no);
                            noUpdatePO++;
                        }
                        catch (Exception ex)
                        {
                            log.Warning("Update Product_PO - " + ex);
                            noUpdate--;
                            Rollback();
                            var sql0 = new StringBuilder("UPDATE I_Product i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||").Append(DB.To_String("Update Product_PO: " + ex))
                                .Append("WHERE I_Product_ID=").Append(i_Product_ID);
                            DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                            continue;
                        }
                    }

                    if (no == 0)		//	Insert PO
                    {
                        try
                        {
                            no = DB.ExecuteUpdateEx(InsertProductPoSql,
                                new object?[] { m_Product_ID, c_BPartner_ID, i_Product_ID }, Get_TrxName());
                            log.Finer("Insert Product_PO = " + no);
                            noInsertPO++;
                        }
                        catch (Exception ex)
                        {
                            log.Warning("Insert Product_PO - " + ex);
                            noInsert--;			//	assume that product also did not exist
                            Rollback();
                            var sql0 = new StringBuilder("UPDATE I_Product i ")
                                .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||").Append(DB.To_String("Insert Product_PO: " + ex))
                                .Append("WHERE I_Product_ID=").Append(i_Product_ID);
                            DB.ExecuteUpdate(sql0.ToString(), parameters: null, trxName: Get_TrxName());
                            continue;
                        }
                    }
                }	//	C_BPartner_ID != 0

                //	Price List
                if (p_M_PriceList_Version_ID != 0)
                {
                    var priceList = imp.PriceList ?? 0m;
                    var priceStd = imp.PriceStd ?? 0m;
                    var priceLimit = imp.PriceLimit ?? 0m;
                    if (priceStd != 0m || priceLimit != 0m || priceList != 0m)
                    {
                        var pp = GetProductPrice(p_M_PriceList_Version_ID, m_Product_ID);
                        if (pp is null)
                        {
                            pp = new X_M_ProductPrice(GetCtx(), 0, Get_TrxName());
                            pp.Set_ValueOfColumn(X_M_ProductPrice.COLUMNNAME_M_PriceList_Version_ID, p_M_PriceList_Version_ID);
                            pp.Set_ValueOfColumn(X_M_ProductPrice.COLUMNNAME_M_Product_ID, m_Product_ID);
                        }

                        // Java calls setPrices(PriceList, PriceStd, PriceLimit), which also scales to the price-list
                        // precision; that scaling needs MPriceListVersion/MPriceList (not ported).
                        pp.PriceLimit = priceLimit;
                        pp.PriceList = priceList;
                        pp.PriceStd = priceStd;
                        // ModelValidationEngine.get().fireImportValidate(this, imp, pp, ImportValidator.TIMING_AFTER_IMPORT);
                        //	omitted: the validation engine is not ported.
                        pp.SaveEx();
                    }
                }

                //	Update I_Product
                no = DB.ExecuteUpdateEx(SetImportedSql, new object?[] { m_Product_ID, i_Product_ID }, Get_TrxName());
                //
                CommitEx();
            }	//	for all I_Product
        }
        catch (Exception)
        {
            // Java swallows the SQL exception of the whole import loop.
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_Product ")
            .Append("SET I_IsImported='N', Updated=SysDate ")
            .Append("WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        AddLog(0, null, noInsert, "@M_Product_ID@: @Inserted@");
        AddLog(0, null, noUpdate, "@M_Product_ID@: @Updated@");
        AddLog(0, null, noInsertPO, "@M_Product_ID@ @Purchase@: @Inserted@");
        AddLog(0, null, noUpdatePO, "@M_Product_ID@ @Purchase@: @Updated@");
        return "";
    }	//	doIt

    /// <summary>
    /// Reads the price-list row of a product.
    /// </summary>
    /// <remarks>
    /// Substitution for <c>MProductPrice.get(ctx, M_PriceList_Version_ID, M_Product_ID, trxName)</c>: the same query is
    /// executed over <c>M_Product_Price</c> and the row is returned as <see cref="X_M_ProductPrice"/>.
    /// </remarks>
    /// <param name="m_PriceList_Version_ID">Price list version.</param>
    /// <param name="m_Product_ID">Product.</param>
    /// <returns>The price-list row, or <see langword="null"/>.</returns>
    private X_M_ProductPrice? GetProductPrice(int m_PriceList_Version_ID, int m_Product_ID)
    {
        var whereClause = X_M_ProductPrice.COLUMNNAME_M_PriceList_Version_ID + "=? AND "
                          + X_M_ProductPrice.COLUMNNAME_M_Product_ID + "=?";
        return new Query(GetCtx(), I_M_ProductPrice.Table_Name, whereClause, Get_TrxName())
            .SetParameters(m_PriceList_Version_ID, m_Product_ID)
            .First<X_M_ProductPrice>();
    }

    /// <summary>The table being imported into.</summary>
    public string? GetImportTableName() => X_I_Product.Table_Name;

    /// <summary>The where clause of the import.</summary>
    public string? GetWhereClause() => " AND AD_Client_ID=" + m_AD_Client_ID;
}	//	ImportProduct
