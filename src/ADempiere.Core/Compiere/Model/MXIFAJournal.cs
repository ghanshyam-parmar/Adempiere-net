using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Import Fixed Asset Journal.
/// Line-for-line port of <c>org.compiere.model.MXIFAJournal</c> (87 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="System.Data.Common.DbDataReader"/>; <c>java.math.BigDecimal</c> ->
/// <see cref="decimal"/>?; <c>serialVersionUID</c> is omitted (no Java serialization; this class declares none
/// anyway).</para>
/// <para><b>Env.ZERO</b>: <c>org.compiere.util.Env.ZERO</c> is not a member of the ported <see cref="Compiere.Util.Env"/>,
/// so the zero constant is <see cref="decimal.Zero"/> (same value).</para>
/// <para><b>Re-declared generated setter/getter</b>: Java re-declares <c>setC_ConversionType_ID</c> (writes
/// <c>null</c> for id 0 instead of <c>0</c>) and <c>getC_ConversionType_ID</c>; both are kept as methods on the model so
/// the Java API is preserved next to the generated <see cref="X_I_FAJournal.C_ConversionType_ID"/> property.</para>
/// </remarks>
public class MXIFAJournal : X_I_FAJournal
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="I_FAJournal_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MXIFAJournal(IDictionary<string, object?> ctx, int I_FAJournal_ID, string? trxName)
        : base(ctx, I_FAJournal_ID, trxName)
    {
        // if (I_FAJournal_ID == 0)
        // {
        //	setIsDepreciated (false);
        //	setIsFullyDepreciated (false);
        //	setValue (null);
        //	setName (null);
        //	setIsInPosession (false);
        //	setIsOwned (false);
        //	setA_Asset_Group_ID (0);
        //	setIsDisposed (false);
        //	setM_AttributeSetInstance_ID(0);
        // }
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MXIFAJournal(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>The accounting debit amount (Java <c>getExpenseDr</c>).</summary>
    /// <returns>amount.</returns>
    public decimal? GetExpenseDr()
    {
        decimal? bd = AmtAcctDr; //	getAmtAcctDr ()
        return bd;
    }

    /// <summary>The accounting credit amount (Java <c>getExpenseCr</c>).</summary>
    /// <returns>amount.</returns>
    public decimal? GetExpenseCr()
    {
        decimal? bd = AmtAcctCr; //	getAmtAcctCr ()
        return bd;
    }

    /// <summary>Debit minus credit (Java <c>getAmtAcctTotal</c>).</summary>
    /// <returns>total; zero when one side is null.</returns>
    public decimal? GetAmtAcctTotal()
    {
        decimal? dr = AmtAcctDr;
        decimal? cr = AmtAcctCr;
        decimal? bd = dr - cr;
        if (bd is null)
        {
            return decimal.Zero; //	Env.ZERO
        }
        return bd;
    }

    /// <summary>Set Currency Type (Java <c>setC_ConversionType_ID</c>).</summary>
    /// <param name="cConversionTypeId">currency conversion rate type.</param>
    public void SetC_ConversionType_ID(int cConversionTypeId)
    {
        if (cConversionTypeId == 0)
        {
            Set_Value(COLUMNNAME_C_ConversionType_ID, null);
        }
        else
        {
            Set_Value(COLUMNNAME_C_ConversionType_ID, cConversionTypeId);
        }
    }

    /// <summary>Get Currency Type (Java <c>getC_ConversionType_ID</c>).</summary>
    /// <returns>currency conversion rate type.</returns>
    public int GetC_ConversionType_ID()
    {
        return Get_ValueAsInt(GetColumnIndex(COLUMNNAME_C_ConversionType_ID));
    }
}
