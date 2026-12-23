using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Service Level Agreement Measure.
/// Line-for-line port of <c>org.compiere.model.MSLAMeasure</c> (120 Java lines); Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (compile-isolated until integration); the lead
/// relocates it to <c>Compiere\Model\MSLAMeasure.cs</c>.</para>
/// <para><b>Base class</b>: Java extends the generated <c>X_PA_SLA_Measure</c>; the ported generated row
/// <see cref="X_PA_SLA_Measure"/> is the base. The Java generated accessors used by the class become generated
/// properties: <c>setDateTrx(...)</c> → <see cref="X_PA_SLA_Measure.DateTrx"/>,
/// <c>setMeasureActual(...)</c> → <see cref="X_PA_SLA_Measure.MeasureActual"/>, <c>setProcessed(false)</c> →
/// <c>Processed = "N"</c>, <c>setDescription(...)</c> → <see cref="X_PA_SLA_Measure.Description"/>,
/// <c>getPA_SLA_Goal_ID()</c> → <see cref="X_PA_SLA_Measure.PA_SLA_Goal_ID"/>, <c>setAD_Table_ID(...)</c> →
/// <see cref="X_PA_SLA_Measure.AD_Table_ID"/> and <c>get_ID()</c> → <see cref="PO.GetID"/>.</para>
/// <para><b>Ported members</b> (Java line ranges): the standard constructor (41-57), the load constructor (59-68), the
/// parent constructor (70-93), <c>setLink</c> (95-104) and <c>toString</c> (106-118).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> →
/// <see cref="DbDataReader"/>; <c>java.sql.Timestamp</c> → <see cref="DateTime"/>? and
/// <c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>; <c>java.math.BigDecimal</c> →
/// <see cref="decimal"/>?; <c>Env.ZERO</c> → <c>0m</c> (the ported <see cref="Env"/> declares no arithmetic constants);
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>serialVersionUID</c> is omitted (no Java serialization).</para>
/// <para><b>Column-type substitutions</b>: the generated <c>PA_SLA_Goal_ID</c> is getter-only and
/// <c>Record_ID</c> is generated as a <see cref="string"/> (display type 28), while Java's generated setters take an
/// <c>int</c>; both writes therefore use the same <see cref="PO.Set_ValueOfColumn(string?, object?)"/> helper the ported
/// <c>MChat</c> uses for its own getter-only <c>Record_ID</c>, so the Java integer value is stored unchanged and no
/// column is invented.</para>
/// <para><b>Omitted Java members</b>: only <c>serialVersionUID</c>; no member is dropped. The Java
/// <c>setPA_SLA_Goal_ID(0)</c> line in the standard constructor is a comment upstream and is kept as a comment.</para>
/// </remarks>
public class MSLAMeasure : X_PA_SLA_Measure
{
    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_SLA_Measure_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MSLAMeasure(IDictionary<string, object?> ctx, int PA_SLA_Measure_ID, string? trxName)
        : base(ctx, PA_SLA_Measure_ID, trxName)
    {
        if (PA_SLA_Measure_ID == 0)
        {
            //	setPA_SLA_Goal_ID (0);
            DateTrx = DateTime.Now; //	new Timestamp (System.currentTimeMillis())
            MeasureActual = 0m; //	Env.ZERO
            Processed = "N"; //	setProcessed (false)
        }
    } //	MSLAMeasure

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MSLAMeasure(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MSLAMeasure

    /// <summary>Parent Constructor.</summary>
    /// <param name="goal">parent.</param>
    /// <param name="DateTrx">optional date.</param>
    /// <param name="MeasureActual">optional measure.</param>
    /// <param name="Description">optional description.</param>
    public MSLAMeasure(MSLAGoal goal, DateTime? DateTrx, decimal? MeasureActual, string? Description)
        : base(goal.GetCtx(), 0, goal.Get_TrxName())
    {
        SetClientOrg(goal);
        Set_ValueOfColumn(COLUMNNAME_PA_SLA_Goal_ID, goal.PA_SLA_Goal_ID); //	setPA_SLA_Goal_ID (getter-only in the generated base)
        if (DateTrx is not null)
            this.DateTrx = DateTrx;
        else
            this.DateTrx = DateTime.Now; //	new Timestamp (System.currentTimeMillis())
        if (MeasureActual is not null)
            this.MeasureActual = MeasureActual;
        else
            this.MeasureActual = 0m; //	Env.ZERO
        if (Description is not null)
            this.Description = Description;
    } //	MSLAMeasure

    /// <summary>Set Link to Source (Java <c>setLink</c>).</summary>
    /// <param name="AD_Table_ID">table.</param>
    /// <param name="Record_ID">record.</param>
    public void SetLink(int AD_Table_ID, int Record_ID)
    {
        this.AD_Table_ID = AD_Table_ID;
        Set_ValueOfColumn(COLUMNNAME_Record_ID, Record_ID); //	setRecord_ID (generated as a string column)
    } //	setLink

    /// <summary>String Representation (Java <c>toString</c>).</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MSLAMeasure[");
        sb.Append(GetID()).Append("-PA_SLA_Goal_ID=").Append(PA_SLA_Goal_ID)
            .Append(",").Append(DateTrx)
            .Append(",Actual=").Append(MeasureActual)
            .Append("]");
        return sb.ToString();
    } //	toString
} //	MSLAMeasure
