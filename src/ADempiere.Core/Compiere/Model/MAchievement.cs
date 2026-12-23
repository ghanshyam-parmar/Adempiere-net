using System.Data.Common;
using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Performance Achievement.
/// Line-for-line port of <c>org.compiere.model.MAchievement</c> (159 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere.Model.Staging</c> (compile-isolated staging folder); the lead relocates
/// the file at integration.</para>
/// <para><b>Type substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> → <see cref="decimal"/>?;
/// <c>java.sql.Timestamp</c> → <see cref="DateTime"/>?; <c>StringBuffer</c> → <see cref="StringBuilder"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/> (via <see cref="Query"/>).</para>
/// <para><b>Generated-base substitutions:</b> Java's interface constant <c>I_PA_Achievement.Table_Name</c> is the
/// generated <see cref="X_PA_Achievement.Table_Name"/> constant; <c>isAchieved()</c> is the <c>IsAchieved == "Y"</c>
/// flag comparison; <c>Env.ONE</c> is <c>1m</c> (the ported <c>Env</c> declares no arithmetic constants);
/// <c>new Timestamp(System.currentTimeMillis())</c> is <see cref="DateTime.Now"/>. Java's
/// <c>list.toArray(new MAchievement[list.size()])</c> is <see cref="List{T}.ToArray"/>, which has the same result.</para>
/// <para><b>Compiled dependencies:</b> <see cref="MMeasure"/> (<c>get</c>/<c>updateGoals</c>), <see cref="Query"/> and
/// <see cref="X_PA_Achievement"/> are ported. The generated <c>X_PA_Achievement</c> constructor
/// <c>(ctx, DbDataReader, trxName)</c> that <c>Query.List&lt;MAchievement&gt;()</c> requires is declared below.</para>
/// <para><b>Omitted Java members:</b> <c>serialVersionUID</c> (no Java serialization) and the private static
/// <c>s_log</c> logger, which Java declares but never uses (no-unused-members rule). No other member is omitted.</para>
/// <para><b>Rebase note:</b> this real class replaces the <c>MAchievement</c> substitutions documented in
/// <see cref="MMeasure"/> (<c>GetAchievements</c>) and in <c>Adempiere.Apps.Graph.GraphColumn</c>; those files
/// were not edited by this port and can be rebased onto it without changing persisted columns.</para>
/// </remarks>
public class MAchievement : X_PA_Achievement
{
    /// <summary>Get achieved Achievements Of Measure.</summary>
    /// <param name="measure">Measure.</param>
    /// <returns>array of Achievements.</returns>
    public static MAchievement[] Get(MMeasure measure)
    {
        return GetOfMeasure(measure.GetCtx(), measure.PA_Measure_ID);
    }

    /// <summary>Get achieved Achievements Of Measure.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_Measure_ID">measure id.</param>
    /// <returns>array of Achievements.</returns>
    public static MAchievement[] GetOfMeasure(IDictionary<string, object?> ctx, int PA_Measure_ID)
    {
        const string whereClause = "PA_Measure_ID=? AND IsAchieved='Y'";
        var list = new Query(ctx, X_PA_Achievement.Table_Name, whereClause, null)
            .SetParameters(PA_Measure_ID)
            .SetOrderBy("SeqNo, DateDoc")
            .List<MAchievement>();

        return list.ToArray();
    }

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="PA_Achievement_ID">id.</param>
    /// <param name="trxName">trx.</param>
    public MAchievement(IDictionary<string, object?> ctx, int PA_Achievement_ID, string? trxName)
        : base(ctx, PA_Achievement_ID, trxName)
    {
    }

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">trx.</param>
    public MAchievement(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>String Representation.</summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MAchievement[");
        sb.Append(GetID()).Append("-").Append(Name).Append("]");
        return sb.ToString();
    }

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        if (IsAchieved == "Y")
        {
            if ((ManualActual ?? 0m) == 0m)
            {
                ManualActual = 1m;
            }
            if (DateDoc is null)
            {
                DateDoc = DateTime.Now;
            }
        }
        return true;
    }

    /// <summary>After Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterSave(bool newRecord, bool success)
    {
        if (success)
        {
            UpdateAchievementGoals();
        }
        return success;
    }

    /// <summary>After Delete.</summary>
    /// <param name="success">success.</param>
    /// <returns>success.</returns>
    protected override bool AfterDelete(bool success)
    {
        if (success)
        {
            UpdateAchievementGoals();
        }
        return success;
    }

    /// <summary>Update Goals with Achievement.</summary>
    private void UpdateAchievementGoals()
    {
        var measure = MMeasure.Get(GetCtx(), PA_Measure_ID);
        measure.UpdateGoals();
    }
}
