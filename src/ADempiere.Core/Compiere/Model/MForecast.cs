using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Forecast Model.
/// Line-for-line port of <c>org.compiere.model.MForecast</c> (96 Java lines); Java package
/// <c>org.compiere.model</c> -> C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Java -> C# substitutions</b> (house rules): <c>java.util.Properties</c> ->
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -> <see cref="System.Data.Common.DbDataReader"/>; <c>java.util.List</c> ->
/// <see cref="List{T}"/>; <c>StringBuilder</c> stays <see cref="StringBuilder"/>; <c>get_ID()</c> ->
/// <see cref="PO.GetID"/>; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Generated-base substitutions</b>: the Java <c>IsActive</c> column is a <c>Y</c>/<c>N</c> string in the port
/// (house rule), so <c>get_ValueOld(COLUMNNAME_IsActive)</c> is normalized back to the Java <c>Boolean</c> before it is
/// passed to <see cref="GetLines"/>; the query parameter for <c>IsActive</c> is written as <c>"Y"</c>/<c>"N"</c>
/// instead of the JDBC boolean that Java binds. <c>Query.setClient_ID</c> is <see cref="Query.SetClient_ID"/>,
/// <c>list()</c> is <see cref="Query.List{T}()"/> and <c>line.setIsActive(...)</c> is the generated property.</para>
/// </remarks>
public class MForecast : X_M_Forecast
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="M_Forecast_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MForecast(IDictionary<string, object?> ctx, int M_Forecast_ID, string? trxName)
        : base(ctx, M_Forecast_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MForecast(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <inheritdoc />
    protected override bool BeforeSave(bool newRecord)
    {
        object? isActiveOld = Get_ValueOld(COLUMNNAME_IsActive); //	(Boolean) get_ValueOld (COLUMNNAME_IsActive)

        if (isActiveOld is not null && Is_ValueChanged(COLUMNNAME_IsActive))
        {
            bool isActiveOldValue = isActiveOld is bool flag
                ? flag
                : string.Equals(isActiveOld.ToString(), "Y", StringComparison.OrdinalIgnoreCase);
            foreach (var line in GetLines(isActiveOldValue))
            {
                line.IsActive = IsActive; //	line.setIsActive (isActive ())
                line.SaveEx();
            }
        }
        return true;
    }

    /// <inheritdoc />
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (!success || newRecord)
        {
            return success;
        }

        return true;
    }

    /// <summary>Get the forecast lines with the given active state.</summary>
    /// <param name="isActive">the Java boolean that is bound to <c>IsActive</c>.</param>
    /// <returns>lines.</returns>
    public List<MForecastLine> GetLines(bool isActive)
    {
        var whereClause = new StringBuilder();
        whereClause.Append(COLUMNNAME_M_Forecast_ID).Append("=? AND ");
        whereClause.Append(COLUMNNAME_IsActive).Append("=?");

        return new Query(GetCtx(), MForecastLine.Table_Name, whereClause.ToString(), Get_TrxName())
            .SetClient_ID()
            .SetParameters(GetID(), isActive ? "Y" : "N")
            .List<MForecastLine>();
    }
}
