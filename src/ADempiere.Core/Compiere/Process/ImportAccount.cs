using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Accounts from I_ElementValue.
/// Port of <c>org.compiere.process.ImportAccount</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item><c>PreparedStatement</c> → <see cref="DB.PrepareStatement"/> with a positional parameter array, because the
/// port binds the parameters when the statement is created.</item>
/// <item>Java prepares the <c>AD_TreeNode</c> update once and re-binds it per row
/// (<c>ResultSet.TYPE_FORWARD_ONLY</c>/<c>CONCUR_UPDATABLE</c> has no ADO.NET counterpart); the port executes the same
/// SQL per row with a parameter array.</item>
/// <item>Java keeps the <c>ResultSet</c> open while it saves records and while <c>updateDefaultAccounts</c> runs nested
/// statements. ADO.NET allows a single active reader per connection, so the affected <c>I_ElementValue</c>,
/// <c>AD_TreeNode</c>, <c>C_AcctSchema_Element</c> and <c>C_ValidCombination</c> rows are materialized first and then
/// processed in the same order.</item>
/// <item>Java's checked <c>SQLException</c> has no counterpart; the blocks catch <see cref="Exception"/>, and the
/// <c>throw new Exception("create", e)</c> of the record loop is kept as-is.</item>
/// <item><c>impEV.getC_Charge()</c> (a <c>get_ValueAsPO</c> accessor of the generated import class) becomes a
/// <see cref="MCharge"/> loaded from <c>C_Charge_ID</c>.</item>
/// <item><c>chargeAcct.getCh_Expense_A()</c>/<c>getCh_Revenue_A()</c> (the same accessor pattern for the accounting
/// columns of <c>C_Charge_Acct</c>) are read as the <c>C_ValidCombination</c> id and loaded through
/// <see cref="MAccount.GetValidCombination"/>.</item>
/// <item>Java's generated setters <c>setAD_Org_ID</c>, <c>setC_AcctSchema_ID</c> and <c>setC_Charge_ID</c> have no
/// setter in the generated C# classes (those columns are emitted read-only); the equivalent write is
/// <see cref="PO.Set_ValueOfColumn"/>.</item>
/// <item>Java names the accounting-schema variable <c>as</c>, which is a C# keyword; it is <c>acctSchema</c> here.</item>
/// </list>
/// </remarks>
public class ImportAccount : SvrProcess
{
    /// <summary>Client to be imported to.</summary>
    private int m_AD_Client_ID;

    /// <summary>Default Element.</summary>
    private int m_C_Element_ID;

    /// <summary>Update Default Accounts.</summary>
    private bool m_updateDefaultAccounts;

    /// <summary>Create New Combination.</summary>
    private bool m_createNewCombination = true;

    /// <summary>Delete old Imported.</summary>
    private bool m_deleteOldImported;

    /// <summary>Effective.</summary>
    private DateTime? m_DateValue;

    private const int UPDATE_ERROR = 0;
    private const int UPDATE_YES = 1;
    private const int UPDATE_SAME = 2;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var parameters = GetParameter();
        for (var i = 0; i < parameters.Length; i++)
        {
            var name = parameters[i].GetParameterName();
            if (parameters[i].GetParameter() is null)
            {
                // Java skips parameters without a value.
            }
            else if (name == "AD_Client_ID")
            {
                m_AD_Client_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "C_Element_ID")
            {
                m_C_Element_ID = parameters[i].GetParameterAsInt();
            }
            else if (name == "UpdateDefaultAccounts")
            {
                m_updateDefaultAccounts = parameters[i].GetParameterAsString() == "Y";
            }
            else if (name == "CreateNewCombination")
            {
                m_createNewCombination = parameters[i].GetParameterAsString() == "Y";
            }
            else if (name == "DeleteOldImported")
            {
                m_deleteOldImported = parameters[i].GetParameterAsString() == "Y";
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
        var clientCheck = " AND AD_Client_ID=" + m_AD_Client_ID;

        //	****	Prepare	****

        //	Delete Old Imported
        if (m_deleteOldImported)
        {
            sql = new StringBuilder("DELETE I_ElementValue " + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID, ").Append(m_AD_Client_ID).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID, 0),")
            .Append(" IsActive = COALESCE (IsActive, 'Y'),")
            .Append(" Created = COALESCE (Created, SysDate),")
            .Append(" CreatedBy = COALESCE (CreatedBy, 0),")
            .Append(" Updated = COALESCE (Updated, SysDate),")
            .Append(" UpdatedBy = COALESCE (UpdatedBy, 0),")
            .Append(" I_ErrorMsg = ' ', ")
            .Append(" Processed = 'N', ")
            .Append(" I_IsImported = 'N' ")
            .Append("WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Reset=" + no);

        //	****	Prepare	****

        //	Set Element
        if (m_C_Element_ID != 0)
        {
            sql = new StringBuilder("UPDATE I_ElementValue ")
                .Append("SET ElementName=(SELECT Name FROM C_Element WHERE C_Element_ID=").Append(m_C_Element_ID).Append(") ")
                .Append("WHERE ElementName IS NULL AND C_Element_ID IS NULL")
                .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Set Element Default=" + no);
        }
        //
        sql = new StringBuilder("UPDATE I_ElementValue i ")
            .Append("SET C_Element_ID = (SELECT C_Element_ID FROM C_Element e")
            .Append(" WHERE i.ElementName=e.Name AND i.AD_Client_ID=e.AD_Client_ID)")
            .Append("WHERE C_Element_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Element=" + no);
        //
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Element, ' ")
            .Append("WHERE C_Element_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid Element=" + no);

        //	No Name, Value
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Name, ' ")
            .Append("WHERE (Value IS NULL OR Name IS NULL)")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid Name=" + no);

        //	Set Column
        sql = new StringBuilder("UPDATE I_ElementValue i ")
            .Append("SET AD_Column_ID = (SELECT AD_Column_ID FROM AD_Column c")
            .Append(" WHERE UPPER(i.Default_Account)=UPPER(c.ColumnName)")
            .Append(" AND c.AD_Table_ID IN (315,266) AND AD_Reference_ID=25) ")
            .Append("WHERE Default_Account IS NOT NULL AND AD_Column_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Column=" + no);
        //
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Column, ' ")
            .Append("WHERE AD_Column_ID IS NULL AND Default_Account IS NOT NULL")
            .Append(" AND UPPER(Default_Account)<>'DEFAULT_ACCT'")		//	ignore default account
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid Column=" + no);

        //	Set Post* Defaults (ignore errors)
        var yColumns = new[] { "PostActual", "PostBudget", "PostStatistical", "PostEncumbrance" };
        for (var i = 0; i < yColumns.Length; i++)
        {
            sql = new StringBuilder("UPDATE I_ElementValue SET ")
                .Append(yColumns[i]).Append("='Y' WHERE ")
                .Append(yColumns[i]).Append(" IS NULL OR ")
                .Append(yColumns[i]).Append(" NOT IN ('Y','N')")
                .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
            log.Fine("Set " + yColumns[i] + " Default=" + no);
        }
        //	Summary
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET IsSummary='N' ")
            .Append("WHERE IsSummary IS NULL OR IsSummary NOT IN ('Y','N')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set IsSummary Default=" + no);

        //	Doc Controlled
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET IsDocControlled = CASE WHEN AD_Column_ID IS NOT NULL THEN 'Y' ELSE 'N' END ")
            .Append("WHERE IsDocControlled IS NULL OR IsDocControlled NOT IN ('Y','N')")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set IsDocumentControlled Default=" + no);

        //	Check Account Type A (E) L M O R
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET AccountType='E' ")
            .Append("WHERE AccountType IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set AccountType Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid AccountType, ' ")
            .Append("WHERE AccountType NOT IN ('A','E','L','M','O','R')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid AccountType=" + no);

        //	Check Account Sign (N) C B
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET AccountSign='N' ")
            .Append("WHERE AccountSign IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set AccountSign Default=" + no);
        //
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid AccountSign, ' ")
            .Append("WHERE AccountSign NOT IN ('N','C','D')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid AccountSign=" + no);

        //	No Value
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=No Key, ' ")
            .Append("WHERE (Value IS NULL OR Value='')")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Invalid Key=" + no);

        //	****	Update ElementValue from existing
        sql = new StringBuilder("UPDATE I_ElementValue i ")
            .Append("SET C_ElementValue_ID=(SELECT C_ElementValue_ID FROM C_ElementValue ev")
            .Append(" INNER JOIN C_Element e ON (ev.C_Element_ID=e.C_Element_ID)")
            .Append(" WHERE i.C_Element_ID=e.C_Element_ID AND i.AD_Client_ID=e.AD_Client_ID")
            .Append(" AND i.Value=ev.Value) ")
            .Append("WHERE C_ElementValue_ID IS NULL")
            .Append(" AND I_IsImported='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Found ElementValue=" + no);

        //  update Charge
        sql = new StringBuilder("UPDATE I_ElementValue i ")
            .Append("SET C_Charge_ID = (SELECT C_Charge_ID FROM C_Charge c")
            .Append(" WHERE i.ChargeName=c.Name AND i.AD_Client_ID=c.AD_Client_ID)")
            .Append("WHERE C_Charge_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Charge=" + no);

        //  update Tax Category
        sql = new StringBuilder("UPDATE I_ElementValue i ")
            .Append("SET C_TaxCategory_ID = (SELECT C_TaxCategory_ID FROM C_TaxCategory c")
            .Append(" WHERE i.TaxCategoryName=c.Name AND i.AD_Client_ID=c.AD_Client_ID)")
            .Append("WHERE C_TaxCategory_ID IS NULL")
            .Append(" AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Set Tax Category=" + no);

        CommitEx();

        //	-------------------------------------------------------------------
        var noInsert = 0;
        var noUpdate = 0;

        //	Go through Records
        sql = new StringBuilder("SELECT * ")
            .Append("FROM I_ElementValue ")
            .Append("WHERE I_IsImported='N'").Append(clientCheck)
            .Append(" ORDER BY I_ElementValue_ID");
        try
        {
            // Java iterates the open ResultSet while saving; the rows are materialized first (see the type remarks).
            var imports = new List<X_I_ElementValue>();
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    imports.Add(new X_I_ElementValue(GetCtx(), rs, Get_TrxName()));
                }
            }

            foreach (var importElementValue in imports)
            {
                var elementValueId = importElementValue.C_ElementValue_ID;
                var importElementValueId = importElementValue.I_ElementValue_ID;

                //	****	Create/Update ElementValue
                if (elementValueId == 0)		//	New
                {
                    var elementValue = new MElementValue(importElementValue);
                    if (elementValue.Save())
                    {
                        noInsert++;
                        if (elementValue.IsSummary != "Y")
                        {
                            UpdateCharge(importElementValue, elementValue);
                        }

                        importElementValue.C_ElementValue_ID = elementValue.C_ElementValue_ID;
                        importElementValue.I_IsImported = "Y";
                        importElementValue.SaveEx();
                    }
                    else
                    {
                        sql = new StringBuilder("UPDATE I_ElementValue i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||").Append(DB.To_String("Insert ElementValue "))
                            .Append("WHERE I_ElementValue_ID=").Append(importElementValueId);
                        DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                    }
                }
                else							//	Update existing
                {
                    var elementValue = new MElementValue(GetCtx(), elementValueId, Get_TrxName());
                    if (elementValue.GetID() != elementValueId)
                    {
                        // Java has an empty block here.
                    }

                    elementValue.Set(importElementValue);
                    if (elementValue.Save())
                    {
                        noUpdate++;
                        if (elementValue.IsSummary != "Y")
                        {
                            UpdateCharge(importElementValue, elementValue);
                        }

                        importElementValue.I_IsImported = "Y";
                        importElementValue.SaveEx();
                    }
                    else
                    {
                        sql = new StringBuilder("UPDATE I_ElementValue i ")
                            .Append("SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||").Append(DB.To_String("Update ElementValue"))
                            .Append("WHERE I_ElementValue_ID=").Append(importElementValueId);
                        DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                    }
                }
            }	//	for all I_ElementValue
        }
        catch (Exception e)
        {
            throw new Exception("create", e);
        }

        //	Set Error to indicator to not imported
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_IsImported='N', Updated=SysDate ")
            .Append("WHERE I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@Errors@");
        AddLog(0, null, noInsert, "@C_ElementValue_ID@: @Inserted@");
        AddLog(0, null, noUpdate, "@C_ElementValue_ID@: @Updated@");

        CommitEx();

        //	*****	Set Parent
        sql = new StringBuilder("UPDATE I_ElementValue i ")
            .Append("SET ParentElementValue_ID=(SELECT C_ElementValue_ID")
            .Append(" FROM C_ElementValue ev WHERE i.C_Element_ID=ev.C_Element_ID")
            .Append(" AND i.ParentValue=ev.Value AND i.AD_Client_ID=ev.AD_Client_ID) ")
            .Append("WHERE ParentElementValue_ID IS NULL")
            .Append(" AND I_IsImported='Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Found Parent ElementValue=" + no);
        //
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET I_ErrorMsg=I_ErrorMsg||'Info=ParentNotFound, ' ")
            .Append("WHERE ParentElementValue_ID IS NULL AND ParentValue IS NOT NULL")
            .Append(" AND I_IsImported='Y' AND Processed='N'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Config("Not Found Parent ElementValue=" + no);
        //
        sql = new StringBuilder("SELECT i.ParentElementValue_ID, i.I_ElementValue_ID,")
            .Append(" e.AD_Tree_ID, i.C_ElementValue_ID, i.Value||'-'||i.Name AS Info ")
            .Append("FROM I_ElementValue i")
            .Append(" INNER JOIN C_Element e ON (i.C_Element_ID=e.C_Element_ID) ")
            .Append("WHERE i.C_ElementValue_ID IS NOT NULL AND e.AD_Tree_ID IS NOT NULL")
            .Append(" AND i.ParentElementValue_ID IS NOT NULL")
            .Append(" AND i.I_IsImported='Y' AND Processed='N' AND i.AD_Client_ID=").Append(m_AD_Client_ID);
        var noParentUpdate = 0;
        try
        {
            // Java iterates the open ResultSet while updating; the rows are materialized first (see the type remarks).
            var parentRows = new List<(int Parent, int SeqNo, int Tree, int Node, string? Info)>();
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    parentRows.Add((rs.GetInt32(0), rs.GetInt32(1), rs.GetInt32(2), rs.GetInt32(3),
                        rs.IsDBNull(4) ? null : rs.GetString(4)));
                }
            }

            //
            const string UpdateSql = "UPDATE AD_TreeNode SET Parent_ID=?, SeqNo=? "
                                     + "WHERE AD_Tree_ID=? AND Node_ID=?";
            // Java prepares this statement once with an updatable result set and re-binds it per row; the port
            // re-binds the same SQL per row through a parameter array.
            foreach (var (parent, seqNo, tree, node, info) in parentRows)
            {
                try
                {
                    no = DB.ExecuteUpdateEx(UpdateSql, new object?[] { parent, seqNo, tree, node }, Get_TrxName());
                    noParentUpdate += no;
                }
                catch (Exception ex)
                {
                    log.Log(LogLevel.Severe, "(ParentUpdate)", ex);
                    no = 0;
                }

                if (no == 0)
                {
                    log.Info("Parent not found for " + info);
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "(ParentUpdateLoop) " + sql, e);
        }

        AddLog(0, null, noParentUpdate, "@ParentElementValue_ID@: @Updated@");

        CommitEx();

        //	Reset Processing Flag
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET Processing='-'")
            // Java concatenates "'-'" directly with "WHERE" (no blank), so this statement is invalid and
            // DB.executeUpdate swallows the error; the text is kept verbatim.
            .Append("WHERE I_IsImported='Y' AND Processed='N' AND Processing='Y'")
            .Append(" AND C_ElementValue_ID IS NOT NULL")
            .Append(clientCheck);
        if (m_updateDefaultAccounts)
        {
            sql.Append(" AND AD_Column_ID IS NULL");
        }

        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Reset Processing Flag=" + no);

        if (m_updateDefaultAccounts)
        {
            UpdateDefaults(clientCheck);
        }

        //	Update Description
        sql = new StringBuilder("SELECT * FROM C_ValidCombination vc ")
            .Append("WHERE EXISTS (SELECT * FROM I_ElementValue i ")
            .Append("WHERE vc.Account_ID=i.C_ElementValue_ID)");
        // Java builds this query and immediately overwrites it; kept for line parity.

        //	Done
        sql = new StringBuilder("UPDATE I_ElementValue ")
            .Append("SET Processing='N', Processed='Y'")
            .Append("WHERE I_IsImported='Y'")
            .Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        log.Fine("Processed=" + no);

        return "";
    }	//	doIt

    /// <summary>
    /// Creates/updates the charge of an imported element value and its accounting.
    /// </summary>
    /// <param name="impEV">Import record.</param>
    /// <param name="ev">Saved element value.</param>
    private void UpdateCharge(X_I_ElementValue impEV, MElementValue ev)
    {
        // Java calls impEV.getC_Charge(); the generated import class only carries the C_Charge_ID, so the charge is loaded.
        var charge = new MCharge(GetCtx(), impEV.C_Charge_ID, Get_TrxName());
        if (charge.GetID() == 0 && !global::Compiere.Util.Util.IsEmpty(impEV.ChargeName))
        {
            charge.Name = impEV.ChargeName;
            charge.Set_ValueOfColumn("AD_Org_ID", 0);
            if (impEV.C_TaxCategory_ID == 0)
            {
                const string Sql = "SELECT C_TaxCategory_ID FROM C_TaxCategory WHERE AD_Client_ID = ? ORDER BY IsDefault DESC ";
                var taxc = DB.GetSQLValue(Get_TrxName(), Sql, m_AD_Client_ID);
                charge.C_TaxCategory_ID = taxc;
            }
            else
            {
                charge.C_TaxCategory_ID = impEV.C_TaxCategory_ID;
            }

            charge.SaveEx();
            impEV.C_Charge_ID = charge.C_Charge_ID;
        }

        // add/update charge accounting
        if (ev is not null && !charge.Is_New())
        {
            // for accounting schemas
            foreach (var acctSchema in MAcctSchema.GetClientAcctSchema(GetCtx(), m_AD_Client_ID))
            {
                // with the same Account Element as the import
                if (acctSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Account)!.C_Element_ID
                    == ev.C_Element_ID)
                {
                    var chargeAcct = MChargeAcct.Get(acctSchema, charge.C_Charge_ID, Get_TrxName());
                    if (chargeAcct is null)
                    {
                        chargeAcct = new MChargeAcct(GetCtx(), 0, Get_TrxName());
                        chargeAcct.Set_ValueOfColumn("AD_Org_ID", charge.AD_Org_ID);
                        chargeAcct.Set_ValueOfColumn("C_AcctSchema_ID", acctSchema.C_AcctSchema_ID);
                        chargeAcct.Set_ValueOfColumn("C_Charge_ID", charge.C_Charge_ID);
                    }

                    var expenseAccount = GetAccountOfColumn(chargeAcct, X_C_Charge_Acct.COLUMNNAME_Ch_Expense_Acct);
                    expenseAccount ??= MAccount.GetDefault(acctSchema, true); //  optional null

                    if (expenseAccount.Account_ID != ev.C_ElementValue_ID)
                    {
                        var account = MAccount.Get(Env.GetCtx(),
                            charge.AD_Client_ID,
                            charge.AD_Org_ID,
                            acctSchema.C_AcctSchema_ID,
                            ev.C_ElementValue_ID,
                            expenseAccount.C_SubAcct_ID,
                            expenseAccount.M_Product_ID,
                            expenseAccount.C_BPartner_ID,
                            expenseAccount.AD_OrgTrx_ID,
                            expenseAccount.C_LocFrom_ID,
                            expenseAccount.C_LocTo_ID,
                            expenseAccount.C_SalesRegion_ID,
                            expenseAccount.C_Project_ID,
                            expenseAccount.C_Campaign_ID,
                            expenseAccount.C_Activity_ID,
                            expenseAccount.User1_ID,
                            expenseAccount.User2_ID,
                            expenseAccount.User3_ID,
                            expenseAccount.User4_ID,
                            expenseAccount.UserElement1_ID,
                            expenseAccount.UserElement2_ID, Get_TrxName())!;

                        chargeAcct.Ch_Expense_Acct = account.C_ValidCombination_ID;
                    }

                    var revenueAccount = GetAccountOfColumn(chargeAcct, X_C_Charge_Acct.COLUMNNAME_Ch_Revenue_Acct);
                    revenueAccount ??= MAccount.GetDefault(acctSchema, true); //  optional null

                    if (revenueAccount.Account_ID != ev.C_ElementValue_ID)
                    {
                        var account = MAccount.Get(Env.GetCtx(),
                            charge.AD_Client_ID,
                            charge.AD_Org_ID,
                            acctSchema.C_AcctSchema_ID,
                            ev.C_ElementValue_ID,
                            revenueAccount.C_SubAcct_ID,
                            revenueAccount.M_Product_ID,
                            revenueAccount.C_BPartner_ID,
                            revenueAccount.AD_OrgTrx_ID,
                            revenueAccount.C_LocFrom_ID,
                            revenueAccount.C_LocTo_ID,
                            revenueAccount.C_SalesRegion_ID,
                            revenueAccount.C_Project_ID,
                            revenueAccount.C_Campaign_ID,
                            revenueAccount.C_Activity_ID,
                            revenueAccount.User1_ID,
                            revenueAccount.User2_ID,
                            revenueAccount.User3_ID,
                            revenueAccount.User4_ID,
                            revenueAccount.UserElement1_ID,
                            revenueAccount.UserElement2_ID, Get_TrxName())!;

                        chargeAcct.Ch_Revenue_Acct = account.C_ValidCombination_ID;
                    }

                    chargeAcct.SaveEx();
                }
            }
        }
    }

    /// <summary>
    /// Reads an accounting column of <c>C_Charge_Acct</c> as a valid combination.
    /// </summary>
    /// <remarks>
    /// Java uses <c>get_ValueAsPO(columnName, MAccount.class)</c>; the generated C# class only exposes the
    /// <c>C_ValidCombination_ID</c>, which is loaded here. The same <c>null</c>-for-zero contract is kept.
    /// </remarks>
    /// <param name="po">Charge accounting record.</param>
    /// <param name="columnName">Accounting column name.</param>
    /// <returns>The account, or <see langword="null"/>.</returns>
    private MAccount? GetAccountOfColumn(PO po, string columnName)
    {
        var validCombinationId = po.Get_ValueAsInt(po.GetColumnIndex(columnName));
        return validCombinationId == 0 ? null : MAccount.GetValidCombination(GetCtx(), validCombinationId, Get_TrxName());
    }

    /// <summary>
    /// Update Default Accounts.
    /// </summary>
    /// <param name="clientCheck">Client where clause.</param>
    private void UpdateDefaults(string clientCheck)
    {
        log.Config("CreateNewCombination=" + m_createNewCombination);

        //	****	Update Defaults
        var sql = new StringBuilder("SELECT C_AcctSchema_ID FROM C_AcctSchema_Element ")
            .Append("WHERE C_Element_ID=?").Append(clientCheck);
        var acctSchemaIds = new List<int>();
        try
        {
            // Java updates inside the open ResultSet; ADO.NET allows a single active reader per connection, so the
            // schema ids are materialized first (see the type remarks).
            using (var pstmt = DB.PrepareStatement(sql.ToString(), new object?[] { m_C_Element_ID }, Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    acctSchemaIds.Add(rs.GetInt32(0));
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        try
        {
            foreach (var acctSchemaId in acctSchemaIds)
            {
                UpdateDefaultAccounts(acctSchemaId);
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "C_AcctSchema_ID list", e);
        }

        //	Default Account		DEFAULT_ACCT
        sql = new StringBuilder("UPDATE C_AcctSchema_Element e ")
            .Append("SET C_ElementValue_ID=(SELECT C_ElementValue_ID FROM I_ElementValue i")
            .Append(" WHERE e.C_Element_ID=i.C_Element_ID AND i.C_ElementValue_ID IS NOT NULL")
            .Append(" AND UPPER(i.Default_Account)='DEFAULT_ACCT') ")
            .Append("WHERE EXISTS (SELECT * FROM I_ElementValue i")
            .Append(" WHERE e.C_Element_ID=i.C_Element_ID AND i.C_ElementValue_ID IS NOT NULL")
            .Append(" AND UPPER(i.Default_Account)='DEFAULT_ACCT' ")
            .Append("	AND i.I_IsImported='Y' AND i.Processing='-')")
            .Append(clientCheck);
        var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
        AddLog(0, null, no, "@C_AcctSchema_Element_ID@: @Updated@");
    }	//	updateDefaults

    /// <summary>
    /// Update Default Accounts.
    /// <c>_Default.xxxx = C_ValidCombination_ID =&gt; Account_ID=C_ElementValue_ID</c>.
    /// </summary>
    /// <param name="c_AcctSchema_ID">Accounting Schema.</param>
    private void UpdateDefaultAccounts(int c_AcctSchema_ID)
    {
        log.Config("C_AcctSchema_ID=" + c_AcctSchema_ID);

        var acctSchema = new MAcctSchema(GetCtx(), c_AcctSchema_ID, Get_TrxName());
        if (acctSchema.GetAcctSchemaElement(MAcctSchemaElement.ELEMENTTYPE_Account)!.C_Element_ID != m_C_Element_ID)
        {
            log.Log(LogLevel.Severe, "C_Element_ID=" + m_C_Element_ID + " not in AcctSchema=" + acctSchema);
            return;
        }

        var counts = new[] { 0, 0, 0 };

        var sql = "SELECT i.C_ElementValue_ID, t.TableName, c.ColumnName, i.I_ElementValue_ID "
                  + "FROM I_ElementValue i"
                  + " INNER JOIN AD_Column c ON (i.AD_Column_ID=c.AD_Column_ID)"
                  + " INNER JOIN AD_Table t ON (c.AD_Table_ID=t.AD_Table_ID) "
                  + "WHERE i.I_IsImported='Y' AND Processing='Y'"
                  + " AND i.C_ElementValue_ID IS NOT NULL AND C_Element_ID=?";
        try
        {
            // Java iterates the open ResultSet while updating; the rows are materialized first (see the type remarks).
            var rows = new List<(int ElementValueId, string? TableName, string? ColumnName, int ImportElementValueId)>();
            using (var pstmt = DB.PrepareStatement(sql, new object?[] { m_C_Element_ID }, Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                while (rs.Read())
                {
                    var elementValueId = rs.GetInt32(0);
                    var tableName = rs.IsDBNull(1) ? null : rs.GetString(1);
                    var columnName = rs.IsDBNull(2) ? null : rs.GetString(2);
                    var importElementValueId = rs.GetInt32(3);
                    rows.Add((elementValueId, tableName, columnName, importElementValueId));
                }
            }

            foreach (var (elementValueId, tableName, columnName, importElementValueId) in rows)
            {
                //	Update it
                var u = UpdateDefaultAccount(tableName, columnName, c_AcctSchema_ID, elementValueId);
                counts[u]++;
                if (u != UPDATE_ERROR)
                {
                    var updateSql = "UPDATE I_ElementValue SET Processing='N' "
                                    + "WHERE I_ElementValue_ID=" + importElementValueId;
                    var no = DB.ExecuteUpdate(updateSql, parameters: null, trxName: Get_TrxName());
                    if (no != 1)
                    {
                        log.Log(LogLevel.Severe, "Updated=" + no);
                    }
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        AddLog(0, null, counts[UPDATE_ERROR], acctSchema + ": @Errors@");
        AddLog(0, null, counts[UPDATE_YES], acctSchema + ": @Updated@");
        AddLog(0, null, counts[UPDATE_SAME], acctSchema + ": OK");
    }	//	createDefaultAccounts

    /// <summary>
    /// Update Default Account.
    /// This is the sql to delete unused accounts - with the import still in the table(!):
    /// <code>
    /// DELETE C_ElementValue e
    /// WHERE NOT EXISTS (SELECT * FROM Fact_Acct f WHERE f.Account_ID=e.C_ElementValue_ID)
    ///  AND NOT EXISTS (SELECT * FROM C_ValidCombination vc WHERE vc.Account_ID=e.C_ElementValue_ID)
    ///  AND NOT EXISTS (SELECT * FROM I_ElementValue i WHERE i.C_ElementValue_ID=e.C_ElementValue_ID);
    /// </code>
    /// </summary>
    /// <param name="tableName">Table Name.</param>
    /// <param name="columnName">Column Name.</param>
    /// <param name="acctSchemaId">Account Schema.</param>
    /// <param name="elementValueId">New Account.</param>
    /// <returns><c>UPDATE_*</c> status.</returns>
    private int UpdateDefaultAccount(string? tableName, string? columnName, int acctSchemaId, int elementValueId)
    {
        log.Fine(tableName + "." + columnName + " - " + elementValueId);
        var retValue = UPDATE_ERROR;
        var sql = new StringBuilder("SELECT x.")
            .Append(columnName).Append(",Account_ID FROM ")
            .Append(tableName).Append(" x INNER JOIN C_ValidCombination vc ON (x.")
            .Append(columnName).Append("=vc.C_ValidCombination_ID) ")
            .Append("WHERE x.C_AcctSchema_ID=").Append(acctSchemaId);
        var found = false;
        var validCombinationId = 0;
        var accountId = 0;
        try
        {
            // Java updates inside the open ResultSet; ADO.NET allows a single active reader per connection, so the
            // two values are read first (see the type remarks).
            using (var pstmt = DB.PrepareStatement(sql.ToString(), trxName: Get_TrxName()))
            using (var rs = pstmt.ExecuteReader())
            {
                if (rs.Read())
                {
                    validCombinationId = rs.GetInt32(0);
                    accountId = rs.GetInt32(1);
                    found = true;
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
            return retValue;
        }

        if (!found)
        {
            log.Log(LogLevel.Severe, "Account not found " + sql);
            return retValue;
        }

        try
        {
            //	The current account value is the same
            if (accountId == elementValueId)
            {
                retValue = UPDATE_SAME;
                log.Fine("Account_ID same as new value");
            }
            //	We need to update the Account Value
            else
            {
                if (m_createNewCombination)
                {
                    var account = MAccount.GetValidCombination(GetCtx(), validCombinationId, Get_TrxName());
                    account.SetAccount_ID(elementValueId);
                    if (account.Save())
                    {
                        retValue = UPDATE_YES;
                        var newValidCombinationId = account.C_ValidCombination_ID;
                        if (validCombinationId != newValidCombinationId)
                        {
                            sql = new StringBuilder("UPDATE ").Append(tableName)
                                .Append(" SET ").Append(columnName).Append("=").Append(newValidCombinationId)
                                .Append(" WHERE C_AcctSchema_ID=").Append(acctSchemaId);
                            var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                            log.Fine("New #" + no + " - "
                                     + tableName + "." + columnName + " - " + elementValueId
                                     + " -- " + validCombinationId + " -> " + newValidCombinationId);
                            if (no == 1)
                            {
                                retValue = UPDATE_YES;
                            }
                        }
                    }
                    else
                    {
                        log.Log(LogLevel.Severe, "Account not saved - " + account);
                    }
                }
                else	//	Replace Combination
                {
                    //	Only Acct Combination directly
                    sql = new StringBuilder("UPDATE C_ValidCombination SET Account_ID=")
                        .Append(elementValueId).Append(" WHERE C_ValidCombination_ID=").Append(validCombinationId);
                    var no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                    log.Fine("Replace #" + no + " - "
                             + "C_ValidCombination_ID=" + validCombinationId + ", New Account_ID=" + elementValueId);
                    if (no == 1)
                    {
                        retValue = UPDATE_YES;
                        //	Where Acct was used
                        sql = new StringBuilder("UPDATE C_ValidCombination SET Account_ID=")
                            .Append(elementValueId).Append(" WHERE Account_ID=").Append(accountId);
                        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                        log.Fine("ImportAccount.updateDefaultAccount - Replace VC #" + no + " - "
                                 + "Account_ID=" + accountId + ", New Account_ID=" + elementValueId);
                        sql = new StringBuilder("UPDATE Fact_Acct SET Account_ID=")
                            .Append(elementValueId).Append(" WHERE Account_ID=").Append(accountId);
                        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: Get_TrxName());
                        log.Fine("ImportAccount.updateDefaultAccount - Replace Fact #" + no + " - "
                                 + "Account_ID=" + accountId + ", New Account_ID=" + elementValueId);
                    }
                }	//	replace combination
            }	//	need to update
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql.ToString(), e);
        }

        return retValue;
    }	//	updateDefaultAccount
}
