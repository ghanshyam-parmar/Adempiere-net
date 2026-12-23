using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Create Periods of year.
/// Port of <c>org.compiere.process.YearCreatePeriods</c> (64 Java lines) with the parameter handling of its generated
/// parent <c>org.compiere.process.YearCreatePeriodsAbstract</c> (77 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// The Java class extends <c>YearCreatePeriodsAbstract</c>. That generated parent is not on disk as a separate port,
/// so its parameter-name constants (<c>StartDate</c>, <c>DateFormat</c>), its <c>startDate</c>/<c>dateFormat</c>
/// fields, its <c>prepare()</c> body and its getters are folded into this class (the established house pattern used by
/// <c>Compiere.Process.RoleAccessUpdate</c>). The parent's unused process-id/value/name accessors are not reproduced
/// (no unused members); its process identity constants (<c>VALUE</c>, <c>NAME</c>, <c>ID</c>) are never called by the
/// Java class either and are omitted with them.
/// </para>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>getParameterAsTimestamp</c> -&gt;
/// <see cref="SvrProcess.GetParameterAsTimestamp(string)"/>; <c>getParameterAsString</c> -&gt;
/// <see cref="SvrProcess.GetParameterAsString(string)"/>.</item>
/// <item>The concrete class's <c>prepare()</c> called <c>super.prepare()</c>; in the fold the parent's body executes
/// first and <c>yearId = getRecord_ID()</c> follows it, in the same order.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/>; <c>new MYear(...)</c>, <c>get_ID()</c>,
/// <c>toString()</c> and <c>createStdPeriods(null, startDate, dateFormat)</c> -&gt; the ported <see cref="MYear"/>
/// constructor, <see cref="PO.GetID"/>, <see cref="MYear.ToString"/> and <see cref="MYear.CreateStdPeriods"/>;
/// <c>AdempiereUserError</c> is not ported as a separate type, so the failure is thrown as
/// <see cref="AdempiereException"/> with the same message.</item>
/// <item>The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: the folded parent's process identity constants/accessors; <c>serialVersionUID</c>
/// (no Java serialization).</para>
/// </remarks>
public class YearCreatePeriods : SvrProcess
{
    /// <summary>Parameter Name for StartDate.</summary>
    private const string StartDate = "StartDate";

    /// <summary>Parameter Name for DateFormat.</summary>
    private const string DateFormat = "DateFormat";

    /// <summary>Internal Variables.</summary>
    private int yearId;

    /// <summary>Parameter Value for startDate.</summary>
    private DateTime? startDate;

    /// <summary>Parameter Value for dateFormat.</summary>
    private string? dateFormat;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// The body of <c>YearCreatePeriodsAbstract.prepare()</c> (folding of the un-ported generated parent) followed by
    /// the concrete class's <c>yearId = getRecord_ID()</c>.
    /// </summary>
    protected override void Prepare()
    {
        startDate = GetParameterAsTimestamp(StartDate);
        dateFormat = GetParameterAsString(DateFormat);
        yearId = GetRecord_ID();
    }

    /// <summary>Getter Parameter Value for startDate.</summary>
    /// <returns>Start date.</returns>
    protected DateTime? GetStartDate() => startDate;

    /// <summary>Getter Parameter Value for dateFormat.</summary>
    /// <returns>Date format.</returns>
    protected string? GetDateFormat() => dateFormat;

    /// <summary>Process.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        var year = new MYear(GetCtx(), yearId, Get_TrxName());
        if (yearId == 0 || year.GetID() != yearId)
        {
            throw new AdempiereException("@NotFound@: @C_Year_ID@ - " + yearId);
        }

        log.Info(year.ToString());
        //
        if (year.CreateStdPeriods(null, GetStartDate(), GetDateFormat()))
        {
            return "@OK@";
        }

        return "@Error@";
    }
}   //	YearCreatePeriods
