using System.Globalization;
using Compiere.Model;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// SLA Delivery Accuracy.
/// How accurate is the promise date?
/// <para>
/// The measure are the average days between promise date (PO/SO) and delivery date
/// (Material receipt/shipment). It is positive if before, negative if later.
/// The lower the number, the better.
/// </para>
/// Port of <c>org.compiere.sla.DeliveryAccuracy</c> (154 Java lines); Java package <c>org.compiere.sla</c> →
/// C# namespace <see cref="Compiere.Process"/> (the port's SLA batch places the criteria strategy and its two
/// process callers in the process folder/namespace, as <see cref="SLACriteria"/> documents).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>, the folder workers stage classes in before
/// integration; it is relocated to the folder that matches this namespace when the staged classes are integrated, and
/// the staging folder is excluded from compilation until then.</para>
/// <para><b>Dependencies</b> (all now ported): the abstract base <see cref="SLACriteria"/>
/// (<c>Compiere\Process\SLACriteria.cs</c>), <see cref="MSLAGoal"/> (<c>Compiere\Model\MSLAGoal.cs</c>) and
/// <see cref="MSLAMeasure"/> (<c>Compiere\Model\MSLAMeasure.cs</c>). This is why the two methods are <c>override</c>s of
/// the base class' abstract <c>createMeasures(MSLAGoal)</c> / <c>calculateMeasure(MSLAGoal)</c>.</para>
/// <para><b>Line-for-line mapping</b>: the same SQL text (the PostgreSQL <c>date - date</c> measure and the
/// <c>NOT EXISTS</c> guard), the same <c>M_InOut</c>/<c>C_Order</c> loop, the same <c>MSLAMeasure</c> creation and source
/// link, and the same average calculation with the same 2-digit HALF_UP rounding and the same goal-expiry update.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.math.BigDecimal</c> → <see cref="decimal"/> and
/// <c>BigDecimal.divide(..., 2, RoundingMode.HALF_UP)</c> → <see cref="decimal"/> division followed by
/// <see cref="Math.Round(decimal, int, MidpointRounding)"/> with <see cref="MidpointRounding.AwayFromZero"/> (HALF_UP);
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/>
/// declares no arithmetic constants — the same substitution <c>MSLAGoal</c>/<c>MSLAMeasure</c> make).</para>
/// <para><b>Substitutions and gaps</b>:</para>
/// <list type="bullet">
/// <item><c>DB.prepareStatement(sql, null)</c> → <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>
/// with the two positional parameters bound in Java's order and a null transaction name; <c>executeQuery()</c>/
/// <c>rs.next()</c> → <see cref="SqlStatement.ExecuteReader"/> / <see cref="System.Data.Common.DbDataReader.Read"/>;
/// the Java <c>finally { DB.close(rs, pstmt); }</c> is the <c>using</c> declaration pair. JDBC's 1-based ordinals become
/// 0-based <see cref="System.Data.Common.DbDataReader.GetInt32(int)"/>/<see cref="System.Data.Common.DbDataReader.GetDecimal(int)"/>/
/// <see cref="System.Data.Common.DbDataReader.GetDateTime(int)"/>/<see cref="System.Data.Common.DbDataReader.GetString(int)"/>
/// calls, with <see cref="System.Data.Common.DbDataReader.IsDBNull(int)"/> guarding the nullable columns (JDBC returns
/// <see langword="null"/> there).</item>
/// <item><c>rs.getString(5) + ": " + rs.getTimestamp(4)</c>: Java's <c>String</c> concatenation renders a SQL NULL as
/// the text <c>null</c> and the timestamp through <c>java.sql.Timestamp.toString()</c>. The port keeps the text
/// <c>null</c> explicitly (C# concatenates <see langword="null"/> as the empty string) and renders the timestamp with
/// <see cref="ToJavaTimestampString"/> — the <c>yyyy-MM-dd HH:mm:ss.fffffffff</c> shape with trailing fractional zeros
/// removed that <c>GenerateModelJPA.ToJavaTimestampString</c> already reproduces for this port.</item>
/// <item><c>measure.isActive()</c>/<c>measure.isProcessed()</c>/<c>goal.setProcessed(true)</c>: the generated
/// <c>IsActive</c>/<c>Processed</c> columns are <c>"Y"</c>/<c>"N"</c> strings in the port (house Y/N rule), so they are
/// written as <c>IsActive != "Y"</c>, <c>Processed != "Y"</c> and <c>Processed = "Y"</c> — the same mapping
/// <c>SLACriteria</c>/<c>MSLAGoal</c>/<c>MSLAMeasure</c> use.</item>
/// <item><c>goal.getC_BPartner_ID()</c>/<c>goal.getPA_SLA_Goal_ID()</c>/<c>goal.getAllMeasures()</c>/
/// <c>goal.isDateValid(date)</c>, <c>goal.getValidFrom()</c>/<c>getValidTo()</c> → the ported
/// <see cref="MSLAGoal"/> properties and <see cref="MSLAGoal.GetAllMeasures"/> /
/// <see cref="MSLAGoal.IsDateValid(DateTime?)"/>; <c>measure.getDateTrx()</c>/<c>getMeasureActual()</c> →
/// <see cref="MSLAMeasure.DateTrx"/>/<see cref="MSLAMeasure.MeasureActual"/>; <c>measure.setLink(...)</c> →
/// <see cref="MSLAMeasure.SetLink(int, int)"/>; <c>measure.save()</c>/<c>saveEx()</c> →
/// <see cref="PO.Save()"/>/<see cref="PO.SaveEx()"/>. <c>MInOut.Table_ID</c> is the constant inherited from the
/// generated <c>X_M_InOut</c> row.</item>
/// <item>Java's <c>before</c>/<c>after</c> calls become the lifted nullable comparisons <c>DateTrx &lt; ValidFrom</c> and
/// <c>DateTrx &gt; ValidTo</c> guarded by the same null checks (no nullable <c>.Value</c> access, as in
/// <c>MSLAGoal.IsDateValid</c>). If a measure row had a NULL <c>DateTrx</c>, Java would throw a
/// <c>NullPointerException</c> while the lifted comparison is simply false; the source column is not nullable, so the
/// difference only materialises on corrupt data.</item>
/// <item><c>total.add(measure.getMeasureActual())</c>: a NULL <c>MeasureActual</c> would throw in Java; the port adds
/// <c>0m</c> for a null value (<c>?? 0m</c>, because the house rules forbid nullable <c>.Value</c> access). The column is
/// not nullable in the schema; this only differs on corrupt data.</item>
/// <item>The Java field <c>protected CLogger log = CLogger.getCLogger(getClass())</c> is initialised in the constructor
/// with <see cref="object.GetType"/> so the logger carries the runtime class name exactly like <c>getClass()</c>
/// (a field initializer cannot use <c>GetType()</c>).</item>
/// <item>Java's <c>throws Exception</c> declarations have no C# counterpart (no checked exceptions).</item>
/// </list>
/// </remarks>
public class DeliveryAccuracy : SLACriteria
{
    /// <summary>
    /// DeliveryAccuracy.
    /// </summary>
    public DeliveryAccuracy()
    {
        log = CLogger.GetCLogger(GetType());
    }	//	DeliveryAccuracy

    /// <summary>Logger (Java's <c>protected CLogger log = CLogger.getCLogger(getClass())</c>).</summary>
    protected CLogger log;

    /// <summary>
    /// Create new Measures for the Goal.
    /// </summary>
    /// <param name="goal">the goal.</param>
    /// <returns>number created.</returns>
    public override int CreateMeasures(MSLAGoal goal)
    {
        var sql = "SELECT M_InOut_ID, io.MovementDate-o.DatePromised,"	//	1..2
                  + " io.MovementDate, o.DatePromised, o.DocumentNo "
                  + "FROM M_InOut io"
                  + " INNER JOIN C_Order o ON (io.C_Order_ID=o.C_Order_ID) "
                  + "WHERE io.C_BPartner_ID=?"
                  + " AND NOT EXISTS "
                  + "(SELECT * FROM PA_SLA_Measure m "
                  + "WHERE m.PA_SLA_Goal_ID=?"
                  + " AND m.AD_Table_ID=" + MInOut.Table_ID
                  + " AND m.Record_ID=io.M_InOut_ID)";
        var counter = 0;
        try
        {
            using var pstmt = DB.PrepareStatement(sql,
                new object?[] { goal.C_BPartner_ID, goal.PA_SLA_Goal_ID }, null);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                var M_InOut_ID = rs.GetInt32(0);
                decimal? MeasureActual = rs.IsDBNull(1) ? null : rs.GetDecimal(1);
                DateTime? MovementDate = rs.IsDBNull(2) ? null : rs.GetDateTime(2);
                var Description = (rs.IsDBNull(4) ? "null" : rs.GetString(4)) + ": "
                                  + (rs.IsDBNull(3) ? "null" : ToJavaTimestampString(rs.GetDateTime(3)));
                if (goal.IsDateValid(MovementDate))
                {
                    var measure = new MSLAMeasure(goal, MovementDate, MeasureActual, Description);
                    measure.SetLink(MInOut.Table_ID, M_InOut_ID);
                    if (measure.Save())
                    {
                        counter++;
                    }
                }
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "createMeasures", e);
        }
        // Java's finally calls DB.close(rs, pstmt); the using declarations above dispose both.

        return counter;
    }	//	createMeasures

    /// <summary>
    /// Calculate Goal Actual from unprocessed Measures.
    /// </summary>
    /// <param name="goal">the goal.</param>
    /// <returns>goal actual measure.</returns>
    public override decimal CalculateMeasure(MSLAGoal goal)
    {
        //	Average
        var retValue = 0m; //	Env.ZERO
        var total = 0m; //	Env.ZERO
        var count = 0;
        //
        var measures = goal.GetAllMeasures();
        for (var i = 0; i < measures.Length; i++)
        {
            var measure = measures[i];
            if (measure.IsActive != "Y"
                || (goal.ValidFrom is not null && measure.DateTrx < goal.ValidFrom)
                || (goal.ValidTo is not null && measure.DateTrx > goal.ValidTo))
            {
                continue;
            }
            //
            total += measure.MeasureActual ?? 0m;
            count++;
            //
            if (measure.Processed != "Y")
            {
                measure.Processed = "Y"; //	setProcessed (true)
                measure.SaveEx();
            }
        }

        //	Goal Expired
        if (goal.ValidTo is not null
            && goal.ValidTo > DateTime.Now) //	goal.getValidTo().after (new Timestamp (System.currentTimeMillis()))
        {
            goal.Processed = "Y"; //	setProcessed (true)
        }

        //	Calculate with 2 digits precision
        if (count != 0)
        {
            retValue = Math.Round(total / count, 2, MidpointRounding.AwayFromZero);
        }
        return retValue;
    }	//	calculateMeasure

    /// <summary>
    /// Reproduces <c>java.sql.Timestamp.toString()</c>: <c>yyyy-MM-dd HH:mm:ss.fffffffff</c> with trailing zero digits
    /// of the nanosecond fraction removed (at least one digit is always written).
    /// </summary>
    /// <remarks>
    /// Same algorithm as <c>GenerateModelJPA.ToJavaTimestampString</c>: the value has millisecond resolution, so the
    /// sub-millisecond ticks are dropped and the fraction is the millisecond part rendered as nine digits with the
    /// trailing zeros removed.
    /// </remarks>
    /// <param name="value">Timestamp value.</param>
    /// <returns>The Java timestamp text.</returns>
    private static string ToJavaTimestampString(DateTime value)
    {
        var millis = (int)(value.Ticks % TimeSpan.TicksPerSecond / TimeSpan.TicksPerMillisecond);
        var nanos = millis * 1_000_000;
        var fraction = nanos.ToString("D9", CultureInfo.InvariantCulture).TrimEnd('0');
        return value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
               + "." + (fraction.Length == 0 ? "0" : fraction);
    }
}	//	DeliveryAccuracy
