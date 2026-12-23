using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Chart Model.
/// Port of <c>org.compiere.model.MChart</c> (423 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.util.HashMap&lt;String,MQuery&gt;</c> -&gt;
/// <see cref="Dictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="MQuery"/>.</para>
/// <para><b>Absent dependency — <c>MChartDatasource</c>:</b> the model class does not exist in the port, so
/// <see cref="GetDatasources"/> loads the <c>AD_ChartDatasource</c> rows through <see cref="Query"/> as the generated
/// <see cref="X_AD_ChartDatasource"/> (same table, same <c>AD_Chart_ID</c> filter and active filter as Java's
/// <c>MChart.getDatasources</c>). Java's per-row <c>MChartDatasource.addData(this)</c> call therefore has no counterpart
/// and is not invented; <see cref="LoadData"/> keeps Java's query-map reset and reports the gap for every datasource
/// row it reaches.</para>
/// <para><b>Omitted members (each depends on the absent third-party JFreeChart/Java2D stack):</b></para>
/// <list type="bullet">
/// <item><c>dataset</c> field, <c>getDataset()</c>, <c>getCategoryDataset()</c>, <c>getXYDataset()</c> and
/// <c>getPieDataset()</c>: their types are <c>org.jfree.data.*</c> dataset interfaces
/// (<c>Dataset</c>, <c>CategoryDataset</c>, <c>IntervalXYDataset</c>, <c>PieDataset</c>).</item>
/// <item><c>createChart()</c>, the thirteen private <c>create*Chart</c> builders and <c>setupCategoryChart()</c>:
/// they return/consume <c>org.jfree.chart.JFreeChart</c>, use <c>org.jfree.chart.*</c> and <c>java.awt.Color</c>.
/// The charting library is a Java-only dependency with no port, and <c>java.awt</c> is excluded by the house rules, so
/// no rendering substitute is fabricated. Consequently the <c>CHARTTYPE_*</c>/<c>CHARTORIENTATION_*</c> reference-list
/// constants (which only those builders compare) are not declared either.</item>
/// </list>
/// <para><b>Callers that can now be rebased:</b> the <c>AD_Chart</c>/<c>AD_ChartDatasource</c> tables previously had no
/// ported model at all (only the generated <see cref="X_AD_Chart"/> row), so chart records could not be loaded; they can
/// now be read through this class. Data population still requires a ported <c>MChartDatasource</c> and a chart renderer.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MChart : X_AD_Chart
{
    /// <summary>Logger (Java's inherited <c>log</c> is not used by this class; kept for the gap report).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MChart));

    /// <summary>Window number.</summary>
    private int windowNo;

    /// <summary>Queries (Java's <c>HashMap&lt;String,MQuery&gt;</c>).</summary>
    private Dictionary<string, MQuery>? queries;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Chart_ID">chart id.</param>
    /// <param name="trxName">transaction.</param>
    public MChart(IDictionary<string, object?> ctx, int AD_Chart_ID, string? trxName)
        : base(ctx, AD_Chart_ID, trxName)
    {
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MChart(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Load the data (Java's <c>loadData</c>).
    /// </summary>
    /// <remarks>
    /// Java creates the query map and then calls <c>MChartDatasource.addData(this)</c> for every datasource row. That
    /// model class is absent, so only the map reset is performed; each datasource row is reported because the ported
    /// class cannot fill the query map (no data is invented in place of <c>addData</c> — see the type remarks).
    /// </remarks>
    public void LoadData()
    {
        queries = [];
        foreach (var datasource in GetDatasources())
        {
            Log.Warning("Chart data not loaded - MChartDatasource.addData is not ported: AD_ChartDatasource_ID="
                        + datasource.AD_ChartDatasource_ID);
        }
    }

    /// <summary>
    /// Get the datasources of this chart (Java's private <c>getDatasources</c>).
    /// </summary>
    /// <returns>the datasource rows.</returns>
    /// <remarks>Java returns <c>List&lt;MChartDatasource&gt;</c>; the absent model is replaced by the generated
    /// <see cref="X_AD_ChartDatasource"/> record (same table, columns, active filter and ordering as Java).</remarks>
    private List<X_AD_ChartDatasource> GetDatasources()
    {
        return new Query(GetCtx(), X_AD_ChartDatasource.Table_Name, COLUMNNAME_AD_Chart_ID + "=?", null)
            .SetParameters(AD_Chart_ID)
            .SetOnlyActiveRecords(true)
            .List<X_AD_ChartDatasource>();
    }

    /// <summary>
    /// Get the queries.
    /// </summary>
    /// <returns>the queries, or <see langword="null"/> before <see cref="LoadData"/>.</returns>
    public Dictionary<string, MQuery>? GetQueries() => queries;

    /// <summary>
    /// Set the window number.
    /// </summary>
    /// <param name="windowNo">window number.</param>
    public void SetWindowNo(int windowNo) => this.windowNo = windowNo;

    /// <summary>
    /// Get the window number.
    /// </summary>
    /// <returns>window number.</returns>
    public int GetWindowNo() => windowNo;

    /// <summary>
    /// Get a query by key.
    /// </summary>
    /// <param name="key">key.</param>
    /// <returns>the query, or <see langword="null"/> when the key is unknown.</returns>
    /// <remarks>Java dereferences <c>queries</c> unconditionally (a <c>NullPointerException</c> before
    /// <c>loadData()</c>); the port keeps that behaviour with the null-forgiving operator instead of hiding it.</remarks>
    public MQuery? GetQuery(string key)
    {
        if (queries!.ContainsKey(key))
        {
            return queries[key];
        }

        return null;
    }
}
