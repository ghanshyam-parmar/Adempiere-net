using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Product;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Import Requisitions.
/// Port of <c>org.compiere.process.ImportRequisition</c>.
/// </summary>
/// <remarks>
/// Substitutions and gaps:
/// <list type="bullet">
/// <item>The generated <c>X_I_Requisition</c> class is not on disk: the generator reads the live dictionary and the
/// <c>I_Requisition</c> table is not produced for this instance (see the repository README). Instead of inventing the
/// class, the import rows are read and written through <see cref="GenericPO"/> on the <c>I_Requisition</c> table with
/// the Java column names (<see cref="GetInt"/>, <see cref="GetString"/>, <see cref="GetDecimal"/>,
/// <see cref="GetDateTime"/>, <see cref="SetValue"/>). One Java member therefore has no generated counterpart: the
/// <c>X_I_Requisition.Table_Name</c> constant used by <see cref="GetImportTableName"/> is the
/// <see cref="ImportTableName"/> constant.</item>
/// <item>The generated process base class <c>ImportRequisitionAbstract</c> is not on disk; its parameters and accessors
/// are inlined here (the parameter-name constants and the private <c>orgId</c>/<c>userId</c>/<c>docAction</c>/
/// <c>isDeleteOldImported</c>/<c>isConsolidateRequisition</c> fields with the Java-named accessors), and
/// <c>ImportRequisitionAbstract.getProcessId/getProcessValue/getProcessName</c> are omitted because nothing references
/// them. The Java field <c>dateValue</c> is initialized in <c>prepare</c> but never read afterwards; it is omitted to
/// satisfy the no-unused-member rule.</item>
/// <item><c>MRequisition</c> and <c>MRequisitionLine</c> are not on disk. The same <c>M_Requisition</c> and
/// <c>M_RequisitionLine</c> rows are created through the generated <see cref="X_M_Requisition"/> and
/// <see cref="X_M_RequisitionLine"/> classes. The behaviour of the missing model classes that is reproduced here is the
/// default block of <c>MRequisition(ctx, 0, trxName)</c> (in <see cref="NewRequisition"/>), the default block of
/// <c>MRequisitionLine(ctx, 0, trxName)</c> and the field mapping of <c>MRequisitionLine(MRequisition)</c> (in
/// <see cref="NewRequisitionLine"/>). The generated classes emit <c>AD_Org_ID</c>, <c>M_Requisition_ID</c> and
/// <c>DocumentNo</c> as read-only; those writes go through <see cref="PO.Set_ValueOfColumn(string?, object?)"/>.</item>
/// <item>Gap: <c>MRequisition.processIt(docAction)</c> has no counterpart. The requisition document action lives in the
/// not-ported <c>MRequisition</c> (through <c>PO.processIt</c> and <c>DocumentEngine</c>, which needs a
/// <see cref="DocAction"/> implementation of the document; only <c>DocumentEngine</c> itself implements it). The
/// requisition rows are therefore loaded and saved without being processed, exactly at the point where Java processes
/// them.</item>
/// <item>Gap: <c>PO.Save</c> does not evaluate document numbers (see its remarks). Java's <c>MRequisition.save</c>
/// generates <c>DocumentNo</c> when the import does not supply one; the port stores the row without a generated
/// number, so later saves keep the column <see langword="null"/>.</item>
/// <item>The generated C# <c>M_RequisitionLine</c> class has no <c>C_BPartner_Location_ID</c> member (the generated
/// column set of this instance is one column smaller than the Java dictionary). The value is written through
/// <see cref="PO.Set_ValueOfColumn(string?, object?)"/>; when the runtime dictionary does not know the column either,
/// that write is a no-op and the value is not stored.</item>
/// <item><c>MProject</c> is not on disk; <c>MProject.getById</c>/<c>getByValue</c> are replaced by the same queries over
/// <c>C_Project</c> (<see cref="GetProjectIdById"/>/<see cref="GetProjectIdByValue"/>, client filter and no
/// active-record filter, as in Java). <c>MActivity</c>, <c>MCampaign</c>, <c>MProduct</c>,
/// <c>MAttributeSet</c>/<c>MAttributeSetInstance</c> are on disk and used directly.</item>
/// <item><c>MAttributeSetInstance.setLot(String, int)</c> is not available because <c>MLot</c>/<c>MLotCtl</c> are not
/// ported; the <c>Lot</c> column is written directly instead (see <see cref="ImportProduct"/>).</item>
/// <item><c>ModelValidationEngine.get().fireImportValidate(...)</c> is omitted everywhere: the engine is not ported
/// (see <c>ModelValidator</c>), so there is no import-validation hook to call. The Java local that only fed the
/// after-import hook in <see cref="ImportRequisitionRecord"/> is therefore omitted.</item>
/// <item>Java's <c>parallelStream()</c> loops over the groups and the requisition ids become sequential <c>foreach</c>
/// loops. The shared <c>stringError</c> buffer and the ADO.NET connections make concurrent iteration unsafe, and the
/// Java parallel order is unspecified; the row order is the one produced by <see cref="GetImportIds"/>.</item>
/// <item>Java's <c>AtomicInteger</c> counters become plain <c>int</c> counters because the loops are sequential; its
/// <c>Optional.ofNullable(...).orElse(...)</c> becomes the null-coalescing operator and the explicit null checks in
/// <see cref="GetGroupedRequisitions"/>.</item>
/// <item>Java flags are stored as <c>"Y"</c>/<c>"N"</c>; the booleans that Java passes as query parameters in
/// <see cref="GetImportIds"/> are passed as those flag strings, which is what the columns store.</item>
/// <item>Java's <c>Timestamp.toString()</c> used to build the grouping key becomes
/// <see cref="DateTime.ToString(IFormatProvider)"/> with the invariant culture; the key is only compared in memory, so
/// the exact text is irrelevant as long as one run formats identically.</item>
/// <item>Java's <c>DB.executeUpdate</c> (which suppresses errors) is <see cref="DB.ExecuteUpdate"/>;
/// <c>catch (SQLException)</c> and the checked <c>throws</c> declarations have no checked counterpart, so the affected
/// blocks catch <see cref="Exception"/> and <c>e.getLocalizedMessage()</c> becomes <see cref="Exception.Message"/>. The
/// reference-list constants that the generated C# classes do not emit
/// (<c>MDocType.DOCBASETYPE_PurchaseRequisition</c>, <c>MRequisition.PRIORITYRULE_Medium</c>) are declared in this
/// file with the Java values.</item>
/// </list>
/// </remarks>
public class ImportRequisition : SvrProcess, ImportProcess
{
    /// <summary>Parameter Name for Organization.</summary>
    private const string AD_ORG_ID = "AD_Org_ID";

    /// <summary>Parameter Name for User/Contact.</summary>
    private const string AD_USER_ID = "AD_User_ID";

    /// <summary>Parameter Name for Document Action.</summary>
    private const string DOCACTION = "DocAction";

    /// <summary>Parameter Name for Delete old imported records.</summary>
    private const string DELETEOLDIMPORTED = "DeleteOldImported";

    /// <summary>Parameter Name for Consolidate Requisition.</summary>
    private const string ISCONSOLIDATEREQUISITION = "IsConsolidateRequisition";

    /// <summary>
    /// Table name of the import table. The Java value is <c>X_I_Requisition.Table_Name</c>; the generated class is not on
    /// disk (see the type remarks).
    /// </summary>
    private const string ImportTableName = "I_Requisition";

    /// <summary>Document base type Purchase Requisition (<c>MDocType.DOCBASETYPE_PurchaseRequisition</c>).</summary>
    private const string DOCBASETYPE_PurchaseRequisition = "POR";

    /// <summary>Priority Rule Medium (<c>MRequisition.PRIORITYRULE_Medium</c>).</summary>
    private const string PRIORITYRULE_Medium = "5";

    /// <summary>Parameter Value for Organization.</summary>
    private int orgId;

    /// <summary>Parameter Value for User/Contact.</summary>
    private int userId;

    /// <summary>Parameter Value for Document Action.</summary>
    private string? docAction;

    /// <summary>Parameter Value for Delete old imported records.</summary>
    private bool isDeleteOldImported;

    /// <summary>Parameter Value for Consolidate Requisition.</summary>
    private bool isConsolidateRequisition;

    /// <summary>Default error.</summary>
    private readonly StringBuilder stringError = new("");

    /// <summary>Current Requisition.</summary>
    private int currentRequisitionId;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        orgId = GetParameterAsInt(AD_ORG_ID);
        userId = GetParameterAsInt(AD_USER_ID);
        docAction = GetParameterAsString(DOCACTION);
        isDeleteOldImported = GetParameterAsBoolean(DELETEOLDIMPORTED);
        isConsolidateRequisition = GetParameterAsBoolean(ISCONSOLIDATEREQUISITION);
        //	Validate Document Action
        if (GetDocAction() is null)
        {
            SetDocAction(DocAction.ACTION_Prepare);   //	MOrder.DOCACTION_Prepare
        }
    }	//	prepare

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        StringBuilder? sql = null;
        var no = 0;
        var clientCheck = " AND AD_Client_ID=" + GetAD_Client_ID();
        //	for user
        if (GetUserId() != 0)
        {
            clientCheck += " AND CreatedBy = " + GetUserId();
        }
        //	****	Prepare	****

        //	Delete Old Imported
        if (IsDeleteOldImported())
        {
            sql = new StringBuilder("DELETE I_Requisition "
                                    + "WHERE I_IsImported='Y'").Append(clientCheck);
            no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: null);
            log.Fine("Delete Old Impored =" + no);
        }

        //	Set Client, Org, IsActive, Created/Updated
        sql = new StringBuilder("UPDATE I_Requisition ")
            .Append("SET AD_Client_ID = COALESCE (AD_Client_ID,").Append(GetAD_Client_ID()).Append("),")
            .Append(" AD_Org_ID = COALESCE (AD_Org_ID,").Append(GetOrgId()).Append("),")
            .Append(" IsActive = COALESCE (IsActive, 'Y'),")
            .Append(" Created = COALESCE (Created, SysDate),")
            .Append(" CreatedBy = COALESCE (CreatedBy, 0),")
            .Append(" Updated = COALESCE (Updated, SysDate),")
            .Append(" UpdatedBy = COALESCE (UpdatedBy, 0),")
            .Append(" I_ErrorMsg = ' ', ")
            .Append(" I_IsImported = 'N' ")
            .Append("WHERE I_IsImported<>'Y' OR I_IsImported IS NULL");
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: null);
        log.Info("Reset=" + no);

        sql = new StringBuilder("UPDATE I_Requisition o "
                                + "SET I_IsImported='E', I_ErrorMsg=I_ErrorMsg||'ERR=Invalid Org, '"
                                + "WHERE (AD_Org_ID IS NULL OR AD_Org_ID=0"
                                + " OR EXISTS (SELECT * FROM AD_Org oo WHERE o.AD_Org_ID=oo.AD_Org_ID AND (oo.IsSummary='Y' OR oo.IsActive='N')))"
                                + " AND I_IsImported<>'Y'").Append(clientCheck);
        no = DB.ExecuteUpdate(sql.ToString(), parameters: null, trxName: null);
        if (no != 0)
        {
            log.Warning("Invalid Org=" + no);
        }

        var importedRecord = 0;
        var withErrors = 0;
        //	fill All values
        foreach (var importRequisitionId in GetImportIds(false, false))
        {
            Trx.Run(transactionName =>
            {
                var importRequisition = new GenericPO(ImportTableName, GetCtx(), importRequisitionId, transactionName);
                SetValue(importRequisition, "I_ErrorMsg", null);
                FillIdValues(importRequisition, transactionName);
                importRequisition.SaveEx();
            });
        }
        var requisitionsIds = new Dictionary<int, bool>();
        var groupedRequisitions = GetGroupedRequisitions();
        foreach (var requisitionSet in groupedRequisitions)
        {
            Trx.Run(transactionName =>
            {
                foreach (var importRequisitionId in requisitionSet.Value)
                {
                    var importRequisition = new GenericPO(ImportTableName, GetCtx(), importRequisitionId, transactionName);
                    SetValue(importRequisition, "I_ErrorMsg", null);
                    if (ImportRequisitionRecord(importRequisition, transactionName))
                    {
                        importedRecord++;
                        SetValue(importRequisition, "Processed", "Y");
                        SetValue(importRequisition, "I_IsImported", "Y");
                        requisitionsIds[GetInt(importRequisition, "M_Requisition_ID")] = true;
                    }
                    else
                    {
                        withErrors++;
                    }

                    if (stringError.Length > 0 && stringError.ToString().Length > 0)
                    {
                        SetValue(importRequisition, "I_ErrorMsg",
                            Msg.ParseTranslation(GetCtx(), stringError.ToString()));
                    }
                    //	
                    importRequisition.SaveEx();
                }
            });
        }
        //	Process All
        if (requisitionsIds.Count > 0)
        {
            foreach (var requisitionId in requisitionsIds.Keys)
            {
                Trx.Run(transactionName =>
                {
                    // MRequisition is not on disk and no other ported class implements DocAction for a requisition, so
                    // the Java requisition.processIt(getDocAction()) has no counterpart (see the type remarks).
                    var requisition = new X_M_Requisition(GetCtx(), requisitionId, transactionName);
                    requisition.SaveEx();
                });
            }
        }
        //	Import 
        return "@M_Requisition_ID@ @Import@ @Records@ " + importedRecord + " @Errors@ " + withErrors;
    }

    /// <summary>
    /// Groups the import rows by warehouse, document date and document number.
    /// </summary>
    /// <returns>The import ids grouped by the grouping key.</returns>
    private Dictionary<string, List<int>> GetGroupedRequisitions()
    {
        var groupedRequisitions = new Dictionary<string, List<int>>();
        foreach (var importRequisitionId in GetImportIds(false, false))
        {
            var importRequisition = new GenericPO(ImportTableName, GetCtx(), importRequisitionId, null);
            var dateDoc = GetDateTime(importRequisition, "DateDoc");
            var key = (GetString(importRequisition, "WarehouseValue") ?? "") + "|"
                      + (dateDoc is not null
                          ? dateDoc.Value.ToString(CultureInfo.InvariantCulture)
                          : TimeUtil.GetDay(DateTime.Now).ToString(CultureInfo.InvariantCulture)) + "|"
                      + (GetString(importRequisition, "DocumentNo") ?? "");
            if (!groupedRequisitions.TryGetValue(key, out var importReferences))
            {
                importReferences = [];
            }

            importReferences.Add(importRequisitionId);
            groupedRequisitions[key] = importReferences;
        }

        return groupedRequisitions;
    }

    /// <summary>
    /// Get import ids.
    /// </summary>
    /// <param name="isImported">Imported flag.</param>
    /// <param name="isProcessed">Processed flag.</param>
    /// <returns>The import ids.</returns>
    private List<int> GetImportIds(bool isImported, bool isProcessed)
    {
        var whereClause = new StringBuilder();
        whereClause.Append("I_IsImported").Append("=? AND ")
            .Append("Processed").Append("=?");
        //	Get
        return new Query(GetCtx(), ImportTableName, whereClause.ToString(), null)
            .SetOnlyActiveRecords(true)
            .SetParameters(isImported ? "Y" : "N", isProcessed ? "Y" : "N")
            .SetOrderBy("M_Warehouse_ID, DateDoc, DocumentNo, Line")
            .GetIDsAsList();
    }

    /// <summary>
    /// Import one requisition record.
    /// </summary>
    /// <param name="importRequisition">Import record.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>Whether the requisition and its line were imported.</returns>
    private bool ImportRequisitionRecord(GenericPO importRequisition, string transactionName)
    {
        //	Document Type
        var referenceId = GetInt(importRequisition, "M_Requisition_ID");
        if (referenceId <= 0)
        {
            if (IsConsolidateRequisition())
            {
                if (currentRequisitionId <= 0)
                {
                    referenceId = GetIdOnlyClient(X_M_Requisition.Table_Name,
                        X_M_Requisition.COLUMNNAME_C_DocType_ID + " = ? AND " + X_M_Requisition.COLUMNNAME_DateDoc
                        + " = ? AND " + X_M_Requisition.COLUMNNAME_M_Warehouse_ID + " = ? AND "
                        + X_M_Requisition.COLUMNNAME_DocStatus + " = 'DR'", transactionName,
                        GetInt(importRequisition, "C_DocType_ID"), GetDateTime(importRequisition, "DateDoc"),
                        GetInt(importRequisition, "M_Warehouse_ID"));
                    currentRequisitionId = referenceId;
                }
                else
                {
                    referenceId = currentRequisitionId;
                }
            }
            else
            {
                referenceId = GetIdOnlyClient(X_M_Requisition.Table_Name,
                    X_M_Requisition.COLUMNNAME_DocumentNo + " = ? AND " + X_M_Requisition.COLUMNNAME_C_DocType_ID
                    + " = ? AND " + X_M_Requisition.COLUMNNAME_DateDoc + " = ? AND "
                    + X_M_Requisition.COLUMNNAME_M_Warehouse_ID + " = ? AND " + X_M_Requisition.COLUMNNAME_DocStatus
                    + " = 'DR'", transactionName,
                    GetString(importRequisition, "DocumentNo"), GetInt(importRequisition, "C_DocType_ID"),
                    GetDateTime(importRequisition, "DateDoc"), GetInt(importRequisition, "M_Warehouse_ID"));
            }

            if (referenceId > 0)
            {
                SetValue(importRequisition, "M_Requisition_ID", referenceId);
            }
        }

        // The Java local only fed ModelValidationEngine.get().fireImportValidate(this, importRequisition, requisition,
        // ImportValidator.TIMING_AFTER_IMPORT); the engine is not ported (see the type remarks).
        CreateRequisition(importRequisition, transactionName);
        return GetInt(importRequisition, "M_Requisition_ID") != 0
               && GetInt(importRequisition, "M_RequisitionLine_ID") != 0;
    }

    /// <summary>
    /// Create Requisition.
    /// </summary>
    /// <param name="importRequisition">Import record.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>The requisition, or <see langword="null"/> when it could not be created.</returns>
    private X_M_Requisition? CreateRequisition(GenericPO importRequisition, string transactionName)
    {
        var requisition = NewRequisition(GetInt(importRequisition, "M_Requisition_ID"), transactionName);
        //	Create
        var isValid = true;
        if (requisition.GetID() <= 0)
        {
            requisition.Set_ValueOfColumn(X_M_Requisition.COLUMNNAME_AD_Org_ID, GetInt(importRequisition, "AD_Org_ID"));
            var dateRequired = GetDateTime(importRequisition, "DateRequired");
            if (dateRequired is not null)
            {
                requisition.DateRequired = dateRequired;
            }
            else
            {
                isValid = false;
                AddError("DateRequired");
            }

            if (GetInt(importRequisition, "C_DocType_ID") > 0)
            {
                requisition.C_DocType_ID = GetInt(importRequisition, "C_DocType_ID");
            }
            else
            {
                isValid = false;
                AddError("C_DocType_ID");
            }

            var dateDoc = GetDateTime(importRequisition, "DateDoc");
            if (dateDoc is not null)
            {
                requisition.DateDoc = dateDoc;
            }
            else
            {
                isValid = false;
                AddError("DateDoc");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "DocumentNo")))
            {
                requisition.Set_ValueOfColumn(X_M_Requisition.COLUMNNAME_DocumentNo,
                    GetString(importRequisition, "DocumentNo"));
            }

            if (GetInt(importRequisition, "AD_OrgTrx_ID") > 0)
            {
                requisition.AD_OrgTrx_ID = GetInt(importRequisition, "AD_OrgTrx_ID");
            }

            if (GetInt(importRequisition, "M_Warehouse_ID") > 0)
            {
                requisition.M_Warehouse_ID = GetInt(importRequisition, "M_Warehouse_ID");
            }
            else
            {
                isValid = false;
                AddError("M_Warehouse_ID");
            }

            if (GetInt(importRequisition, "M_PriceList_ID") > 0)
            {
                requisition.M_PriceList_ID = GetInt(importRequisition, "M_PriceList_ID");
            }
            else
            {
                isValid = false;
                AddError("M_PriceList_ID");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "PriorityRule")))
            {
                requisition.PriorityRule = GetString(importRequisition, "PriorityRule");
            }

            if (GetUserId() > 0)
            {
                requisition.AD_User_ID = GetUserId();
            }
            else if (GetInt(importRequisition, "AD_User_ID") > 0)
            {
                requisition.AD_User_ID = GetInt(importRequisition, "AD_User_ID");
            }
            else
            {
                isValid = false;
                AddError("AD_User_ID");
            }

            if (GetInt(importRequisition, "C_Project_ID") > 0)
            {
                requisition.C_Project_ID = GetInt(importRequisition, "C_Project_ID");
            }

            if (GetInt(importRequisition, "C_Campaign_ID") > 0)
            {
                requisition.C_Campaign_ID = GetInt(importRequisition, "C_Campaign_ID");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "Description")))
            {
                requisition.Description = GetString(importRequisition, "Description");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "Help")))
            {
                requisition.Help = GetString(importRequisition, "Help");
            }

            if (GetInt(importRequisition, "User1_ID") > 0)
            {
                requisition.User1_ID = GetInt(importRequisition, "User1_ID");
            }

            if (GetInt(importRequisition, "User2_ID") > 0)
            {
                requisition.User2_ID = GetInt(importRequisition, "User2_ID");
            }

            if (GetInt(importRequisition, "User3_ID") > 0)
            {
                requisition.User3_ID = GetInt(importRequisition, "User3_ID");
            }

            if (GetInt(importRequisition, "User4_ID") > 0)
            {
                requisition.User4_ID = GetInt(importRequisition, "User4_ID");
            }

            requisition.DocStatus = DocAction.STATUS_Drafted;   //	MRequisition.DOCSTATUS_Drafted
            requisition.DocAction = GetDocAction();
            if (isValid)
            {
                requisition.SaveEx();
                CreateRequisitionLine(requisition, importRequisition, transactionName);
                SetValue(importRequisition, "M_Requisition_ID", requisition.GetID());
                importRequisition.SaveEx();
                return requisition;
            }
            else
            {
                return null;
            }
        }

        CreateRequisitionLine(requisition, importRequisition, transactionName);
        //	Create Line
        return requisition;
    }

    /// <summary>
    /// Create Requisition line.
    /// </summary>
    /// <param name="requisition">Requisition.</param>
    /// <param name="importRequisition">Import record.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>The requisition line, or <see langword="null"/> when it could not be created.</returns>
    private X_M_RequisitionLine? CreateRequisitionLine(X_M_Requisition requisition, GenericPO importRequisition,
        string transactionName)
    {
        var requisitionLine = new X_M_RequisitionLine(GetCtx(),
            GetInt(importRequisition, "M_RequisitionLine_ID"), transactionName);
        //	Create
        var isValid = true;
        if (requisitionLine.GetID() <= 0)
        {
            requisitionLine = NewRequisitionLine(requisition);
            requisitionLine.Set_ValueOfColumn(X_M_RequisitionLine.COLUMNNAME_AD_Org_ID,
                GetInt(importRequisition, "AD_Org_ID"));
            if (GetInt(importRequisition, "AD_OrgTrx_ID") > 0)
            {
                requisitionLine.AD_OrgTrx_ID = GetInt(importRequisition, "AD_OrgTrx_ID");
            }

            if (GetInt(importRequisition, "C_BPartner_ID") > 0)
            {
                requisitionLine.C_BPartner_ID = GetInt(importRequisition, "C_BPartner_ID");
            }

            if (GetInt(importRequisition, "C_BPartner_Location_ID") > 0)
            {
                // The generated C# M_RequisitionLine has no C_BPartner_Location_ID property (the generated column set
                // of this instance is one column smaller than the Java one); the value is written by column name.
                SetValue(requisitionLine, "C_BPartner_Location_ID", GetInt(importRequisition, "C_BPartner_Location_ID"));
            }

            if (GetInt(importRequisition, "C_ProjectTask_ID") > 0)
            {
                requisitionLine.C_ProjectTask_ID = GetInt(importRequisition, "C_ProjectTask_ID");
            }

            if (GetInt(importRequisition, "C_Project_ID") > 0)
            {
                requisitionLine.C_Project_ID = GetInt(importRequisition, "C_Project_ID");
            }

            if (GetInt(importRequisition, "C_ProjectPhase_ID") > 0)
            {
                requisitionLine.C_ProjectPhase_ID = GetInt(importRequisition, "C_ProjectPhase_ID");
            }

            if (GetInt(importRequisition, "M_Product_ID") > 0)
            {
                requisitionLine.M_Product_ID = GetInt(importRequisition, "M_Product_ID");
            }
            else if (GetInt(importRequisition, "C_Charge_ID") > 0)
            {
                requisitionLine.C_Charge_ID = GetInt(importRequisition, "C_Charge_ID");
            }
            else
            {
                isValid = false;
                AddError("M_Product_ID");
            }

            //	Quantities
            if ((GetDecimal(importRequisition, "Qty") ?? 0m) > 0m)
            {
                requisitionLine.Qty = GetDecimal(importRequisition, "Qty");
            }
            else
            {
                isValid = false;
                AddError("Qty");
            }

            requisitionLine.PriceActual = GetDecimal(importRequisition, "PriceActual") ?? 0m;
            if (GetInt(importRequisition, "C_Tax_ID") > 0)
            {
                requisitionLine.C_Tax_ID = GetInt(importRequisition, "C_Tax_ID");
            }

            if (GetInt(importRequisition, "C_Campaign_ID") > 0)
            {
                requisitionLine.C_Campaign_ID = GetInt(importRequisition, "C_Campaign_ID");
            }

            if (GetInt(importRequisition, "Line") > 0)
            {
                requisitionLine.Line = GetInt(importRequisition, "Line");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "LineDescription")))
            {
                requisitionLine.Description = GetString(importRequisition, "LineDescription");
            }

            if (GetInt(importRequisition, "User1_ID") > 0)
            {
                requisitionLine.User1_ID = GetInt(importRequisition, "User1_ID");
            }

            if (GetInt(importRequisition, "User2_ID") > 0)
            {
                requisitionLine.User2_ID = GetInt(importRequisition, "User2_ID");
            }

            if (GetInt(importRequisition, "User3_ID") > 0)
            {
                requisitionLine.User3_ID = GetInt(importRequisition, "User3_ID");
            }

            if (GetInt(importRequisition, "User4_ID") > 0)
            {
                requisitionLine.User4_ID = GetInt(importRequisition, "User4_ID");
            }

            if (isValid)
            {
                requisitionLine.SaveEx();
                SetValue(importRequisition, "M_RequisitionLine_ID", requisitionLine.GetID());
                importRequisition.SaveEx();
                return requisitionLine;
            }
            else
            {
                return null;
            }
        }

        SetValue(importRequisition, "M_RequisitionLine_ID", requisitionLine.GetID());
        importRequisition.SaveEx();
        //	Create Line
        return requisitionLine;
    }

    /// <summary>
    /// Loads a requisition with the defaults of <c>MRequisition(ctx, 0, trxName)</c>.
    /// </summary>
    /// <param name="m_Requisition_ID">Requisition id.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>The requisition.</returns>
    private X_M_Requisition NewRequisition(int m_Requisition_ID, string? transactionName)
    {
        var requisition = new X_M_Requisition(GetCtx(), m_Requisition_ID, transactionName);
        if (m_Requisition_ID == 0)
        {
            //	Defaults of MRequisition(ctx, 0, trxName)
            requisition.DateDoc = DateTime.Now;
            requisition.DateRequired = DateTime.Now;
            requisition.DocAction = DocAction.ACTION_Complete;   //	CO
            requisition.DocStatus = DocAction.STATUS_Drafted;    //	DR
            requisition.PriorityRule = PRIORITYRULE_Medium;      //	5
            requisition.TotalLines = 0m;                         //	Env.ZERO
            requisition.IsApproved = "N";
            requisition.Posted = "N";
            requisition.Processed = "N";
        }

        return requisition;
    }

    /// <summary>
    /// Creates a requisition line for a requisition with the defaults of <c>MRequisitionLine(MRequisition)</c>.
    /// </summary>
    /// <param name="requisition">Requisition.</param>
    /// <returns>The new line, unsaved.</returns>
    private X_M_RequisitionLine NewRequisitionLine(X_M_Requisition requisition)
    {
        var requisitionLine = new X_M_RequisitionLine(requisition.GetCtx(), 0, requisition.Get_TrxName());
        //	Defaults of MRequisitionLine(ctx, 0, trxName)
        requisitionLine.Line = 0;
        requisitionLine.LineNetAmt = 0m;    //	Env.ZERO
        requisitionLine.PriceActual = 0m;   //	Env.ZERO
        requisitionLine.Qty = 1m;           //	Env.ONE
        //	Parent constructor MRequisitionLine(MRequisition)
        requisitionLine.SetClientOrg(requisition);
        requisitionLine.Set_ValueOfColumn(X_M_RequisitionLine.COLUMNNAME_M_Requisition_ID, requisition.GetID());
        // Java also keeps priceListId = requisition.getM_PriceList_ID(); the field is only read by MRequisitionLine.setPrice(),
        // which the import does not call.
        return requisitionLine;
    }

    /// <summary>
    /// Import Product before requisition.
    /// </summary>
    /// <param name="importRequisition">Import record.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>Whether the product import succeeded.</returns>
    private bool ImportProduct(GenericPO importRequisition, string? transactionName)
    {
        var ok = false;
        try
        {
            var referenceId = 0;
            // Class
            if (GetInt(importRequisition, "M_Product_Class_ID") == 0
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductClass_Value"))
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductClass_Name")))
            {
                var value = GetString(importRequisition, "ProductClass_Value");
                var whereClause = "VALUE= '" + value + "'";
                // Have we already added it?
                var productClass = MTable.Get(GetCtx(), X_M_Product_Class.Table_ID)!
                    .CreateQuery(whereClause, transactionName)  // will lock the table
                    .SetOnlyActiveRecords(true)
                    .SetClient_ID()
                    .First<X_M_Product_Class>();
                if (productClass is null)
                {
                    productClass = new X_M_Product_Class(GetCtx(), 0, transactionName);
                    productClass.Value = GetString(importRequisition, "ProductClass_Value");
                    productClass.Name = GetString(importRequisition, "ProductClass_Name");
                    productClass.SetIsActive(true);
                    productClass.IsDefault = "N";
                    productClass.SaveEx();
                }

                SetValue(importRequisition, "M_Product_Class_ID", productClass.M_Product_Class_ID);
                // ModelValidationEngine.get().fireImportValidate(this, importRequisition, productClass,
                // ImportValidator.TIMING_AFTER_IMPORT);  omitted: the validation engine is not ported.
            }

            // Classification
            if (GetInt(importRequisition, "M_Product_Classification_ID") == 0
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductClassification_Value"))
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductClassification_Name")))
            {
                var value = GetString(importRequisition, "ProductClassification_Value");
                var whereClause = "VALUE= '" + value + "'";
                // Have we already added it?
                var productClassification = MTable.Get(GetCtx(), X_M_Product_Classification.Table_ID)!
                    .CreateQuery(whereClause, transactionName)  // will lock the table
                    .SetOnlyActiveRecords(true)
                    .SetClient_ID()
                    .First<X_M_Product_Classification>();
                if (productClassification is null)
                {
                    productClassification = new X_M_Product_Classification(GetCtx(), 0, transactionName);
                    productClassification.Value = GetString(importRequisition, "ProductClassification_Value");
                    productClassification.Name = GetString(importRequisition, "ProductClassification_Name");
                    productClassification.SetIsActive(true);
                    productClassification.IsDefault = "N";
                    productClassification.SaveEx();
                }

                SetValue(importRequisition, "M_Product_Classification_ID",
                    productClassification.M_Product_Classification_ID);
                // ModelValidationEngine.get().fireImportValidate(...);  omitted.
            }

            // Group
            if (GetInt(importRequisition, "M_Product_Group_ID") == 0
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductGroup_Value"))
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductGroup_Name")))
            {
                var value = GetString(importRequisition, "ProductGroup_Value");
                var whereClause = "VALUE= '" + value + "'";
                // Have we already added it?
                var productGroup = MTable.Get(GetCtx(), X_M_Product_Group.Table_ID)!
                    .CreateQuery(whereClause, transactionName)  // will lock the table
                    .SetOnlyActiveRecords(true)
                    .SetClient_ID()
                    .First<X_M_Product_Group>();
                if (productGroup is null)
                {
                    productGroup = new X_M_Product_Group(GetCtx(), 0, transactionName);
                    productGroup.Value = GetString(importRequisition, "ProductGroup_Value");
                    productGroup.Name = GetString(importRequisition, "ProductGroup_Name");
                    productGroup.SetIsActive(true);
                    productGroup.IsDefault = "N";
                    productGroup.SaveEx();
                }

                SetValue(importRequisition, "M_Product_Group_ID", productGroup.M_Product_Group_ID);
                // ModelValidationEngine.get().fireImportValidate(...);  omitted.
            }

            //	Create product if not exists
            var product = CreateProduct(importRequisition, transactionName);
            //	Attribute
            if (product is not null)
            {
                referenceId = GetInt(importRequisition, "M_AttributeSetInstance_ID");
                if (referenceId <= 0
                    && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "AttributeSetInstanceValue")))
                {
                    referenceId = GetIdOnlyClient(X_M_AttributeInstance.Table_Name,
                        "(TRIM(Description)=TRIM(?) OR TRIM(Lot) LIKE TRIM(?) OR TRIM(SerNo) LIKE TRIM(?))",
                        transactionName, GetString(importRequisition, "AttributeSetInstanceValue"),
                        GetString(importRequisition, "Lot"), GetString(importRequisition, "SerNo"));
                    if (referenceId > 0)
                    {
                        SetValue(importRequisition, "M_AttributeSetInstance_ID", referenceId);
                    }
                    else if (GetString(importRequisition, "Lot") is not null
                             || GetString(importRequisition, "SerNo") is not null)
                    {
                        if (product.IsInstanceAttribute())
                        {
                            var attributeSet = product.GetAttributeSet()!;
                            var attributeSetInstance = new MAttributeSetInstance(GetCtx(), 0,
                                attributeSet.M_AttributeSet_ID, transactionName);
                            if (attributeSet.IsLot == "Y" && GetString(importRequisition, "Lot") is not null)
                            {
                                // MAttributeSetInstance.setLot(String, int) is not ported (MLot/MLotCtl are not on
                                // disk); the Lot column is written directly.
                                attributeSetInstance.Lot = GetString(importRequisition, "Lot");
                            }

                            if (attributeSet.IsSerNo == "Y" && GetString(importRequisition, "SerNo") is not null)
                            {
                                attributeSetInstance.SerNo = GetString(importRequisition, "SerNo");
                            }

                            if (attributeSet.IsGuaranteeDate == "Y")
                            {
                                attributeSetInstance.GuaranteeDate = GetDateTime(importRequisition, "GuaranteeDate");
                            }

                            attributeSetInstance.SetDescription();
                            attributeSetInstance.SaveEx();
                            _ = attributeSetInstance.M_AttributeSetInstance_ID;
                            if (referenceId > 0)
                            {
                                SetValue(importRequisition, "M_AttributeSetInstance_ID", referenceId);
                            }

                            // ModelValidationEngine.get().fireImportValidate(...);  omitted.
                        }
                        else
                        {
                            AddError("M_AttributeSetInstance_ID");
                        }
                    }
                }
            }

            ok = true;
        }
        catch (Exception e)
        {
            AddError(e.Message);
        }

        return ok;
    }

    /// <summary>
    /// Import Constructor.
    /// </summary>
    /// <param name="importRequisition">Import record.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <returns>The product, or <see langword="null"/> when it could not be created.</returns>
    private MProduct? CreateProduct(GenericPO importRequisition, string? transactionName)
    {
        var product = new MProduct(GetCtx(), GetInt(importRequisition, "M_Product_ID"), transactionName);
        //	Validate mandatory values
        var isValid = true;
        if (product.GetID() <= 0)
        {
            if (GetInt(importRequisition, "M_Product_Category_ID") <= 0)
            {
                isValid = false;
                AddError("M_Product_Category_ID");
            }

            if (GetInt(importRequisition, "C_TaxCategory_ID") <= 0)
            {
                isValid = false;
                AddError("C_TaxCategory_ID");
            }

            if (GetInt(importRequisition, "C_UOM_ID") <= 0)
            {
                isValid = false;
                AddError("C_UOM_ID");
            }

            if (global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductValue")))
            {
                isValid = false;
                AddError("Value");
            }

            if (global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductName")))
            {
                isValid = false;
                AddError("Name");
            }

            if (global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductType")))
            {
                isValid = false;
                AddError("ProductType");
            }
        }

        if (isValid)
        {
            if (GetInt(importRequisition, "AD_Org_ID") > 0)
            {
                product.Set_ValueOfColumn("AD_Org_ID", GetInt(importRequisition, "AD_Org_ID"));
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductValue")))
            {
                product.Value = GetString(importRequisition, "ProductValue");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductName")))
            {
                product.Name = GetString(importRequisition, "ProductName");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "Description")))
            {
                product.Description = GetString(importRequisition, "Description");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "DocumentNote")))
            {
                product.DocumentNote = GetString(importRequisition, "DocumentNote");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "Help")))
            {
                product.Help = GetString(importRequisition, "Help");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "UPC")))
            {
                product.UPC = GetString(importRequisition, "UPC");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "SKU")))
            {
                product.SKU = GetString(importRequisition, "SKU");
            }

            if (GetInt(importRequisition, "C_UOM_ID") > 0)
            {
                product.C_UOM_ID = GetInt(importRequisition, "C_UOM_ID");
            }

            if (GetInt(importRequisition, "M_Product_Category_ID") > 0)
            {
                product.M_Product_Category_ID = GetInt(importRequisition, "M_Product_Category_ID");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductType")))
            {
                product.ProductType = GetString(importRequisition, "ProductType");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ImageURL")))
            {
                product.ImageURL = GetString(importRequisition, "ImageURL");
            }

            if (!global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "DescriptionURL")))
            {
                product.DescriptionURL = GetString(importRequisition, "DescriptionURL");
            }

            if (GetInt(importRequisition, "M_Product_Class_ID") > 0)
            {
                product.M_Product_Class_ID = GetInt(importRequisition, "M_Product_Class_ID");
            }

            if (GetInt(importRequisition, "M_Product_Classification_ID") > 0)
            {
                product.M_Product_Classification_ID = GetInt(importRequisition, "M_Product_Classification_ID");
            }

            if (GetInt(importRequisition, "M_Product_Group_ID") > 0)
            {
                product.M_Product_Group_ID = GetInt(importRequisition, "M_Product_Group_ID");
            }

            if (GetInt(importRequisition, "C_TaxCategory_ID") > 0)
            {
                product.C_TaxCategory_ID = GetInt(importRequisition, "C_TaxCategory_ID");
            }

            product.SaveEx();
            SetValue(importRequisition, "M_Product_ID", product.GetID());
        }
        else
        {
            product = null;
        }

        // ModelValidationEngine.get().fireImportValidate(this, importRequisition, product, ImportValidator.TIMING_AFTER_IMPORT);
        //	omitted: the validation engine is not ported.
        return product;
    }	//	MProduct

    /// <summary>
    /// Fill values and validate requisition data.
    /// </summary>
    /// <param name="importRequisition">Import record.</param>
    /// <param name="transactionName">Transaction name.</param>
    private void FillIdValues(GenericPO importRequisition, string transactionName)
    {
        // ModelValidationEngine.get().fireImportValidate(this, null, null, ImportValidator.TIMING_BEFORE_VALIDATE);
        //	omitted: the validation engine is not ported.
        var referenceId = 0;
        if (GetInt(importRequisition, "AD_OrgTrx_ID") > 0)
        {
            referenceId = GetInt(importRequisition, "AD_OrgTrx_ID");
        }

        if (referenceId <= 0)
        {
            referenceId = GetIdOnlyClient(MOrg.Table_Name, MOrg.COLUMNNAME_Value + "=?", transactionName,
                GetString(importRequisition, "OrgTrxValue"));
        }

        if (referenceId > 0)
        {
            SetValue(importRequisition, "AD_OrgTrx_ID", referenceId);
        }

        //	Document Type
        referenceId = GetInt(importRequisition, "C_DocType_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "DocTypeName")))
        {
            referenceId = GetIdOnlyClient(X_C_DocType.Table_Name,
                X_C_DocType.COLUMNNAME_Name + " = ? AND " + X_C_DocType.COLUMNNAME_DocBaseType + " = ?",
                transactionName, GetString(importRequisition, "DocTypeName"), DOCBASETYPE_PurchaseRequisition);
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_DocType_ID", referenceId);
            }
            else
            {
                AddError("C_DocType_ID");
            }
        }

        //	Price List
        referenceId = GetInt(importRequisition, "M_PriceList_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "PriceListName")))
        {
            referenceId = GetIdOnlyClient(X_M_PriceList.Table_Name,
                X_M_PriceList.COLUMNNAME_Name + " = ? AND " + X_M_PriceList.COLUMNNAME_IsSOPriceList + " = 'N'",
                transactionName, GetString(importRequisition, "PriceListName"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "M_PriceList_ID", referenceId);
            }
            else
            {
                AddError("M_PriceList_ID");
            }
        }

        //	Warehouse
        referenceId = GetInt(importRequisition, "M_Warehouse_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "WarehouseValue")))
        {
            referenceId = GetIdOnlyClient(X_M_Warehouse.Table_Name,
                X_M_Warehouse.COLUMNNAME_Value + " = ?", transactionName,
                GetString(importRequisition, "WarehouseValue"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "M_Warehouse_ID", referenceId);
            }
            else
            {
                AddError("M_Warehouse_ID");
            }
        }

        //	Business Partner
        referenceId = GetInt(importRequisition, "C_BPartner_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "BPartnerValue")))
        {
            referenceId = GetIdOnlyClient(X_C_BPartner.Table_Name,
                "(" + X_C_BPartner.COLUMNNAME_Value + " = ? OR " + X_C_BPartner.COLUMNNAME_TaxID + " = ?)",
                transactionName, GetString(importRequisition, "BPartnerValue"),
                GetString(importRequisition, "BPartnerValue"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_BPartner_ID", referenceId);
            }
            else
            {
                AddError("C_BPartner_ID");
            }
        }

        //	Product
        referenceId = GetInt(importRequisition, "M_Product_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductValue")))
        {
            referenceId = GetIdOnlyClient(X_M_Product.Table_Name,
                "(" + X_M_Product.COLUMNNAME_Value + " = ? OR " + X_M_Product.COLUMNNAME_UPC + " = ? OR "
                + X_M_Product.COLUMNNAME_SKU + " = ?)", transactionName,
                GetString(importRequisition, "ProductValue"), GetString(importRequisition, "ProductValue"),
                GetString(importRequisition, "ProductValue"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "M_Product_ID", referenceId);
            }
        }

        //	Charge
        referenceId = GetInt(importRequisition, "C_Charge_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ChargeName")))
        {
            referenceId = GetIdOnlyClient(X_C_Charge.Table_Name,
                X_C_Charge.COLUMNNAME_Name + " = ?", transactionName, GetString(importRequisition, "ChargeName"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_Charge_ID", referenceId);
            }
            else
            {
                AddError("C_Charge_ID");
            }
        }

        //	Tax from Name
        referenceId = GetInt(importRequisition, "C_Tax_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "Tax_Value")))
        {
            referenceId = GetIdOnlyClient(X_C_Tax.Table_Name,
                X_C_Tax.COLUMNNAME_Name + " = ?", transactionName, GetString(importRequisition, "Tax_Value"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_Tax_ID", referenceId);
            }
            else
            {
                AddError("C_Tax_ID");
            }
        }

        //	Tax from Tax Indicator
        referenceId = GetInt(importRequisition, "C_Tax_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "Tax_Value")))
        {
            referenceId = GetIdOnlyClient(X_C_Tax.Table_Name,
                X_C_Tax.COLUMNNAME_TaxIndicator + " = ?", transactionName,
                GetString(importRequisition, "Tax_Value"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_Tax_ID", referenceId);
            }
            else
            {
                AddError("C_Tax_ID");
            }
        }

        referenceId = GetInt(importRequisition, "C_BPartner_Location_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "BPartnerAddress_Value")))
        {
            referenceId = GetIdOnlyClient(X_C_BPartner_Location.Table_Name,
                X_C_BPartner_Location.COLUMNNAME_Name + " = ?", transactionName,
                GetString(importRequisition, "BPartnerAddress_Value"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_BPartner_Location_ID", referenceId);
            }
            else
            {
                AddError("C_BPartner_Location_ID");
            }
        }

        // Set Activity
        MActivity? activity = null;
        if (GetInt(importRequisition, "C_Activity_ID") > 0)
        {
            activity = MActivity.GetById(GetCtx(), GetInt(importRequisition, "C_Activity_ID"), transactionName);
        }

        if (activity is null && GetString(importRequisition, "ActivityValue") is not null)
        {
            activity = MActivity.GetByValue(GetCtx(), GetString(importRequisition, "ActivityValue"), transactionName);
        }

        if (activity is not null && activity.GetID() > 0)
        {
            SetValue(importRequisition, "C_Activity_ID", activity.GetID());
        }

        // Set Campaign
        MCampaign? campaign = null;
        if (GetInt(importRequisition, "C_Campaign_ID") > 0)
        {
            campaign = MCampaign.GetById(GetCtx(), GetInt(importRequisition, "C_Campaign_ID"), transactionName);
        }

        if (campaign is null && GetString(importRequisition, "CampaignValue") is not null)
        {
            campaign = MCampaign.GetByValue(GetCtx(), GetString(importRequisition, "CampaignValue"), transactionName);
        }

        if (campaign is not null && campaign.GetID() > 0)
        {
            SetValue(importRequisition, "C_Campaign_ID", campaign.GetID());
        }

        //Set Project
        // MProject is not on disk; the MProject.getById/getByValue queries are executed over C_Project (client filter,
        // no active-record filter, as in Java).
        var projectId = 0;
        if (GetInt(importRequisition, "C_Project_ID") > 0)
        {
            projectId = GetProjectIdById(transactionName, GetInt(importRequisition, "C_Project_ID"));
        }

        if (projectId <= 0 && GetString(importRequisition, "ProjectValue") is not null)
        {
            projectId = GetProjectIdByValue(transactionName, GetString(importRequisition, "ProjectValue"));
        }

        if (projectId > 0)
        {
            SetValue(importRequisition, "C_Project_ID", projectId);
        }

        if (GetInt(importRequisition, "M_Product_ID") <= 0 && GetInt(importRequisition, "C_Charge_ID") <= 0)
        {
            //	Product Category
            referenceId = GetInt(importRequisition, "M_Product_Category_ID");
            if (referenceId <= 0
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProductCategory_Value")))
            {
                referenceId = GetIdOnlyClient(X_M_Product_Category.Table_Name,
                    X_M_Product_Category.COLUMNNAME_Value + " = ?", transactionName,
                    GetString(importRequisition, "ProductCategory_Value"));
                if (referenceId > 0)
                {
                    SetValue(importRequisition, "M_Product_Category_ID", referenceId);
                }
                else
                {
                    AddError("M_Product_Category_ID");
                }
            }

            //	Tax Category
            referenceId = GetInt(importRequisition, "C_TaxCategory_ID");
            if (referenceId <= 0
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "TaxCategoryName")))
            {
                referenceId = GetIdOnlyClient(X_C_TaxCategory.Table_Name,
                    X_C_TaxCategory.COLUMNNAME_Name + " = ?", transactionName,
                    GetString(importRequisition, "TaxCategoryName"));
                if (referenceId > 0)
                {
                    SetValue(importRequisition, "C_TaxCategory_ID", referenceId);
                }
                else
                {
                    AddError("C_TaxCategory_ID");
                }
            }

            //	UOM
            referenceId = GetInt(importRequisition, "C_UOM_ID");
            if (referenceId <= 0
                && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "X12DE355")))
            {
                referenceId = GetId(X_C_UOM.Table_Name, X_C_UOM.COLUMNNAME_X12DE355 + " = ?", transactionName,
                    GetString(importRequisition, "X12DE355"));
                if (referenceId > 0)
                {
                    SetValue(importRequisition, "C_UOM_ID", referenceId);
                }
                else
                {
                    AddError("C_UOM_ID");
                }
            }
        }

        //	Project Phase
        referenceId = GetInt(importRequisition, "C_ProjectPhase_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "ProjectPhaseName")))
        {
            referenceId = GetIdOnlyClient(X_C_ProjectPhase.Table_Name,
                X_C_ProjectPhase.COLUMNNAME_Name + " = ?", transactionName,
                GetString(importRequisition, "ProjectPhaseName"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "C_ProjectPhase_ID", referenceId);
            }
            else
            {
                AddError("C_ProjectPhase_ID");
            }
        }

        //	User
        referenceId = GetInt(importRequisition, "AD_User_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "UserAgent")))
        {
            referenceId = GetIdOnlyClient(X_AD_User.Table_Name,
                "(" + X_AD_User.COLUMNNAME_Value + " = ? OR " + X_AD_User.COLUMNNAME_Name + " = ?)",
                transactionName, GetString(importRequisition, "UserAgent"),
                GetString(importRequisition, "UserAgent"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "AD_User_ID", referenceId);
            }
            else
            {
                AddError("AD_User_ID");
            }
        }

        //	User 1
        referenceId = GetInt(importRequisition, "User1_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "UserValue1")))
        {
            referenceId = GetIdOnlyClient(X_C_ElementValue.Table_Name,
                X_C_ElementValue.COLUMNNAME_Value + " = ?", transactionName,
                GetString(importRequisition, "UserValue1"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "User1_ID", referenceId);
            }
            else
            {
                AddError("C_ElementValue_ID");
            }
        }

        //	User 2
        referenceId = GetInt(importRequisition, "User2_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "UserValue2")))
        {
            referenceId = GetIdOnlyClient(X_C_ElementValue.Table_Name,
                X_C_ElementValue.COLUMNNAME_Value + " = ?", transactionName,
                GetString(importRequisition, "UserValue2"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "User2_ID", referenceId);
            }
            else
            {
                AddError("C_ElementValue_ID");
            }
        }

        //	User 3
        referenceId = GetInt(importRequisition, "User3_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "UserValue3")))
        {
            referenceId = GetIdOnlyClient(X_C_ElementValue.Table_Name,
                X_C_ElementValue.COLUMNNAME_Value + " = ?", transactionName,
                GetString(importRequisition, "UserValue3"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "User3_ID", referenceId);
            }
            else
            {
                AddError("C_ElementValue_ID");
            }
        }

        //	User 4
        referenceId = GetInt(importRequisition, "User4_ID");
        if (referenceId <= 0
            && !global::Compiere.Util.Util.IsEmpty(GetString(importRequisition, "UserValue4")))
        {
            referenceId = GetIdOnlyClient(X_C_ElementValue.Table_Name,
                X_C_ElementValue.COLUMNNAME_Value + " = ?", transactionName,
                GetString(importRequisition, "UserValue4"));
            if (referenceId > 0)
            {
                SetValue(importRequisition, "User4_ID", referenceId);
            }
            else
            {
                AddError("C_ElementValue_ID");
            }
        }

        //	Save it
        if (stringError.Length > 0 && stringError.ToString().Length > 0)
        {
            SetValue(importRequisition, "I_ErrorMsg", Msg.ParseTranslation(GetCtx(), stringError.ToString()));
        }
        else if (GetInt(importRequisition, "M_Product_ID") <= 0 && GetInt(importRequisition, "C_Charge_ID") <= 0)
        {
            ImportProduct(importRequisition, null);
        }

        //	Date
        if (GetDateTime(importRequisition, "DateRequired") is null)
        {
            SetValue(importRequisition, "DateRequired", TimeUtil.GetDay(DateTime.Now));
        }

        if (GetDateTime(importRequisition, "DateDoc") is null)
        {
            SetValue(importRequisition, "DateDoc", TimeUtil.GetDay(DateTime.Now));
        }

        importRequisition.SaveEx();
        //	
        // ModelValidationEngine.get().fireImportValidate(this, importRequisition, null, ImportValidator.TIMING_AFTER_VALIDATE);
        //	omitted: the validation engine is not ported.
    }

    /// <summary>
    /// Add error to string.
    /// </summary>
    /// <param name="columnName">Column name.</param>
    private void AddError(string columnName)
    {
        if (stringError.Length > 0)
        {
            stringError.Append(", ");
        }

        stringError.Append("@").Append(columnName).Append("@ @NotFound@");
    }

    /// <summary>
    /// Gets the first id of a table with the client filter.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <param name="parameters">Parameters.</param>
    /// <returns>The first id, or 0.</returns>
    private int GetIdOnlyClient(string tableName, string whereClause, string? transactionName,
        params object?[] parameters)
    {
        var ids = new Query(GetCtx(), tableName, whereClause, transactionName)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .SetParameters(parameters).GetIDsAsList();
        return ids.Count > 0 ? ids[0] : 0;
    }

    /// <summary>
    /// Gets the first id of a table without the client filter.
    /// </summary>
    /// <param name="tableName">Table name.</param>
    /// <param name="whereClause">Where clause.</param>
    /// <param name="transactionName">Transaction name.</param>
    /// <param name="parameters">Parameters.</param>
    /// <returns>The first id, or 0.</returns>
    private int GetId(string tableName, string whereClause, string? transactionName, params object?[] parameters)
    {
        var ids = new Query(GetCtx(), tableName, whereClause, transactionName)
            .SetOnlyActiveRecords(true)
            .SetParameters(parameters).GetIDsAsList();
        return ids.Count > 0 ? ids[0] : 0;
    }

    /// <summary>
    /// <c>MProject.getById</c> query over <c>C_Project</c> (client filter only, as in Java).
    /// </summary>
    /// <param name="transactionName">Transaction name.</param>
    /// <param name="projectId">Project id.</param>
    /// <returns>The project id, or 0.</returns>
    private int GetProjectIdById(string? transactionName, int projectId)
    {
        if (projectId <= 0)
        {
            return 0;
        }

        var ids = new Query(GetCtx(), X_C_Project.Table_Name, X_C_Project.COLUMNNAME_C_Project_ID + " = ?",
                transactionName)
            .SetClient_ID()
            .SetParameters(projectId)
            .GetIDsAsList();
        return ids.Count > 0 ? ids[0] : 0;
    }

    /// <summary>
    /// <c>MProject.getByValue</c> query over <c>C_Project</c> (client filter only, as in Java).
    /// </summary>
    /// <param name="transactionName">Transaction name.</param>
    /// <param name="projectValue">Project value.</param>
    /// <returns>The project id, or 0.</returns>
    private int GetProjectIdByValue(string? transactionName, string? projectValue)
    {
        if (projectValue is null)
        {
            return 0;
        }

        var ids = new Query(GetCtx(), X_C_Project.Table_Name, X_C_Project.COLUMNNAME_Value + " = ?", transactionName)
            .SetClient_ID()
            .SetParameters(projectValue)
            .GetIDsAsList();
        return ids.Count > 0 ? ids[0] : 0;
    }

    /// <summary>The Organization parameter value.</summary>
    private int GetOrgId() => orgId;

    /// <summary>The User/Contact parameter value.</summary>
    private int GetUserId() => userId;

    /// <summary>The Document Action parameter value.</summary>
    private string? GetDocAction() => docAction;

    /// <summary>Sets the Document Action parameter value.</summary>
    /// <param name="value">Document action.</param>
    private void SetDocAction(string? value) => docAction = value;

    /// <summary>Whether old imported records are deleted.</summary>
    private bool IsDeleteOldImported() => isDeleteOldImported;

    /// <summary>Whether requisitions are consolidated.</summary>
    private bool IsConsolidateRequisition() => isConsolidateRequisition;

    /// <summary>
    /// Reads an integer column of a generic import row.
    /// </summary>
    /// <param name="importRequisition">Import row.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The integer value, or 0.</returns>
    private static int GetInt(PO importRequisition, string columnName)
        => importRequisition.Get_ValueAsInt(importRequisition.GetColumnIndex(columnName));

    /// <summary>
    /// Reads a string column of a generic import row.
    /// </summary>
    /// <param name="importRequisition">Import row.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The string value, or <see langword="null"/>.</returns>
    private static string? GetString(PO importRequisition, string columnName)
        => importRequisition.Get_ValueAsString(importRequisition.GetColumnIndex(columnName));

    /// <summary>
    /// Reads a decimal column of a generic import row.
    /// </summary>
    /// <param name="importRequisition">Import row.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The decimal value, or <see langword="null"/>.</returns>
    private static decimal? GetDecimal(PO importRequisition, string columnName)
        => importRequisition.Get_ValueAsDecimal(importRequisition.GetColumnIndex(columnName));

    /// <summary>
    /// Reads a timestamp column of a generic import row.
    /// </summary>
    /// <param name="importRequisition">Import row.</param>
    /// <param name="columnName">Column name.</param>
    /// <returns>The date value, or <see langword="null"/>.</returns>
    private static DateTime? GetDateTime(PO importRequisition, string columnName)
        => importRequisition.Get_ValueAsDateTime(importRequisition.GetColumnIndex(columnName));

    /// <summary>
    /// Writes a column of a generic import row.
    /// </summary>
    /// <param name="importRequisition">Import row.</param>
    /// <param name="columnName">Column name.</param>
    /// <param name="value">Value.</param>
    private static void SetValue(PO importRequisition, string columnName, object? value)
        => importRequisition.Set_ValueOfColumn(columnName, value);

    /// <summary>The table being imported into.</summary>
    public string? GetImportTableName()
    {
        return ImportTableName;
    }

    /// <summary>The where clause of the import.</summary>
    public string? GetWhereClause()
    {
        return " AND AD_Client_ID = " + GetAD_Client_ID();
    }
}
