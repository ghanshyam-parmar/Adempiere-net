using System.Globalization;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Scheduler Model.
/// Line-for-line port of <c>org.compiere.model.MScheduler</c> (316 Java lines), Java package
/// <c>org.compiere.model</c> → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage15</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Compiere\Model\Stage15\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.util.Properties</c> →
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>StringBuffer</c> →
/// <see cref="StringBuilder"/>; <c>java.util.List</c>/<c>ArrayList</c> → <see cref="List{T}"/>;
/// <c>java.util.TreeSet&lt;Integer&gt;</c> → <see cref="SortedSet{T}"/> of <see cref="int"/> (same ascending,
/// duplicate-free contract); <c>DB.executeUpdateEx</c> → <see cref="DB.ExecuteUpdateEx(string,string?,int)"/>;
/// <c>Msg.getMsg(ctx, …)</c> → <see cref="Msg.GetMsg(IDictionary{string,object?},string?)"/>; the inherited Java
/// <c>log</c> field → the private <see cref="s_log"/> logger; <c>serialVersionUID</c> is omitted (no Java serialization
/// in the port).</para>
/// <para><b>Absent library — <c>it.sauronsoftware.cron4j.SchedulingPattern</c></b>: no cron4j (or replacement) package is
/// added to the port. The only cron4j member <c>MScheduler</c> calls is
/// <c>SchedulingPattern.validate(pattern)</c> in <see cref="BeforeSave"/>, so the cron parsing/validation logic is
/// implemented in the private <see cref="ValidateCronPattern"/> helper. Its grammar was taken from the cron4j 2.2.1
/// library the Java module compiles against (<c>tools/lib/cron4j-2.2.1.jar</c>, verified by disassembling
/// <c>SchedulingPattern</c> and its nested <c>*ValueParser</c> classes):</para>
/// <list type="bullet">
/// <item>the pattern is one or more alternative patterns separated by <c>|</c>; each alternative must have exactly five
/// whitespace-separated fields — minute, hour, day of month, month, day of week;</item>
/// <item>a field is <c>*</c> (every value) or a comma-separated list of elements; an element is a value, a
/// <c>from-to</c> range or either followed by <c>/divisor</c>, and the divisor must be a positive integer;</item>
/// <item><c>*</c> may also appear as a list element / range start (<c>*/5</c>); descending ranges are accepted and
/// normalized by cron4j (<c>30-10</c> means 10…30);</item>
/// <item>month names <c>jan</c>…<c>dec</c> and day-of-week names <c>sun</c>…<c>sat</c> are accepted case-insensitively;
/// the day-of-month field also accepts cron4j's <c>L</c> marker ("last day of month");</item>
/// <item>value ranges are minute 0-59, hour 0-59, day of month 1-31, month 1-12 and day of week 0-7 (cron4j reduces the
/// day of week modulo 7, so 7 is Sunday). The 0-59 hour bound is a cron4j 2.2.1 quirk (its <c>HourValueParser</c> is
/// built with 0-59) and is reproduced deliberately, because <c>validate</c> is exactly "does the constructor accept the
/// pattern";</item>
/// <item><c>?</c> is <b>not</b> part of cron4j 2.2.1's grammar, so a field holding <c>?</c> is rejected.</item>
/// </list>
/// <para><b>Matching engine</b>: cron4j's <c>match(long)</c>/<c>match(TimeZone,long)</c> half and the <c>Predictor</c> search live in the ported
/// <see cref="Compiere.Util.Cron.SchedulingPattern"/>, which <c>Scheduler</c> uses to run a cron-patterned <c>AD_Scheduler</c> row (validation
/// here and in that class share the same grammar).</para>
/// <para><b>Omitted interface — <c>AdempiereProcessor</c></b>: Java declares
/// <c>implements AdempiereProcessor, AdempiereProcessor2</c>. <see cref="AdempiereProcessor2"/> is implemented
/// (explicitly, see below). <see cref="AdempiereProcessor"/> is <i>not</i> declared, because its
/// <c>AdempiereProcessorLog[] GetLogs()</c> cannot be satisfied: Java's <c>MScheduler.getLogs()</c> returns
/// <c>AdempiereProcessorLog[]</c> and relies on <c>MSchedulerLog implements AdempiereProcessorLog</c>, but the compiled
/// <c>Compiere.Model.MSchedulerLog</c> of this port was staged as a plain generated-row proxy without that interface.
/// <see cref="GetLogs"/> therefore returns <c>MSchedulerLog[]</c> (documented type substitution, the same rule
/// <c>MMediaServer.Deploy</c> uses for the absent <c>MMedia</c>). Once <c>MSchedulerLog</c> gets the
/// <c>AdempiereProcessorLog</c> implementation (six one-line members, as <c>MAcctProcessorLog</c> already has it), add
/// <see cref="AdempiereProcessor"/> to the declaration and the explicit members; no other change is needed.</para>
/// <para><b>Explicit interface members</b>: the generated <see cref="X_AD_Scheduler"/> exposes
/// <c>IsIgnoreProcessingTime</c> as a <c>Y</c>/<c>N</c> <see cref="string"/> property, while Java's
/// <see cref="AdempiereProcessor2"/> declares a getter — so the CLR member is provided explicitly (as
/// <c>MAcctProcessor</c>/<c>MIMPProcessor</c> do) and the column value is read with
/// <see cref="PO.Get_ValueAsString(string?)"/> to avoid the name collision.</para>
/// <para><b>Reference-list constants</b>: <c>SCHEDULETYPE_*</c>/<c>FREQUENCYTYPE_*</c> are declared by the generated Java
/// <c>X_AD_Scheduler</c> interface; the C# generator does not emit <c>AD_Reference</c> constants, so the three used by
/// this class are redeclared privately with the same reference values (<c>"F"</c>, <c>"C"</c>, <c>"D"</c>). The unused
/// Java constants (<c>WEEKDAY_*</c>, the remaining <c>FREQUENCYTYPE_*</c>/<c>SCHEDULETYPE_*</c>) are not emitted.</para>
/// <para><b>Generated getter/setter mapping</b>: <c>getScheduleType()</c>, <c>setScheduleType(…)</c>,
/// <c>getFrequencyType()</c>, <c>getFrequency()</c>, <c>getKeepLogDays()</c>, <c>getCronPattern()</c>,
/// <c>getAD_Table_ID()</c>, <c>getAD_Process_ID()</c>, <c>getRecord_ID()</c>, <c>getSupervisor_ID()</c>,
/// <c>getDateNextRun()</c> are the generated properties of the same names; <c>get_ID()</c> → <see cref="PO.GetID"/>;
/// <c>load(trxName)</c> → <see cref="PO.Load(string?)"/>.</para>
/// <para><b>Query substitutions</b>: <c>Query.list()</c> → <see cref="Query.List{T}()"/>;
/// <c>Query.firstId()</c> → the first id of <see cref="Query.GetIDsAsList"/>, or <c>-1</c> when nothing matches (the Java
/// contract of <c>firstId</c>, as in <c>PromotionRule</c>); <c>MSchedulerPara.COLUMNNAME_AD_Scheduler_ID</c> and
/// <c>MSchedulerLog.COLUMNNAME_AD_Scheduler_ID</c> are the constants inherited from the generated base classes of the
/// ported models.</para>
/// <para><b>Rebase note</b>: <c>MSchedulerPara</c> and <c>MSchedulerRecipient</c> are ported (the first one in this
/// batch), so <see cref="GetParameters"/> and <see cref="GetRecipients"/> return real model arrays; the Java
/// <c>getProcess()</c> loads <c>MProcess</c>, which is ported. Nothing else in the port consumes this class yet (the
/// scheduler thread is unported), so no existing file needs editing.</para>
/// </remarks>
public class MScheduler : X_AD_Scheduler, AdempiereProcessor2
{
    /// <summary>Schedule type: frequency (Java's generated <c>X_AD_Scheduler.SCHEDULETYPE_Frequency</c>).</summary>
    private const string SCHEDULETYPE_Frequency = "F";

    /// <summary>Cron scheduling pattern (Java's <c>X_AD_Scheduler.SCHEDULETYPE_CronSchedulingPattern</c>).</summary>
    private const string SCHEDULETYPE_CronSchedulingPattern = "C";

    /// <summary>Frequency type: day (Java's <c>X_AD_Scheduler.FREQUENCYTYPE_Day</c>).</summary>
    private const string FREQUENCYTYPE_Day = "D";

    /// <summary>Month names of the cron fields (cron4j), <c>jan</c> = 1 … <c>dec</c> = 12.</summary>
    private static readonly string[] s_monthNames =
        ["jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec"];

    /// <summary>Day-of-week names of the cron fields (cron4j), <c>sun</c> = 0 … <c>sat</c> = 6.</summary>
    private static readonly string[] s_dayNames =
        ["sun", "mon", "tue", "wed", "thu", "fri", "sat"];

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MScheduler));

    /// <summary>Process Parameter.</summary>
    private MSchedulerPara[]? m_parameter;

    /// <summary>Process Recipients.</summary>
    private MSchedulerRecipient[]? m_recipients;

    /// <summary>Gets the active schedulers.</summary>
    /// <param name="ctx">context.</param>
    /// <returns>active processors.</returns>
    public static MScheduler[] GetActive(IDictionary<string, object?> ctx)
    {
        List<MScheduler> list = new Query(ctx, Table_Name, null, null)
            .SetOnlyActiveRecords(true)
            .List<MScheduler>();
        MScheduler[] retValue = new MScheduler[list.Count];
        list.CopyTo(retValue);
        return retValue;
    }	//	getActive

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="AD_Scheduler_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MScheduler(IDictionary<string, object?> ctx, int AD_Scheduler_ID, string? trxName)
        : base(ctx, AD_Scheduler_ID, trxName)
    {
        if (AD_Scheduler_ID == 0)
        {
            //	setAD_Process_ID (0);
            //	setName (null);
            ScheduleType = SCHEDULETYPE_Frequency;	// F
            FrequencyType = FREQUENCYTYPE_Day;
            //	setFrequency (1);
            //	setMonthDay(1);
            //	setWeekDay(WEEKDAY_Monday);
            //
            KeepLogDays = 7;
            //	setSupervisor_ID (0);
        }
    }	//	MScheduler

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MScheduler(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }	//	MScheduler

    /// <summary>Gets the server id.</summary>
    /// <returns>id.</returns>
    public string GetServerID()
        => "Scheduler" + GetID();

    /// <summary>Gets the date next run.</summary>
    /// <param name="requery">requery.</param>
    /// <returns>date next run.</returns>
    public DateTime? GetDateNextRun(bool requery)
    {
        if (requery)
        {
            Load(Get_TrxName());
        }

        return DateNextRun;
    }	//	getDateNextRun

    /// <summary>Gets the logs.</summary>
    /// <returns>logs, as in Java (<c>AdempiereProcessorLog[]</c>; <see cref="MSchedulerLog"/> now implements the interface).</returns>
    public AdempiereProcessorLog[] GetLogs()
    {
        const string whereClause = MSchedulerLog.COLUMNNAME_AD_Scheduler_ID + "=?";
        List<MSchedulerLog> list = new Query(GetCtx(), I_AD_SchedulerLog.Table_Name, whereClause, Get_TrxName())
            .SetParameters(AD_Scheduler_ID)
            .SetOrderBy("Created DESC")
            .List<MSchedulerLog>();
        AdempiereProcessorLog[] retValue = new AdempiereProcessorLog[list.Count];
        for (var i = 0; i < list.Count; i++)
        {
            retValue[i] = list[i];
        }
        return retValue;
    }	//	getLogs

    /// <summary>Deletes the old request log.</summary>
    /// <returns>number of records.</returns>
    public int DeleteLog()
    {
        if (KeepLogDays < 1)
        {
            return 0;
        }

        string sql = "DELETE FROM AD_SchedulerLog "
                     + "WHERE AD_Scheduler_ID=" + AD_Scheduler_ID
                     + " AND (Created+" + KeepLogDays + ") < CURRENT_TIMESTAMP";
        int no = DB.ExecuteUpdateEx(sql, Get_TrxName());
        return no;
    }	//	deleteLog

    /// <summary>Gets the process.</summary>
    /// <returns>process.</returns>
    public MProcess GetProcess()
        => MProcess.Get(GetCtx(), AD_Process_ID);

    /// <summary>Gets the parameters.</summary>
    /// <param name="reload">reload.</param>
    /// <returns>parameter.</returns>
    public MSchedulerPara[] GetParameters(bool reload)
    {
        if (!reload && m_parameter is not null)
        {
            return m_parameter;
        }

        //
        const string whereClause = MSchedulerPara.COLUMNNAME_AD_Scheduler_ID + "=?";
        List<MSchedulerPara> list = new Query(GetCtx(), I_AD_Scheduler_Para.Table_Name, whereClause, Get_TrxName())
            .SetParameters(AD_Scheduler_ID)
            .SetOnlyActiveRecords(true)
            .List<MSchedulerPara>();
        m_parameter = new MSchedulerPara[list.Count];
        list.CopyTo(m_parameter);
        return m_parameter;
    }	//	getParameter

    /// <summary>Gets the recipients.</summary>
    /// <param name="reload">reload.</param>
    /// <returns>recipients.</returns>
    public MSchedulerRecipient[] GetRecipients(bool reload)
    {
        if (!reload && m_recipients is not null)
        {
            return m_recipients;
        }

        //
        const string whereClause = MSchedulerRecipient.COLUMNNAME_AD_Scheduler_ID + "=?";
        List<MSchedulerRecipient> list = new Query(GetCtx(), I_AD_SchedulerRecipient.Table_Name, whereClause, Get_TrxName())
            .SetParameters(AD_Scheduler_ID)
            .SetOnlyActiveRecords(true)
            .List<MSchedulerRecipient>();
        m_recipients = new MSchedulerRecipient[list.Count];
        list.CopyTo(m_recipients);
        return m_recipients;
    }	//	getRecipients

    /// <summary>Gets the recipient user ids.</summary>
    /// <returns>array of user ids.</returns>
    public int[] GetRecipientByUserIds()
    {
        SortedSet<int> list = new SortedSet<int>();
        foreach (MSchedulerRecipient schedulerRecipient in GetRecipients(true))
        {
            if (schedulerRecipient.IsActive != "Y")
            {
                continue;
            }

            if (schedulerRecipient.AD_User_ID != 0)
            {
                list.Add(schedulerRecipient.AD_User_ID);
            }

            if (schedulerRecipient.AD_Role_ID != 0)
            {
                foreach (MUserRoles userRoles in MUserRoles.GetOfRole(GetCtx(), schedulerRecipient.AD_Role_ID))
                {
                    if (userRoles.IsActive != "Y")
                    {
                        continue;
                    }

                    list.Add(userRoles.AD_User_ID);
                }
            }
        }

        // Add Updater
        if (list.Count == 0)
        {
            list.Add(Supervisor_ID);
        }

        //
        return [.. list];
    }	//	getRecipientAD_User_IDs

    /// <summary>Before Save.</summary>
    /// <param name="newRecord">new.</param>
    /// <returns><see langword="true"/>.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Set Schedule Type & Frequencies
        if (SCHEDULETYPE_Frequency.Equals(ScheduleType))
        {
            if (FrequencyType is null)
            {
                FrequencyType = FREQUENCYTYPE_Day;
            }

            if (Frequency < 1)
            {
                Frequency = 1;
            }

            CronPattern = null;
        }
        else if (SCHEDULETYPE_CronSchedulingPattern.Equals(ScheduleType))
        {
            string? pattern = CronPattern;
            if (!global::Compiere.Util.Util.IsEmpty(pattern, true))
            {
                if (!ValidateCronPattern(pattern!))
                {
                    s_log.SaveError("Error", "InvalidCronPattern");
                    return false;
                }
            }
        }

        // FR [3135351] - Enable Scheduler for buttons
        if (AD_Table_ID > 0)
        {
            // Validate the table has any button referencing the process
            List<int> columnIds = new Query(GetCtx(), MColumn.Table_Name, "AD_Table_ID=? AND AD_Reference_ID=? AND AD_Process_ID=?", Get_TrxName())
                .SetOnlyActiveRecords(true)
                .SetParameters(AD_Table_ID, DisplayType.Button, AD_Process_ID)
                .GetIDsAsList();
            int colid = columnIds.Count > 0 ? columnIds[0] : -1;
            if (colid <= 0)
            {
                s_log.SaveError("Error", Msg.GetMsg(GetCtx(), "TableMustHaveProcessButton"));
                return false;
            }
        }
        else
        {
            Record_ID = -1;
        }

        if (Record_ID != 0)
        {
            // Validate AD_Table_ID must be set
            if (AD_Table_ID <= 0)
            {
                s_log.SaveError("Error", Msg.GetMsg(GetCtx(), "MustFillTable"));
                return false;
            }

            // Validate the record must exists on the same client of the scheduler
            MTable? table = MTable.Get(GetCtx(), AD_Table_ID);
            PO? po = table?.GetPO(Record_ID, Get_TrxName());
            if (po is null || po.GetID() <= 0 || po.GetAD_Client_ID() != GetAD_Client_ID())
            {
                s_log.SaveError("Error", Msg.GetMsg(GetCtx(), "NoRecordID"));
                return false;
            }
        }
        //

        return true;
    }	//	beforeSave

    /// <summary>Explicit implementation of <see cref="AdempiereProcessor2.IsIgnoreProcessingTime"/>.</summary>
    /// <returns>whether the processing time window is ignored.</returns>
    bool AdempiereProcessor2.IsIgnoreProcessingTime()
        => Get_ValueAsString(COLUMNNAME_IsIgnoreProcessingTime) == "Y";

    /// <summary>String Representation.</summary>
    /// <returns>info.</returns>
    public override string ToString()
        => new StringBuilder("MScheduler[")
            .Append(GetID()).Append("-").Append(Name).Append("]").ToString();

    /// <summary>
    /// Validates a cron pattern with the grammar of the absent
    /// <c>it.sauronsoftware.cron4j.SchedulingPattern</c> (cron4j's
    /// <c>SchedulingPattern.validate(String)</c>, i.e. "does the constructor accept the pattern"). The structure mirrors
    /// cron4j 2.2.1: alternatives separated by <c>|</c>, five fields per alternative, comma lists of
    /// <c>range[/divisor]</c> elements, where <c>*</c> expands to every field value.
    /// </summary>
    /// <param name="pattern">cron pattern.</param>
    /// <returns><see langword="true"/> when the pattern is valid.</returns>
    private static bool ValidateCronPattern(string pattern)
    {
        List<string> alternatives = SplitCronTokens(pattern, '|');
        if (alternatives.Count < 1)
        {
            return false;
        }

        foreach (string alternative in alternatives)
        {
            List<string> fields = SplitCronTokens(alternative, ' ', '\t');
            if (fields.Count != 5)
            {
                return false;
            }

            if (!IsValidCronField(fields[0], 0, 59, null, false)
                || !IsValidCronField(fields[1], 0, 59, null, false)
                || !IsValidCronField(fields[2], 1, 31, null, true)
                || !IsValidCronField(fields[3], 1, 12, s_monthNames, false)
                || !IsValidCronField(fields[4], 0, 7, s_dayNames, false))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Validates one cron field against its value range.</summary>
    /// <param name="field">cron field.</param>
    /// <param name="min">lowest allowed value.</param>
    /// <param name="max">highest allowed value.</param>
    /// <param name="names">value names of the field (or <see langword="null"/>).</param>
    /// <param name="allowLastDay">whether the day-of-month <c>L</c> marker is allowed.</param>
    /// <returns><see langword="true"/> when the field is valid.</returns>
    private static bool IsValidCronField(string field, int min, int max, string[]? names, bool allowLastDay)
    {
        //	cron4j: a field that is exactly "*" matches every value.
        if (field.Length == 1 && field[0] == '*')
        {
            return true;
        }

        List<string> elements = SplitCronTokens(field, ',');
        if (elements.Count == 0)
        {
            return false;
        }

        foreach (string element in elements)
        {
            if (!IsValidCronListElement(element, min, max, names, allowLastDay))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Validates one comma-list element, i.e. a range with an optional <c>/divisor</c>.</summary>
    /// <param name="element">list element.</param>
    /// <param name="min">lowest allowed value.</param>
    /// <param name="max">highest allowed value.</param>
    /// <param name="names">value names of the field (or <see langword="null"/>).</param>
    /// <param name="allowLastDay">whether the day-of-month <c>L</c> marker is allowed.</param>
    /// <returns><see langword="true"/> when the element is valid.</returns>
    private static bool IsValidCronListElement(string element, int min, int max, string[]? names, bool allowLastDay)
    {
        List<string> parts = SplitCronTokens(element, '/');
        if (parts.Count is < 1 or > 2)
        {
            return false;
        }

        if (!IsValidCronRange(parts[0], min, max, names, allowLastDay))
        {
            return false;
        }

        if (parts.Count == 2)
        {
            if (!int.TryParse(parts[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int divisor))
            {
                return false;
            }

            if (divisor < 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Validates one range, i.e. a value or <c>from-to</c> (either end may be <c>*</c>).</summary>
    /// <param name="range">range.</param>
    /// <param name="min">lowest allowed value.</param>
    /// <param name="max">highest allowed value.</param>
    /// <param name="names">value names of the field (or <see langword="null"/>).</param>
    /// <param name="allowLastDay">whether the day-of-month <c>L</c> marker is allowed.</param>
    /// <returns><see langword="true"/> when the range is valid.</returns>
    private static bool IsValidCronRange(string range, int min, int max, string[]? names, bool allowLastDay)
    {
        if (range.Length == 1 && range[0] == '*')
        {
            return true;
        }

        List<string> parts = SplitCronTokens(range, '-');
        if (parts.Count is < 1 or > 2)
        {
            return false;
        }

        if (!IsValidCronValue(parts[0], min, max, names, allowLastDay))
        {
            return false;
        }

        return parts.Count != 2 || IsValidCronValue(parts[1], min, max, names, allowLastDay);
    }

    /// <summary>Parses and range-checks one cron value (number, name or the day-of-month <c>L</c> marker).</summary>
    /// <param name="value">value text.</param>
    /// <param name="min">lowest allowed value.</param>
    /// <param name="max">highest allowed value.</param>
    /// <param name="names">value names of the field (or <see langword="null"/>).</param>
    /// <param name="allowLastDay">whether the day-of-month <c>L</c> marker is allowed.</param>
    /// <returns><see langword="true"/> when the value is valid.</returns>
    private static bool IsValidCronValue(string value, int min, int max, string[]? names, bool allowLastDay)
    {
        //	cron4j's DayOfMonthValueParser maps "L" to the "last day" marker (32).
        if (allowLastDay && string.Equals(value, "L", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number))
        {
            return number >= min && number <= max;
        }

        if (names is not null)
        {
            foreach (string name in names)
            {
                if (string.Equals(name, value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Splits a cron token list with the semantics of <c>java.util.StringTokenizer</c> (empty tokens dropped).</summary>
    /// <param name="value">value to split.</param>
    /// <param name="delimiters">delimiter characters.</param>
    /// <returns>the tokens.</returns>
    private static List<string> SplitCronTokens(string value, params char[] delimiters)
        => new List<string>(value.Split(delimiters, StringSplitOptions.RemoveEmptyEntries));
}	//	MScheduler
