using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Counter document type mapping.
/// Port of <c>org.compiere.model.MDocTypeCounter</c>.
/// </summary>
public class MDocTypeCounter : X_C_DocTypeCounter
{
    private static readonly CCache<int, MDocTypeCounter> s_cache = new("C_DocTypeCounter", 20);
    private static readonly CCache<int, MDocTypeCounter> s_counter = new("C_DocTypeCounter", 20);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MDocTypeCounter));

    /// <summary>The counter document type id of a document type (-1 = none, 0 = unmapped).</summary>
    public static int GetCounterDocType_ID(IDictionary<string, object?> ctx, int cDocTypeId)
    {
        // Direct relationship.
        var dtCounter = GetCounterDocType(ctx, cDocTypeId);
        if (dtCounter is not null)
        {
            if (dtCounter.IsCreateCounter != "Y" || dtCounter.IsValid != "Y")
            {
                return -1;
            }

            return dtCounter.Get_ValueAsInt(dtCounter.GetColumnIndex("Counter_C_DocType_ID"));
        }

        // Indirect relationship.
        var counterCDocTypeId = 0;
        var dt = MDocType.Get(ctx, cDocTypeId);
        if (dt.IsCreateCounter != "Y")
        {
            return -1;
        }

        var cDocBaseType = GetCounterDocBaseType(dt.DocBaseType);
        if (cDocBaseType is null)
        {
            return 0;
        }

        var counters = MDocType.GetOfDocBaseType(ctx, cDocBaseType);
        for (var i = 0; i < counters.Length; i++)
        {
            var counter = counters[i];
            if (counter.IsDefaultCounterDoc == "Y")
            {
                counterCDocTypeId = counter.C_DocType_ID;
                break;
            }

            if (counter.IsDefault == "Y")
            {
                counterCDocTypeId = counter.C_DocType_ID;
            }
            else if (i == 0)
            {
                counterCDocTypeId = counter.C_DocType_ID;
            }
        }

        return counterCDocTypeId;
    }

    /// <summary>The counter document type mapping, or <see langword="null"/>.</summary>
    public static MDocTypeCounter? GetCounterDocType(IDictionary<string, object?> ctx, int cDocTypeId)
    {
        var cached = s_counter.Get(cDocTypeId);
        if (cached is not null)
        {
            return cached;
        }

        // Direct relationship.
        MDocTypeCounter? temp = null;
        const string Sql = "SELECT * FROM C_DocTypeCounter WHERE C_DocType_ID=?";
        try
        {
            using var statement = DB.PrepareStatement(Sql, new object?[] { cDocTypeId });
            using var reader = statement.ExecuteReader();
            while (cached is null && reader.Read())
            {
                cached = new MDocTypeCounter(ctx, reader, null);
                if (cached.IsCreateCounter != "Y" || cached.IsValid != "Y")
                {
                    temp = cached;
                    cached = null;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "getCounterDocType", ex);
        }

        if (cached is not null) // Valid.
        {
            return cached;
        }

        if (temp is not null) // Invalid.
        {
            return temp;
        }

        return null; // Nothing found.
    }

    /// <summary>Returns the cached mapping, loading it when needed.</summary>
    public static MDocTypeCounter Get(IDictionary<string, object?> ctx, int cDocTypeCounterId, string? trxName)
    {
        var cached = s_cache.Get(cDocTypeCounterId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MDocTypeCounter(ctx, cDocTypeCounterId, trxName);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cDocTypeCounterId, retValue);
        }

        return retValue;
    }

    /// <summary>The counter document base type of a base type, or <see langword="null"/>.</summary>
    public static string? GetCounterDocBaseType(string? docBaseType)
    {
        if (docBaseType is null)
        {
            return null;
        }

        string? retValue = null;
        // SO/PO.
        if (docBaseType == MDocType.DOCBASETYPE_SalesOrder)
        {
            retValue = MDocType.DOCBASETYPE_PurchaseOrder;
        }
        else if (docBaseType == MDocType.DOCBASETYPE_PurchaseOrder)
        {
            retValue = MDocType.DOCBASETYPE_SalesOrder;
        }
        // AP/AR invoice.
        else if (docBaseType == MDocType.DOCBASETYPE_APInvoice)
        {
            retValue = MDocType.DOCBASETYPE_ARInvoice;
        }
        else if (docBaseType == MDocType.DOCBASETYPE_ARInvoice)
        {
            retValue = MDocType.DOCBASETYPE_APInvoice;
        }
        // Shipment.
        else if (docBaseType == MDocType.DOCBASETYPE_MaterialDelivery)
        {
            retValue = MDocType.DOCBASETYPE_MaterialReceipt;
        }
        else if (docBaseType == MDocType.DOCBASETYPE_MaterialReceipt)
        {
            retValue = MDocType.DOCBASETYPE_MaterialDelivery;
        }
        // AP/AR credit memo.
        else if (docBaseType == MDocType.DOCBASETYPE_APCreditMemo)
        {
            retValue = MDocType.DOCBASETYPE_ARCreditMemo;
        }
        else if (docBaseType == MDocType.DOCBASETYPE_ARCreditMemo)
        {
            retValue = MDocType.DOCBASETYPE_APCreditMemo;
        }
        // Receipt/payment.
        else if (docBaseType == MDocType.DOCBASETYPE_ARReceipt)
        {
            retValue = MDocType.DOCBASETYPE_APPayment;
        }
        else if (docBaseType == MDocType.DOCBASETYPE_APPayment)
        {
            retValue = MDocType.DOCBASETYPE_ARReceipt;
        }
        else
        {
            Log.Log(LogLevel.Severe, "getCounterDocBaseType for " + docBaseType + ": None found");
        }

        return retValue;
    }

    /// <summary>Loads a mapping by ID.</summary>
    public MDocTypeCounter(IDictionary<string, object?> ctx, int cDocTypeCounterId, string? trxName = null)
        : base(ctx, cDocTypeCounterId, trxName)
    {
        if (cDocTypeCounterId == 0)
        {
            IsCreateCounter = "Y";
            IsValid = "N";
        }
    }

    /// <summary>Creates a mapping from the current reader row.</summary>
    public MDocTypeCounter(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Sets the document type and invalidates the mapping.</summary>
    public void SetC_DocType_ID(int cDocTypeId)
    {
        Set_ValueNoCheck("C_DocType_ID", cDocTypeId);
        if (IsValid == "Y")
        {
            Set_ValueNoCheck("IsValid", "N");
        }
    }

    /// <summary>Sets the counter document type and invalidates the mapping.</summary>
    public void SetCounter_C_DocType_ID(int counterCDocTypeId)
    {
        Set_ValueNoCheck("Counter_C_DocType_ID", counterCDocTypeId);
        if (IsValid == "Y")
        {
            Set_ValueNoCheck("IsValid", "N");
        }
    }

    /// <summary>The document type, or <see langword="null"/>.</summary>
    public MDocType? GetDocType()
    {
        MDocType? dt = null;
        var cDocTypeId = Get_ValueAsInt(GetColumnIndex("C_DocType_ID"));
        if (cDocTypeId > 0)
        {
            dt = MDocType.Get(GetCtx(), cDocTypeId);
            if (dt.GetID() == 0)
            {
                dt = null;
            }
        }

        return dt;
    }

    /// <summary>The counter document type, or <see langword="null"/>.</summary>
    public MDocType? GetCounterDocType()
    {
        MDocType? dt = null;
        var counterCDocTypeId = Get_ValueAsInt(GetColumnIndex("Counter_C_DocType_ID"));
        if (counterCDocTypeId > 0)
        {
            dt = MDocType.Get(GetCtx(), counterCDocTypeId);
            if (dt.GetID() == 0)
            {
                dt = null;
            }
        }

        return dt;
    }

    /// <summary>Validates the pairing, returning <see langword="null"/> when valid or the error text.</summary>
    public string? Validate()
    {
        var dt = GetDocType();
        if (dt is null)
        {
            Log.Log(LogLevel.Severe, "No DocType=" + Get_ValueAsInt(GetColumnIndex("C_DocType_ID")));
            Set_ValueNoCheck("IsValid", "N");
            return "No Document Type";
        }

        var cDt = GetCounterDocType();
        if (cDt is null)
        {
            Log.Log(LogLevel.Severe,
                "No Counter DocType=" + Get_ValueAsInt(GetColumnIndex("Counter_C_DocType_ID")));
            Set_ValueNoCheck("IsValid", "N");
            return "No Counter Document Type";
        }

        var dtBt = dt.DocBaseType;
        var cDtBt = cDt.DocBaseType;
        Log.Fine(dtBt + " -> " + cDtBt);

        // SO / PO.
        if ((dtBt == MDocType.DOCBASETYPE_SalesOrder && cDtBt == MDocType.DOCBASETYPE_PurchaseOrder)
            || (cDtBt == MDocType.DOCBASETYPE_SalesOrder && dtBt == MDocType.DOCBASETYPE_PurchaseOrder))
        {
            Set_ValueNoCheck("IsValid", "Y");
        }
        // AP/AR invoice.
        else if ((dtBt == MDocType.DOCBASETYPE_APInvoice && cDtBt == MDocType.DOCBASETYPE_ARInvoice)
                 || (cDtBt == MDocType.DOCBASETYPE_APInvoice && dtBt == MDocType.DOCBASETYPE_ARInvoice))
        {
            Set_ValueNoCheck("IsValid", "Y");
        }
        // Shipment.
        else if ((dtBt == MDocType.DOCBASETYPE_MaterialDelivery && cDtBt == MDocType.DOCBASETYPE_MaterialReceipt)
                 || (cDtBt == MDocType.DOCBASETYPE_MaterialDelivery && dtBt == MDocType.DOCBASETYPE_MaterialReceipt))
        {
            Set_ValueNoCheck("IsValid", "Y");
        }
        // AP/AR credit memo.
        else if ((dtBt == MDocType.DOCBASETYPE_APCreditMemo && cDtBt == MDocType.DOCBASETYPE_ARCreditMemo)
                 || (cDtBt == MDocType.DOCBASETYPE_APCreditMemo && dtBt == MDocType.DOCBASETYPE_ARCreditMemo))
        {
            Set_ValueNoCheck("IsValid", "Y");
        }
        // Receipt/payment.
        else if ((dtBt == MDocType.DOCBASETYPE_ARReceipt && cDtBt == MDocType.DOCBASETYPE_APPayment)
                 || (cDtBt == MDocType.DOCBASETYPE_ARReceipt && dtBt == MDocType.DOCBASETYPE_APPayment))
        {
            Set_ValueNoCheck("IsValid", "Y");
        }
        else
        {
            Log.Warning("NOT - " + dtBt + " -> " + cDtBt);
            Set_ValueNoCheck("IsValid", "N");
            return "Not valid";
        }

        // Counter should have document numbering.
        if (cDt.IsDocNoControlled != "Y")
        {
            return "Counter Document Type should be automatically Document Number controlled";
        }

        return null;
    }

    /// <inheritdoc />
    public override string ToString()
        => "MDocTypeCounter[" + GetID() + "," + Name
           + ",C_DocType_ID=" + Get_ValueAsInt(GetColumnIndex("C_DocType_ID"))
           + ",Counter=" + Get_ValueAsInt(GetColumnIndex("Counter_C_DocType_ID"))
           + ",DocAction=" + Get_ValueAsString(GetColumnIndex("DocAction"))
           + "]";

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (Get_ValueAsInt(GetColumnIndex("AD_Org_ID")) != 0)
        {
            Set_ValueNoCheck("AD_Org_ID", 0);
        }

        if (!newRecord
            && (Is_ValueChanged("C_DocType_ID") || Is_ValueChanged("Counter_C_DocType_ID")))
        {
            Set_ValueNoCheck("IsValid", "N");
        }

        // Try to validate.
        if (IsValid != "Y")
        {
            Validate();
        }

        return true;
    }
}
