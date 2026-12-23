using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Model.Documents;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Recurring Model.
/// Port of <c>org.compiere.model.MRecurring</c> (217 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>ResultSet rs</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>Timestamp</c> → <see cref="DateTime"/>?.</item>
/// <item>Java's generated <c>X_C_Recurring</c> getters/setters map to the ported generated properties. The generator
/// does not emit the reference-list constants, so the <c>FREQUENCYTYPE_*</c>/<c>RECURRINGTYPE_*</c> constants are
/// declared here with the Java values (the same convention as <c>MDocType</c>, <c>MElement</c>, …).</item>
/// <item><c>new Timestamp(System.currentTimeMillis())</c> → <see cref="DateTime.Now"/>.
/// <c>java.util.Calendar</c> date arithmetic → <see cref="DateTime.AddDays"/> (a week is seven days) and
/// <see cref="DateTime.AddMonths"/>; <c>Calendar.setTime(null)</c> becomes the <see cref="Nullable{T}.Value"/> of the
/// nullable date, which fails the same way.</item>
/// <item><c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>getX().equals(value)</c> →
/// <c>X!.Equals(value, StringComparison.Ordinal)</c>; <c>String.equals</c> textual identity →
/// <see cref="StringComparison.Ordinal"/>.</item>
/// <item><c>IllegalStateException</c> → <see cref="InvalidOperationException"/>.</item>
/// <item>Getter-only generated columns: <c>DateLastRun</c>, <c>RunsRemaining</c> and the <c>C_*</c> columns of
/// <c>C_Recurring_Run</c> have no generated setter in the C# port, so the Java setters are written through
/// <see cref="PO.Set_ValueNoCheck"/> on this instance; on the <see cref="MRecurringRun"/> instance the constructor
/// values use the public <see cref="PO.Set_ValueOfColumn"/> (never <c>Set_ValueNoCheck</c> on another instance).</item>
/// <item>Gap: the existing <see cref="MRecurringRun"/> port does not carry Java's
/// <c>MRecurringRun(Properties, MRecurring)</c> constructor; its body (client/org, <c>C_Recurring_ID</c> and
/// <c>DateDoc</c>) is folded into <see cref="ExecuteRun"/> so the model port calls the same writes. No other member of
/// this class depends on an unported type.</item>
/// <item>Java's <c>serialVersionUID</c> has no C# counterpart.</item>
/// </list>
/// </remarks>
public class MRecurring : X_C_Recurring
{
    /// <summary>Frequency type: daily.</summary>
    public const string FREQUENCYTYPE_Daily = "D";

    /// <summary>Frequency type: weekly.</summary>
    public const string FREQUENCYTYPE_Weekly = "W";

    /// <summary>Frequency type: monthly.</summary>
    public const string FREQUENCYTYPE_Monthly = "M";

    /// <summary>Frequency type: quarterly.</summary>
    public const string FREQUENCYTYPE_Quarterly = "Q";

    /// <summary>Recurring type: invoice.</summary>
    public const string RECURRINGTYPE_Invoice = "I";

    /// <summary>Recurring type: order.</summary>
    public const string RECURRINGTYPE_Order = "O";

    /// <summary>Recurring type: GL journal batch.</summary>
    public const string RECURRINGTYPE_GLJournal = "G";

    /// <summary>Recurring type: project.</summary>
    public const string RECURRINGTYPE_Project = "J";

    /// <summary>Logger.</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRecurring));

    /// <summary>
    /// Standard constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="C_Recurring_ID">Recurring id (0 creates a new record).</param>
    /// <param name="trxName">Transaction.</param>
    public MRecurring(IDictionary<string, object?> ctx, int C_Recurring_ID, string? trxName)
        : base(ctx, C_Recurring_ID, trxName)
    {
        if (C_Recurring_ID == 0)
        {
            //	setC_Recurring_ID (0);		//	PK
            DateNextRun = DateTime.Now; //	setDateNextRun (new Timestamp(System.currentTimeMillis()));
            FrequencyType = FREQUENCYTYPE_Monthly; //	setFrequencyType (FREQUENCYTYPE_Monthly);
            Frequency = 1; //	setFrequency(1);
            //	setName (null);
            //	setRecurringType (null);
            RunsMax = 1; //	setRunsMax (1);
            Set_ValueNoCheck(COLUMNNAME_RunsRemaining, 0); //	setRunsRemaining (0);
        }
    } //	MRecurring

    /// <summary>
    /// Load constructor.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MRecurring(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MRecurring

    /// <summary>
    /// String representation.
    /// </summary>
    /// <returns>Info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("MRecurring[")
            .Append(GetID()).Append('-').Append(Name);
        if (RecurringType!.Equals(RECURRINGTYPE_Order, StringComparison.Ordinal))
        {
            sb.Append(",C_Order_ID=").Append(C_Order_ID);
        }
        else if (RecurringType!.Equals(RECURRINGTYPE_Invoice, StringComparison.Ordinal))
        {
            sb.Append(",C_Invoice_ID=").Append(C_Invoice_ID);
        }
        else if (RecurringType!.Equals(RECURRINGTYPE_Project, StringComparison.Ordinal))
        {
            sb.Append(",C_Project_ID=").Append(C_Project_ID);
        }
        else if (RecurringType!.Equals(RECURRINGTYPE_GLJournal, StringComparison.Ordinal))
        {
            sb.Append(",GL_JournalBatch_ID=").Append(GL_JournalBatch_ID);
        }

        sb.Append(",Frequency=").Append(FrequencyType).Append('*').Append(Frequency);
        sb.Append(']');
        return sb.ToString();
    } //	toString

    /// <summary>
    /// Execute Run.
    /// </summary>
    /// <returns>Clear text info.</returns>
    public string ExecuteRun()
    {
        var dateDoc = DateNextRun;
        if (!CalculateRuns())
        {
            throw new InvalidOperationException("No Runs Left");
        }

        //	log
        //	Java: new MRecurringRun (getCtx(), this); that constructor is not on the ported MRecurringRun, so its
        //	body (client/org, C_Recurring_ID, DateDoc) is folded here.
        var run = new MRecurringRun(GetCtx(), 0, Get_TrxName());
        run.SetClientOrg(this);
        run.Set_ValueOfColumn(X_C_Recurring_Run.COLUMNNAME_C_Recurring_ID, C_Recurring_ID);
        run.DateDoc = DateNextRun;
        var msg = "@Created@ ";

        //	Copy
        if (RecurringType!.Equals(RECURRINGTYPE_Order, StringComparison.Ordinal))
        {
            var from = new MOrder(GetCtx(), C_Order_ID, Get_TrxName());
            var order = MOrder.copyFrom(from, dateDoc,
                from.C_DocType_ID, from.isSOTrx(), false, false, Get_TrxName());
            run.Set_ValueOfColumn(X_C_Recurring_Run.COLUMNNAME_C_Order_ID, order.C_Order_ID);
            msg += order.DocumentNo;
        }
        else if (RecurringType!.Equals(RECURRINGTYPE_Invoice, StringComparison.Ordinal))
        {
            var from = new MInvoice(GetCtx(), C_Invoice_ID, Get_TrxName());
            var invoice = MInvoice.copyFrom(from, dateDoc, dateDoc,
                from.C_DocType_ID, from.isSOTrx(), false, false, Get_TrxName(), false);
            run.Set_ValueOfColumn(X_C_Recurring_Run.COLUMNNAME_C_Invoice_ID, invoice.C_Invoice_ID);
            msg += invoice.DocumentNo;
        }
        else if (RecurringType!.Equals(RECURRINGTYPE_Project, StringComparison.Ordinal))
        {
            var project = MProject.CopyFrom(GetCtx(), C_Project_ID, dateDoc!.Value, Get_TrxName());
            run.Set_ValueOfColumn(X_C_Recurring_Run.COLUMNNAME_C_Project_ID, project.C_Project_ID);
            msg += project.Value;
        }
        else if (RecurringType!.Equals(RECURRINGTYPE_GLJournal, StringComparison.Ordinal))
        {
            var journal = MJournalBatch.CopyFrom(GetCtx(), GL_JournalBatch_ID, dateDoc, Get_TrxName());
            run.Set_ValueOfColumn(X_C_Recurring_Run.COLUMNNAME_GL_JournalBatch_ID, journal.GL_JournalBatch_ID);
            msg += journal.DocumentNo;
        }
        else
        {
            return "Invalid @RecurringType@ = " + RecurringType;
        }

        run.Save(Get_TrxName());

        //
        Set_ValueNoCheck(COLUMNNAME_DateLastRun, run.Updated); //	setDateLastRun (run.getUpdated());
        Set_ValueNoCheck(COLUMNNAME_RunsRemaining, RunsRemaining - 1); //	setRunsRemaining (getRunsRemaining()-1);
        SetDateNextRun();
        Save(Get_TrxName());
        return msg;
    } //	execureRun

    /// <summary>
    /// Calculate &amp; set remaining Runs.
    /// </summary>
    /// <returns><see langword="true"/> if runs left.</returns>
    private bool CalculateRuns()
    {
        var sql = "SELECT COUNT(*) FROM C_Recurring_Run WHERE C_Recurring_ID=?";
        var current = DB.GetSQLValue(Get_TrxName(), sql, C_Recurring_ID);
        var remaining = RunsMax - current;
        Set_ValueNoCheck(COLUMNNAME_RunsRemaining, remaining); //	setRunsRemaining (remaining);
        Save();
        return remaining > 0;
    } //	calculateRuns

    /// <summary>
    /// Calculate next run date.
    /// </summary>
    private void SetDateNextRun()
    {
        if (Frequency < 1)
        {
            Frequency = 1;
        }

        var frequency = Frequency;
        var cal = DateNextRun!.Value; //	Calendar.getInstance(); cal.setTime(getDateNextRun());
        //
        if (FrequencyType!.Equals(FREQUENCYTYPE_Daily, StringComparison.Ordinal))
        {
            cal = cal.AddDays(frequency); //	Calendar.DAY_OF_YEAR
        }
        else if (FrequencyType!.Equals(FREQUENCYTYPE_Weekly, StringComparison.Ordinal))
        {
            cal = cal.AddDays(7 * frequency); //	Calendar.WEEK_OF_YEAR
        }
        else if (FrequencyType!.Equals(FREQUENCYTYPE_Monthly, StringComparison.Ordinal))
        {
            cal = cal.AddMonths(frequency); //	Calendar.MONTH
        }
        else if (FrequencyType!.Equals(FREQUENCYTYPE_Quarterly, StringComparison.Ordinal))
        {
            cal = cal.AddMonths(3 * frequency); //	Calendar.MONTH
        }

        DateNextRun = cal; //	new Timestamp (cal.getTimeInMillis());
    } //	setDateNextRun

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">New record.</param>
    /// <returns><see langword="true"/> if the record can be saved.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        var rt = RecurringType;
        if (rt is null)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "RecurringType"));
            return false;
        }

        if (rt.Equals(RECURRINGTYPE_Order, StringComparison.Ordinal)
            && C_Order_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "C_Order_ID"));
            return false;
        }

        if (rt.Equals(RECURRINGTYPE_Invoice, StringComparison.Ordinal)
            && C_Invoice_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "C_Invoice_ID"));
            return false;
        }

        if (rt.Equals(RECURRINGTYPE_GLJournal, StringComparison.Ordinal)
            && GL_JournalBatch_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "GL_JournalBatch_ID"));
            return false;
        }

        if (rt.Equals(RECURRINGTYPE_Project, StringComparison.Ordinal)
            && C_Project_ID == 0)
        {
            Log.SaveError("FillMandatory", Msg.GetElement(GetCtx(), "C_Project_ID"));
            return false;
        }

        return true;
    } //	beforeSave
} //	MRecurring
