using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tax rate definition.
/// Port of <c>org.compiere.model.MTax</c>.
/// </summary>
/// <remarks>
/// Java's <c>afterSave</c>/<c>beforeDelete</c> call <c>insert_Accounting</c>/<c>delete_Accounting</c>, which the port's
/// <see cref="PO"/> does not provide yet (gated on <c>MAcctSchema</c>); those two hooks are documented deviations.
/// </remarks>
public class MTax : X_C_Tax
{
    /// <summary>SO/PO type: both.</summary>
    public const string SOPOTYPE_Both = "B";

    /// <summary>SO/PO type: sales only.</summary>
    public const string SOPOTYPE_SalesTaxOnly = "S";

    /// <summary>SO/PO type: purchase only.</summary>
    public const string SOPOTYPE_PurchaseTaxOnly = "P";

    private static readonly CCache<int, MTax> s_cache = new(Table_Name, 5);
    private static readonly CCache<int, MTax[]> s_cacheAll = new(Table_Name, 5);
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MTax));

    private MTax[]? m_childTaxes;
    private MTaxPostal[]? m_postals;

    /// <summary>All active taxes of the current client (cached).</summary>
    public static MTax[] GetAll(IDictionary<string, object?> ctx)
    {
        var adClientId = Env.GetAD_Client_ID(ctx);
        var cached = s_cacheAll.Get(adClientId);
        if (cached is not null)
        {
            return cached;
        }

        var list = new Query(ctx, I_C_Tax.Table_Name, null, null)
            .SetClient_ID()
            .SetOrderBy("C_Country_ID ASC, C_Region_ID ASC, To_Country_ID ASC, "
                        + "To_Region_ID ASC, C_TaxCategory_ID ASC, IsDefault DESC, C_Tax_ID ASC")
            .SetOnlyActiveRecords(true)
            .List<MTax>();

        foreach (var tax in list)
        {
            s_cache.Put(tax.GetID(), tax);
        }

        var retValue = list.ToArray();
        s_cacheAll.Put(adClientId, retValue);
        return retValue;
    }

    /// <summary>Returns the cached tax, loading it when needed.</summary>
    public static MTax Get(IDictionary<string, object?> ctx, int cTaxId)
    {
        var cached = s_cache.Get(cTaxId);
        if (cached is not null)
        {
            return cached;
        }

        var retValue = new MTax(ctx, cTaxId, null);
        if (retValue.GetID() != 0)
        {
            s_cache.Put(cTaxId, retValue);
        }

        return retValue;
    }

    /// <summary>Loads a tax by ID.</summary>
    public MTax(IDictionary<string, object?> ctx, int cTaxId, string? trxName = null)
        : base(ctx, cTaxId, trxName)
    {
        if (cTaxId == 0)
        {
            IsDefault = "N";
            IsDocumentLevel = "Y";
            IsSummary = "N";
            IsTaxExempt = "N";
            Rate = 0m;
            RequiresTaxCertificate = "N";
            SOPOType = SOPOTYPE_Both;
            Set_ValueNoCheck("ValidFrom", TimeUtil.GetDay(1990, 1, 1));
            IsSalesTax = "N";
        }
    }

    /// <summary>Creates a tax from the current reader row.</summary>
    public MTax(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates a tax with a name, rate and category.</summary>
    public MTax(IDictionary<string, object?> ctx, string? name, decimal? rate, int cTaxCategoryId, string? trxName)
        : this(ctx, 0, trxName)
    {
        Name = name;
        Rate = rate ?? 0m;
        Set_ValueNoCheck("C_TaxCategory_ID", cTaxCategoryId);
    }

    /// <summary>The child taxes of a summary tax, or <see langword="null"/>.</summary>
    public MTax[]? GetChildTaxes(bool requery)
    {
        if (IsSummary != "Y")
        {
            return null;
        }

        if (m_childTaxes is not null && !requery)
        {
            return m_childTaxes;
        }

        var whereClause = COLUMNNAME_Parent_Tax_ID + "=?";
        var list = new Query(GetCtx(), I_C_Tax.Table_Name, whereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_Tax_ID")))
            .SetOnlyActiveRecords(true)
            .List<MTax>();

        m_childTaxes = [.. list];
        return m_childTaxes;
    }

    /// <summary>The postal rates of the tax, or <see langword="null"/> when none exist.</summary>
    public MTaxPostal[]? GetPostals(bool requery)
    {
        if (m_postals is not null && !requery)
        {
            return m_postals;
        }

        var whereClause = MTaxPostal.COLUMNNAME_C_Tax_ID + "=?";
        var list = new Query(GetCtx(), I_C_TaxPostal.Table_Name, whereClause, Get_TrxName())
            .SetParameters(Get_ValueAsInt(GetColumnIndex("C_Tax_ID")))
            .SetOnlyActiveRecords(true)
            .SetOrderBy(I_C_TaxPostal.COLUMNNAME_Postal + ", " + I_C_TaxPostal.COLUMNNAME_Postal_To)
            .List<MTaxPostal>();

        if (list.Count > 0)
        {
            m_postals = [.. list];
        }

        return m_postals;
    }

    /// <summary>Whether the tax has postal rates.</summary>
    public bool IsPostal()
    {
        var postals = GetPostals(false);
        return postals is not null && postals.Length > 0;
    }

    /// <summary>Whether the tax rate is zero.</summary>
    public bool IsZeroTax() => (Rate ?? 0m) == 0m;

    /// <inheritdoc />
    public override string ToString()
        => "MTax[" + GetID()
           + ", Name = " + Name
           + ", SO/PO=" + SOPOType
           + ", Rate=" + Rate
           + ", C_TaxCategory_ID=" + Get_ValueAsInt(GetColumnIndex("C_TaxCategory_ID"))
           + ", Summary=" + (IsSummary == "Y")
           + ", Parent=" + Get_ValueAsInt(GetColumnIndex("Parent_Tax_ID"))
           + ", Country=" + Get_ValueAsInt(GetColumnIndex("C_Country_ID")) + "|"
           + Get_ValueAsInt(GetColumnIndex("To_Country_ID"))
           + ", Region=" + Get_ValueAsInt(GetColumnIndex("C_Region_ID")) + "|"
           + Get_ValueAsInt(GetColumnIndex("To_Region_ID"))
           + "]";

    /// <summary>Calculates the tax amount for a base amount.</summary>
    public decimal CalculateTax(decimal? amount, bool taxIncluded, int scale)
    {
        var baseAmount = amount ?? 0m;

        // Null tax.
        if (IsZeroTax())
        {
            return 0m;
        }

        var multiplier = Math.Round((Rate ?? 0m) / 100m, 12, MidpointRounding.AwayFromZero);

        decimal tax;
        if (!taxIncluded) // $100 * 6 / 100 == $6 == $100 * 0.06
        {
            tax = baseAmount * multiplier;
        }
        else // $106 - ($106 / (100+6)/100) == $6 == $106 - ($106/1.06)
        {
            multiplier += 1m;
            var baseValue = Math.Round(baseAmount / multiplier, 12, MidpointRounding.AwayFromZero);
            tax = baseAmount - baseValue;
        }

        var finalTax = Math.Round(tax, scale, MidpointRounding.AwayFromZero);
        Log.Fine("calculateTax " + amount
                 + " (incl=" + taxIncluded + ",mult=" + multiplier + ",scale=" + scale
                 + ") = " + finalTax + " [" + tax + "]");
        return finalTax;
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        // Prevent a tax from being its own parent.
        if (Get_ValueAsInt(GetColumnIndex("Parent_Tax_ID"))
            == Get_ValueAsInt(GetColumnIndex("C_Tax_ID")))
        {
            Set_ValueNoCheck("Parent_Tax_ID", -1);
        }

        if (IsDefault == "Y")
        {
            // Ensure only one default tax per category.
            var whereClause = COLUMNNAME_C_TaxCategory_ID + "=? AND "
                              + COLUMNNAME_C_Tax_ID + "<>? AND IsDefault='Y'";
            var list = new Query(GetCtx(), I_C_Tax.Table_Name, whereClause, Get_TrxName())
                .SetParameters(Get_ValueAsInt(GetColumnIndex("C_TaxCategory_ID")),
                    Get_ValueAsInt(GetColumnIndex("C_Tax_ID")))
                .SetOnlyActiveRecords(true)
                .List<MTax>();

            if (list.Count >= 1)
            {
                Log.SaveError("Error", Msg.ParseTranslation(GetCtx(),
                    "Only one @C_Tax_ID@ per @C_TaxCategory_ID@ can be marked as Default!"));
                return false;
            }
        }

        return true;
    }
}
