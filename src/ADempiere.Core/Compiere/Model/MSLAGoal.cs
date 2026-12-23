using System.Data.Common;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Service Level Agreement Goals.
/// Line-for-line port of <c>org.compiere.model.MSLAGoal</c> (152 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (compile-isolated until integration); the lead
/// relocates it to <c>Compiere\Model\MSLAGoal.cs</c>.</para>
/// <para><b>Base class</b>: Java extends the generated <c>X_PA_SLA_Goal</c>; the ported generated row
/// <see cref="X_PA_SLA_Goal"/> is the base. The Java generated getters/setters used by the class become generated
/// properties: <c>getValidFrom()</c>/<c>getValidTo()</c> → <see cref="X_PA_SLA_Goal.ValidFrom"/>/
/// <see cref="X_PA_SLA_Goal.ValidTo"/>, <c>setMeasureActual(...)</c> → <see cref="X_PA_SLA_Goal.MeasureActual"/>,
/// <c>setMeasureTarget(...)</c> → <see cref="X_PA_SLA_Goal.MeasureTarget"/>, <c>setProcessed(false)</c> →
/// <c>Processed = "N"</c> (the generated column is the <c>"Y"</c>/<c>"N"</c> string, per the house Y/N rule) and
/// <c>getPA_SLA_Goal_ID()</c> → <see cref="X_PA_SLA_Goal.PA_SLA_Goal_ID"/>.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor (44-59), the load constructor (61-70),
/// <c>getAllMeasures</c> (72-82), <c>getNewMeasures</c> (84-95), <c>getMeasures</c> (97-134) and <c>isDateValid</c>
/// (136-150).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.util.ArrayList</c> → <see cref="List{T}"/> (<c>list.toArray(...)</c> →
/// <see cref="List{T}.CopyTo(T[])"/>); <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? and
/// <c>Timestamp.before/after</c> → the lifted comparison operators (no nullable <c>.Value</c> access);
/// <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no arithmetic constants);
/// <c>DB.prepareStatement</c>/<c>setInt</c>/<c>executeQuery</c> →
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/> with a positional parameter and
/// <see cref="SqlStatement.ExecuteReader"/> (the explicit <c>close</c> calls — including Java's second, empty cleanup
/// block — become disposal by the <c>using</c> declarations); <c>log.log(Level.SEVERE, ...)</c> → the private static
/// <see cref="CLogger"/> (the ported <see cref="PO"/> has no instance logger); <c>serialVersionUID</c> is omitted (no Java
/// serialization).</para>
/// <para><b>Omitted Java members</b>: only <c>serialVersionUID</c>; no member is dropped.</para>
/// </remarks>
public class MSLAGoal : X_PA_SLA_Goal
{
    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MSLAGoal));

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_SLA_Goal_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MSLAGoal(IDictionary<string, object?> ctx, int PA_SLA_Goal_ID, string? trxName)
        : base(ctx, PA_SLA_Goal_ID, trxName)
    {
        if (PA_SLA_Goal_ID == 0)
        {
            MeasureActual = 0m; //	Env.ZERO
            MeasureTarget = 0m; //	Env.ZERO
            Processed = "N"; //	setProcessed (false)
        }
    } //	MSLAGoal

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MSLAGoal(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MSLAGoal

    /// <summary>Get All Measures (Java <c>getAllMeasures</c>).</summary>
    /// <returns>array of measures.</returns>
    public MSLAMeasure[] GetAllMeasures()
    {
        var sql = "SELECT * FROM PA_SLA_Measure "
                  + "WHERE PA_SLA_Goal_ID=? "
                  + "ORDER BY DateTrx";
        return GetMeasures(sql);
    } //	getAllMeasures

    /// <summary>Get New Measures only (Java <c>getNewMeasures</c>).</summary>
    /// <returns>array of unprocessed measures.</returns>
    public MSLAMeasure[] GetNewMeasures()
    {
        var sql = "SELECT * FROM PA_SLA_Measure "
                  + "WHERE PA_SLA_Goal_ID=?"
                  + " AND Processed='N' "
                  + "ORDER BY DateTrx";
        return GetMeasures(sql);
    } //	getNewMeasures

    /// <summary>Get Measures (Java <c>getMeasures</c>).</summary>
    /// <param name="sql">sql.</param>
    /// <returns>array of measures.</returns>
    private MSLAMeasure[] GetMeasures(string sql)
    {
        var list = new List<MSLAMeasure>();
        try
        {
            using var pstmt = DB.PrepareStatement(sql, new object?[] { PA_SLA_Goal_ID }, Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
                list.Add(new MSLAMeasure(GetCtx(), rs, Get_TrxName()));
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, sql, e);
        }
        //	Java's second try/close block only re-closes the (already closed) statement and is a no-op; the using
        //	declarations above dispose both resources, so it is not emitted (no behaviour change).
        var retValue = new MSLAMeasure[list.Count];
        list.CopyTo(retValue);
        return retValue;
    } //	getMeasures

    /// <summary>Is the Date in the Valid Range (Java <c>isDateValid</c>).</summary>
    /// <param name="date">date.</param>
    /// <returns><see langword="true"/> if valid.</returns>
    public bool IsDateValid(DateTime? date)
    {
        if (date is null)
            return false;
        if (ValidFrom is not null && date < ValidFrom) //	Java: date.before (getValidFrom())
            return false;
        if (ValidTo is not null && date > ValidTo) //	Java: date.after (getValidTo())
            return false;
        return true;
    } //	isDateValid
} //	MSLAGoal
