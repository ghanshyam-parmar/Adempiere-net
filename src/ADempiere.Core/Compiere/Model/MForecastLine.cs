using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;

namespace Compiere.Model;

/// <summary>
/// Forecast Line Model.
/// Line-for-line port of <c>org.compiere.model.MForecastLine</c> (107 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="System.Data.Common.DbDataReader"/>; <c>java.sql.Timestamp</c> ->
/// <see cref="DateTime"/>?; <c>is_ValueChanged</c> -> <see cref="PO.Is_ValueChanged(string?)"/>;
/// <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Navigation substitutes</b>: Java's <c>getPP_Period()</c> relation accessor does not exist in
/// <see cref="X_M_ForecastLine"/> (only the <c>PP_Period_ID</c> column), so <see cref="IsValid"/> loads the generated
/// <see cref="X_PP_Period"/> row into the <see cref="I_PP_Period"/> interface - the same table and columns Java reads.
/// <c>MWarehouse.get(...)</c> is the ported <see cref="MWarehouse.Get"/> (nullable, Java never expects null),
/// <c>MOrg.get(...)</c> is the ported <see cref="MOrg.Get"/>.</para>
/// <para><b>Null comparison</b>: Java's <c>Timestamp.before/after</c> comparisons are the lifted C# comparisons on
/// nullable <see cref="DateTime"/> values, which are <c>false</c> when either side is null (Java compares only after the
/// <c>PP_Period_ID &gt; 0</c> guard). Java's unused local <c>validFrom</c> (its only read is the NPE-before-null-check
/// of <c>period.getStartDate()</c>) is not reproduced because it has no effect after the guard.</para>
/// </remarks>
public class MForecastLine : X_M_ForecastLine
{
    /// <summary>Parent.</summary>
    private MForecast? m_parent;

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_ForecastLine_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MForecastLine(IDictionary<string, object?> ctx, int M_ForecastLine_ID, string? trxName)
        : base(ctx, M_ForecastLine_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MForecastLine(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        if (newRecord
            || Is_ValueChanged(COLUMNNAME_AD_Org_ID) || Is_ValueChanged(COLUMNNAME_M_Warehouse_ID))
        {
            MWarehouse? wh = MWarehouse.Get(GetCtx(), M_Warehouse_ID);
            if (wh!.AD_Org_ID != AD_Org_ID)
            {
                throw new WarehouseInvalidForOrgException(wh.Name, MOrg.Get(GetCtx(), AD_Org_ID).Name);
            }
        }
        if (newRecord || Is_ValueChanged(COLUMNNAME_DatePromised))
        {
            if (!IsValid(DatePromised))
            {
                throw new AdempiereException("@DatePromised@ @Invalid@");
            }
        }

        return true;
    }

    /// <summary>Is the promised date inside the forecast period?</summary>
    /// <param name="DatePromised">promised date.</param>
    /// <returns>true when valid.</returns>
    public bool IsValid(DateTime? DatePromised)
    {
        var period = new X_PP_Period(GetCtx(), PP_Period_ID, Get_TrxName()); //	getPP_Period ()

        if (period.PP_Period_ID > 0)
        {
            if (DatePromised < period.StartDate)
            {
                return false;
            }
            if (DatePromised > period.EndDate)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Get Parent.</summary>
    /// <returns>parent.</returns>
    public MForecast GetParent()
    {
        m_parent ??= new MForecast(GetCtx(), M_Forecast_ID, Get_TrxName());
        return m_parent;
    }
}
