using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Tax amount accumulated while posting a document.
/// Port of <c>org.compiere.model.DocTax</c>.
/// </summary>
/// <remarks>
/// Upstream bug preserved: the Java constructor receives <c>taxBaseAmt</c> but never assigns it, so
/// <see cref="GetTaxBaseAmt"/> returns <see langword="null"/> (and <see cref="GetDescription"/> would fail) exactly as
/// the Java code does.
/// </remarks>
public sealed class DocTax
{
    /// <summary>Account type: tax due.</summary>
    public const int ACCTTYPE_TaxDue = 0;

    /// <summary>Account type: tax liability.</summary>
    public const int ACCTTYPE_TaxLiability = 1;

    /// <summary>Account type: tax credit.</summary>
    public const int ACCTTYPE_TaxCredit = 2;

    /// <summary>Account type: tax receivables.</summary>
    public const int ACCTTYPE_TaxReceivables = 3;

    /// <summary>Account type: tax expense.</summary>
    public const int ACCTTYPE_TaxExpense = 4;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(DocTax));

    private readonly int m_C_Tax_ID;
    private readonly decimal? m_amount;
    private readonly decimal? m_rate;
    private readonly string? m_name;
    private decimal? m_taxBaseAmt = null; // Java initialises it to null and the constructor never assigns it
    private decimal m_includedTax;
    private readonly bool m_salesTax;

    /// <summary>Creates the tax accumulator.</summary>
    public DocTax(int cTaxId, string? name, decimal? rate, decimal? taxBaseAmt, decimal? amount, bool salesTax)
    {
        m_C_Tax_ID = cTaxId;
        m_name = name;
        m_rate = rate;
        m_amount = amount;
        m_salesTax = salesTax;
    }

    /// <summary>The tax account of the given type for a schema, or <see langword="null"/>.</summary>
    public MAccount? GetAccount(int acctType, MAcctSchema acctSchema)
    {
        if (acctType < 0 || acctType > 4)
        {
            return null;
        }

        //
        const string Sql = "SELECT T_Due_Acct, T_Liability_Acct, T_Credit_Acct, T_Receivables_Acct, T_Expense_Acct "
                           + "FROM C_Tax_Acct WHERE C_Tax_ID=? AND C_AcctSchema_ID=?";
        var validCombinationId = 0;
        try
        {
            using var statement = DB.PrepareStatement(Sql,
                [m_C_Tax_ID, acctSchema.Get_ValueAsInt(acctSchema.GetColumnIndex("C_AcctSchema_ID"))],
                acctSchema.Get_TrxName());
            using var reader = statement.ExecuteReader();
            if (reader.Read())
            {
                validCombinationId = reader.GetInt32(acctType); // 0..4
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, Sql, e);
        }

        if (validCombinationId == 0)
        {
            return null;
        }

        return MAccount.GetValidCombination(acctSchema.GetCtx(), validCombinationId, acctSchema.Get_TrxName());
    }

    /// <summary>The tax amount.</summary>
    public decimal? GetAmount() => m_amount;

    /// <summary>The tax base amount (always <see langword="null"/>: upstream bug preserved).</summary>
    public decimal? GetTaxBaseAmt() => m_taxBaseAmt;

    /// <summary>The tax rate.</summary>
    public decimal? GetRate() => m_rate;

    /// <summary>The tax name.</summary>
    public string? GetName() => m_name;

    /// <summary>The tax id.</summary>
    public int GetC_Tax_ID() => m_C_Tax_ID;

    /// <summary>The description (name + base amount).</summary>
    public string GetDescription() => m_name + " " + m_taxBaseAmt;

    /// <summary>Adds an included-tax amount.</summary>
    public void AddIncludedTax(decimal amt) => m_includedTax += amt;

    /// <summary>The included-tax amount.</summary>
    public decimal GetIncludedTax() => m_includedTax;

    /// <summary>The difference between the tax amount and the included tax.</summary>
    public decimal? GetIncludedTaxDifference() => m_amount - m_includedTax;

    /// <summary>Whether the included tax differs from the tax amount.</summary>
    public bool IsIncludedTaxDifference() => GetIncludedTaxDifference() != 0m;

    /// <summary>The AP tax account type.</summary>
    public int GetAPTaxType() => IsSalesTax() ? ACCTTYPE_TaxExpense : ACCTTYPE_TaxCredit;

    /// <summary>Whether this is a sales tax.</summary>
    public bool IsSalesTax() => m_salesTax;

    /// <inheritdoc />
    public override string ToString() => "Tax=(" + m_name + " Amt=" + m_amount + ")";
}
