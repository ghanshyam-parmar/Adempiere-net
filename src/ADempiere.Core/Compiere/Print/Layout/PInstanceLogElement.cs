using System.Globalization;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Process-instance log element: prints the <c>AD_PInstance_Log</c> entries of a query as a grid, one row per
/// non-empty log entry and one column each for message, number and date.
/// Port of <c>org.compiere.print.layout.PInstanceLogElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>org.compiere.print.MPrintTableFormat</c> keeps its ported PascalCase members
/// (<see cref="MPrintTableFormat.GetParameter_Font"/>/<see cref="MPrintTableFormat.GetParameter_Color"/>).</item>
/// <item><c>org.compiere.model.MPInstance</c> → <see cref="MPInstance"/> (namespace <c>Compiere.Model.Process</c>);
/// <c>org.compiere.model.MPInstanceLog</c> → <see cref="MPInstanceLog"/> (namespace <c>Compiere.Process</c>);
/// <c>org.adempiere.core.domains.models.X_AD_PInstance_Log</c> → <see cref="X_AD_PInstance_Log"/>.</item>
/// <item><c>BigDecimal.toString()</c> → <c>decimal.ToString(InvariantCulture)</c> (Java is locale-independent, and
/// <c>decimal</c> preserves the stored scale like <c>BigDecimal</c>). <c>Timestamp.toString()</c> → the
/// <c>yyyy-MM-dd HH:mm:ss.f</c> invariant format, which is the shape Java's <c>Timestamp.toString()</c> produces
/// (the same substitution the ported report engine uses).</item>
/// <item><c>Util.isEmpty(msg, true)</c> → the fully qualified
/// <c>global::Compiere.Util.Util.IsEmpty(string?, bool)</c>. The static <c>calculateRowCount(MQuery, Properties)</c>
/// keeps Java's parameter list; its <c>ctx</c> argument is unused in the Java body as well.</item>
/// </list>
/// The grid arithmetic is inherited from <see cref="GridElement"/> unchanged: Java builds the grid with
/// <c>calculateRowCount(query, ctx)</c> rows and 4 columns, calls <c>setData</c> for the columns that have a value
/// (which advances <c>col</c>) and counts a row as effective when <c>col &gt; 0</c>.
/// </remarks>
public class PInstanceLogElement : GridElement
{
    /// <summary>Number of rows effectively added (Java <c>m_effectiveRowCount</c>).</summary>
    private int m_effectiveRowCount;

    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="query">query.</param>
    /// <param name="tFormat">table format.</param>
    public PInstanceLogElement(IDictionary<string, object?> ctx, MQuery query, MPrintTableFormat tFormat)
        : base(CalculateRowCount(query, ctx), 4)
    {
        //
        var adPInstanceId = query.GetAD_PInstance_ID();
        if (adPInstanceId > 0)
        {
            var instance = new MPInstance(ctx, adPInstanceId, null);
            var logs = instance.GetLog();
            for (var r = 0; r < logs.Length; r++)
            {
                var col = 0;
                var msg = logs[r].GetP_Msg();
                if (!global::Compiere.Util.Util.IsEmpty(msg, true))
                {
                    var s = Msg.ParseTranslation(ctx, msg);
                    SetData(r, col++, s, tFormat.GetParameter_Font(), tFormat.GetParameter_Color());
                }

                if (logs[r].GetP_Number() is decimal num)
                {
                    var s = num.ToString(CultureInfo.InvariantCulture);
                    SetData(r, col++, s, tFormat.GetParameter_Font(), tFormat.GetParameter_Color());
                }

                if (logs[r].GetP_Date() is DateTime date)
                {
                    //	Java Timestamp.toString() shape (locale independent).
                    var s = date.ToString("yyyy-MM-dd HH:mm:ss.f", CultureInfo.InvariantCulture);
                    SetData(r, col++, s, tFormat.GetParameter_Font(), tFormat.GetParameter_Color());
                }

                //
                if (col > 0)
                {
                    m_effectiveRowCount++;
                }
            }
        }
    }

    /// <summary>
    /// Gets the number of rows effectively added.
    /// </summary>
    /// <returns>number of rows effectively added.</returns>
    public int GetEffectiveRowCount()
    {
        return m_effectiveRowCount;
    }

    /// <summary>
    /// Counts the process-instance log rows of the query.
    /// </summary>
    /// <param name="query">query.</param>
    /// <param name="ctx">context (unused in the Java body as well).</param>
    /// <returns>row count.</returns>
    private static int CalculateRowCount(MQuery query, IDictionary<string, object?> ctx)
    {
        var adPInstanceId = query.GetAD_PInstance_ID();
        if (adPInstanceId > 0)
        {
            var sql = "SELECT COUNT(*) FROM " + X_AD_PInstance_Log.Table_Name
                                                       + " WHERE " + X_AD_PInstance_Log.COLUMNNAME_AD_PInstance_ID + "=?";
            var no = DB.GetSQLValue(null, sql, adPInstanceId);
            if (no > 0)
            {
                return no;
            }
        }

        return 0;
    }
}
