using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using CLogger = Compiere.Util.CLogger;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Document type.
/// Port of <c>org.compiere.model.MDocType</c>.
/// </summary>
/// <remarks>
/// The document base-type/sub-type constants are declared here because the generator does not emit reference-list
/// constants; the values match Java's <c>X_C_DocType</c>.
/// </remarks>
public class MDocType : X_C_DocType
{
    /// <summary>Reference id of the document base type list.</summary>
    public const int DOCBASETYPE_AD_Reference_ID = 183;

    /// <summary>Document base type: sales order.</summary>
    public const string DOCBASETYPE_SalesOrder = "SOO";

    /// <summary>Document base type: material delivery.</summary>
    public const string DOCBASETYPE_MaterialDelivery = "MMS";

    /// <summary>Document base type: purchase order.</summary>
    public const string DOCBASETYPE_PurchaseOrder = "POO";

    /// <summary>Document base type: AP invoice.</summary>
    public const string DOCBASETYPE_APInvoice = "API";

    /// <summary>Document base type: AR invoice.</summary>
    public const string DOCBASETYPE_ARInvoice = "ARI";

    /// <summary>Document base type: material receipt.</summary>
    public const string DOCBASETYPE_MaterialReceipt = "MMR";

    /// <summary>Document base type: AP credit memo.</summary>
    public const string DOCBASETYPE_APCreditMemo = "APC";

    /// <summary>Document base type: AR credit memo.</summary>
    public const string DOCBASETYPE_ARCreditMemo = "ARC";

    /// <summary>Document base type: AR receipt.</summary>
    public const string DOCBASETYPE_ARReceipt = "ARR";

    /// <summary>Document base type: AP payment.</summary>
    public const string DOCBASETYPE_APPayment = "APP";

    /// <summary>Document sub type: quotation.</summary>
    public const string DOCSUBTYPESO_Quotation = "OB";

    /// <summary>Document sub type: proposal.</summary>
    public const string DOCSUBTYPESO_Proposal = "ON";

    private static readonly CCache<int, MDocType> s_cache = new(Table_Name, 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDocType));

    /// <summary>Returns the document type of an org/base type/sub type, or 0.</summary>
    public static int GetDocTypeBaseOnSubType(int orgId, string? docBaseType, string? docSubTypeSo)
    {
        int? documentId = null;
        foreach (var docType in GetOfDocBaseType(Env.GetCtx(), docBaseType))
        {
            if (docSubTypeSo is not null
                && docSubTypeSo == docType.DocSubTypeSO
                && docType.AD_Org_ID == orgId)
            {
                documentId = docType.GetID();
            }
        }

        foreach (var docType in GetOfDocBaseType(Env.GetCtx(), docBaseType))
        {
            if (docSubTypeSo is not null && docSubTypeSo == docType.DocSubTypeSO)
            {
                documentId = docType.GetID();
            }
        }

        return documentId ?? 0;
    }

    /// <summary>The first document type id of a base type, or 0.</summary>
    public static int GetDocType(string? docBaseType)
    {
        var doc = GetOfDocBaseType(Env.GetCtx(), docBaseType);
        return doc.Length > 0 ? doc[0].GetID() : 0;
    }

    /// <summary>The document type id of a base type for an org (falling back to the first), or throws.</summary>
    public static int GetDocType(string? docBaseType, int adOrgId)
    {
        var docs = GetOfDocBaseType(Env.GetCtx(), docBaseType);

        if (docs.Length == 0)
        {
            throw new AdempiereException("@C_DocType_ID@ @NotFound@ " + docBaseType);
        }

        foreach (var doc in docs)
        {
            if (doc.AD_Org_ID == adOrgId)
            {
                return doc.C_DocType_ID;
            }
        }

        return docs[0].C_DocType_ID;
    }

    /// <summary>The active document types of a base type for the current client.</summary>
    public static MDocType[] GetOfDocBaseType(IDictionary<string, object?> ctx, string? docBaseType)
    {
        const string WhereClause = "AD_Client_ID=? AND DocBaseType=?";
        return [.. new Query(ctx, Table_Name, WhereClause, null)
            .SetParameters(Env.GetAD_Client_ID(ctx), docBaseType)
            .SetOnlyActiveRecords(true)
            .SetOrderBy("IsDefault DESC, C_DocType_ID")
            .List<MDocType>()];
    }

    /// <summary>The active document types of the current client.</summary>
    public static MDocType[] GetOfClient(IDictionary<string, object?> ctx)
        => [.. new Query(ctx, Table_Name, null, null)
            .SetClient_ID()
            .SetOnlyActiveRecords(true)
            .List<MDocType>()];

    /// <summary>Returns the cached document type.</summary>
    public static MDocType Get(IDictionary<string, object?> ctx, int cDocTypeId)
    {
        var retValue = s_cache.Get(cDocTypeId);
        if (retValue is null)
        {
            retValue = new MDocType(ctx, cDocTypeId, null);
            s_cache.Put(cDocTypeId, retValue);
        }

        return retValue;
    }

    /// <summary>Clears the cache.</summary>
    public static void ResetCache() => s_cache.Clear();

    /// <summary>Loads a document type by ID.</summary>
    public MDocType(IDictionary<string, object?> ctx, int cDocTypeId, string? trxName = null)
        : base(ctx, cDocTypeId, trxName)
    {
        if (cDocTypeId == 0)
        {
            DocumentCopies = 0;
            HasCharges = "N";
            IsDefault = "N";
            IsDocNoControlled = "N";
            IsSOTrx = "N";
            IsPickQAConfirm = "N";
            IsShipConfirm = "N";
            IsSplitWhenDifference = "N";
            //
            IsCreateCounter = "Y";
            IsDefaultCounterDoc = "N";
            IsIndexed = "Y";
        }
    }

    /// <summary>Creates a document type from the current reader row.</summary>
    public MDocType(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a document type with a base type and a name.</summary>
    public MDocType(IDictionary<string, object?> ctx, string? docBaseType, string? name, string? trxName = null)
        : this(ctx, 0, trxName)
    {
        Set_ValueNoCheck("AD_Org_ID", 0);
        Set_ValueNoCheck("DocBaseType", docBaseType);
        Name = name;
        PrintName = name;
        SetGL_Category_ID();
    }

    /// <summary>Sets the default GL category of the client.</summary>
    public void SetGL_Category_ID()
    {
        const string Sql = "SELECT GL_Category_ID FROM GL_Category"
                           + " WHERE AD_Client_ID=?"
                           + " ORDER BY IsDefault DESC, GL_Category_ID";
        var glCategoryId = DB.GetSQLValue(Get_TrxName(), Sql, Get_ValueAsInt(GetColumnIndex("AD_Client_ID")));
        Set_ValueNoCheck("GL_Category_ID", glCategoryId);
    }

    /// <summary>Recomputes <c>IsSOTrx</c> from the document base type.</summary>
    public void SetIsSOTrx()
    {
        var isSoTrx = DocBaseType == DOCBASETYPE_SalesOrder
                      || DocBaseType == DOCBASETYPE_MaterialDelivery
                      || (DocBaseType?.StartsWith("AR", StringComparison.Ordinal) ?? false);
        Set_ValueNoCheck("IsSOTrx", isSoTrx ? "Y" : "N");
    }

    /// <inheritdoc />
    public override string ToString()
        => "MDocType[" + GetID() + "-" + Name
           + ",DocNoSequence_ID=" + Get_ValueAsInt(GetColumnIndex("DocNoSequence_ID"))
           + "]";

    /// <summary>Whether this is a quotation (sales order + quotation sub type).</summary>
    public bool IsQuotation() => DocSubTypeSO == DOCSUBTYPESO_Quotation && DocBaseType == DOCBASETYPE_SalesOrder;

    /// <summary>Whether this is a proposal.</summary>
    public bool IsProposal() => DocSubTypeSO == DOCSUBTYPESO_Proposal && DocBaseType == DOCBASETYPE_SalesOrder;

    /// <summary>Whether this is an offer (proposal or quotation).</summary>
    public bool IsOffer()
        => (DocSubTypeSO == DOCSUBTYPESO_Proposal || DocSubTypeSO == DOCSUBTYPESO_Quotation)
           && DocBaseType == DOCBASETYPE_SalesOrder;

    /// <summary>The print name, translated when a language is given.</summary>
    public string? GetPrintName(string? adLanguage)
        => string.IsNullOrEmpty(adLanguage) ? PrintName : Get_Translation(COLUMNNAME_PrintName, adLanguage);

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord) => ValidDocBaseType();

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (newRecord && success)
        {
            // Add doc type/action access to all roles of the client.
            var sqlDocAction = "INSERT INTO AD_Document_Action_Access "
                               + "(AD_Client_ID,AD_Org_ID,IsActive,Created,CreatedBy,Updated,UpdatedBy,"
                               + "C_DocType_ID , AD_Ref_List_ID, AD_Role_ID) "
                               + "(SELECT "
                               + Get_ValueAsInt(GetColumnIndex("AD_Client_ID")) + ",0,'Y', CURRENT_TIMESTAMP,"
                               + Get_ValueAsInt(GetColumnIndex("UpdatedBy")) + ", CURRENT_TIMESTAMP,"
                               + Get_ValueAsInt(GetColumnIndex("UpdatedBy"))
                               + ", doctype.C_DocType_ID, action.AD_Ref_List_ID, rol.AD_Role_ID "
                               + "FROM AD_Client client "
                               + "INNER JOIN C_DocType doctype ON (doctype.AD_Client_ID=client.AD_Client_ID) "
                               + "INNER JOIN AD_Ref_List action ON (action.AD_Reference_ID=135) "
                               + "INNER JOIN AD_Role rol ON (rol.AD_Client_ID=client.AD_Client_ID) "
                               + "WHERE client.AD_Client_ID=" + Get_ValueAsInt(GetColumnIndex("AD_Client_ID"))
                               + " AND doctype.C_DocType_ID=" + GetID()
                               + " AND rol.IsManual='N'"
                               + ")";

            var docAct = DB.ExecuteUpdate(sqlDocAction, parameters: null, Get_TrxName());
            Log.Fine("AD_Document_Action_Access=" + docAct);
        }

        return success;
    }

    /// <inheritdoc />
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            // Delete access records.
            var docActDel = DB.ExecuteUpdate(
                "DELETE FROM AD_Document_Action_Access WHERE C_DocType_ID=" + Get_IDOld(),
                parameters: null, Get_TrxName());
            Log.Fine("Delete AD_Document_Action_Access=" + docActDel + " for C_DocType_ID: " + Get_IDOld());
        }

        return success;
    }

    /// <summary>Validates (and fills) the document base type reference.</summary>
    private bool ValidDocBaseType()
    {
        var valid = true;
        var table = MTable.Get(Env.GetCtx(), MDocBaseType.Table_Name);
        if (table is not null)
        {
            if (Get_ValueAsInt(GetColumnIndex("C_DocBaseType_ID")) == 0)
            {
                var maybeDocBaseType = MDocBaseType.Get(DocBaseType, Get_TrxName());
                if (maybeDocBaseType is not null)
                {
                    Set_ValueNoCheck("C_DocBaseType_ID", maybeDocBaseType.GetID());
                }
            }

            var documentBaseType = MDocBaseType.Get(Get_ValueAsInt(GetColumnIndex("C_DocBaseType_ID")), Get_TrxName());
            if (documentBaseType is not null && documentBaseType.DocBaseType != DocBaseType)
            {
                valid = false;
            }
        }

        return valid;
    }
}
