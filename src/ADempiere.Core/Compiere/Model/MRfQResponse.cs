using System.Data.Common;
using System.IO;
using Adempiere.Core.Domains.Models;
using Adempiere.Spin.Queue.Notification;
using Adempiere.Spin.Queue.Util;
using Compiere.Model.Core;
using Compiere.Model.Documents;
using Compiere.Print;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// RfQ Response Model.
/// Port of <c>org.compiere.model.MRfQResponse</c> (417 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java -&gt; C# substitutions</b> (house rules): <c>java.util.Properties</c> -&gt;
/// <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>java.sql.ResultSet</c> -&gt; <see cref="DbDataReader"/>; <c>java.math.BigDecimal</c> -&gt;
/// <see cref="decimal"/>?; <c>java.sql.Timestamp</c> -&gt; <see cref="DateTime"/>?; <c>Env.ZERO</c> -&gt; <c>0m</c>;
/// <c>StringBuffer</c> -&gt; <see cref="System.Text.StringBuilder"/>; <c>System.currentTimeMillis()</c> -&gt;
/// <see cref="DateTime.Now"/>; <c>java.io.File</c> -&gt; <see cref="FileInfo"/> (the type the ported
/// <c>ReportEngine.GetPDF()</c> returns); <c>PreparedStatement</c>/<c>ResultSet</c> -&gt;
/// <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?)"/> over <see cref="DbDataReader"/>.</para>
/// <para><b>Generated-base substitutions</b> (the generated <see cref="X_C_RfQResponse"/> cannot be edited): its
/// reference-list constants are not emitted by the C# generator, so the <c>QUOTETYPE_*</c> values this class compares are
/// declared here with the identical Java names and values (<c>"T"</c>, <c>"A"</c>) — the substitution
/// <c>MInventoryLine</c>/<c>MCash</c> document. Flag columns are <c>"Y"</c>/<c>"N"</c> strings, so Java's
/// <c>setIsComplete(false)</c>/<c>setIsSelectedWinner(false)</c>/<c>setIsSelfService(false)</c>/
/// <c>setProcessed(false)</c>/<c>setProcessing(false)</c> are the generated property setters with <c>"N"</c>.</para>
/// <para><b>Absent dependency — <c>MRfQ</c>:</b> the RfQ model is not ported, so <see cref="GetRfQ"/> loads the
/// <c>C_RfQ</c> row as the generated <see cref="X_C_RfQ"/> (the same record Java's cached <c>MRfQ.get</c> returns; the
/// cache is not reproduced). The three quote-type predicates <c>MRfQ.isQuoteTotalAmtOnly</c>/<c>isQuoteAllLines</c> are
/// reproduced on that row (they compare <c>QuoteType</c> — no invention beyond the ported predicate bodies), and
/// <c>MRfQ.checkQuoteTotalAmtOnly()</c> is reproduced as <see cref="CheckQuoteTotalAmtOnly"/> over the generated
/// <see cref="X_C_RfQLine"/>/<see cref="X_C_RfQLineQty"/> rows (same SQL and same message Java returns).</para>
/// <para><b>Absent dependencies — <c>MRfQResponseLine</c> / <c>MRfQResponseLineQty</c>:</b> <see cref="GetLines(bool)"/>
/// returns the generated <see cref="X_C_RfQResponseLine"/> records (Java's own SQL, active filter and order are kept), and
/// Java's <c>MRfQResponseLine.getQtys(false)</c>/<c>getRfQLine()</c>, <c>MRfQResponseLineQty.getRfQLineQty()</c> and
/// <c>MRfQResponseLineQty.getNetAmt()</c> are reproduced as the private helpers <see cref="GetQtys"/>,
/// <see cref="GetRfQLine"/>, <see cref="GetRfQLineQty"/> and <see cref="GetNetAmt"/> (generic <see cref="Query"/> over the
/// generated rows for the lookups, Java's formula for the amount).</para>
/// <para><b>Omitted Java members (each needs classes that do not exist in the port):</b></para>
/// <list type="bullet">
/// <item>The three parent constructors <c>MRfQResponse(MRfQ, MRfQTopicSubscriber)</c>,
/// <c>MRfQResponse(MRfQ, MBPartner)</c> and <c>MRfQResponse(MRfQ, MRfQTopicSubscriber, int, int, int)</c>: they need the
/// absent <c>MRfQ</c>, <c>MRfQTopicSubscriber</c>, <c>MRfQLine</c> and <c>MRfQResponseLine</c> models (the third also
/// creates response lines through <c>new MRfQResponseLine(this, line)</c>), so no response record can be seeded by the
/// port without inventing those models.</item>
/// <item><c>sendRfQ()</c>: it drives <c>org.spin.queue.notification.DefaultNotifier</c> and
/// <c>org.spin.queue.util.QueueLoader</c> (absent queue/notification subsystem packaging), attaches
/// <c>ReportEngine.getPDF()</c> and reads <c>MRole.getSupervisor()</c>/<c>getSupervisor_ID()</c> (the ported
/// <c>MRole</c> has no supervisor accessors). Only its final <c>setDateInvited/saveEx</c> pair is portable, which alone
/// would not send anything, so it is omitted rather than half-invented.</item>
/// </list>
/// <para><b>Callers that can now be rebased:</b> <c>Compiere.Util.WebInfo</c> documents that <c>MRfQResponse</c> "is not
/// ported" and builds its <c>C_RfQResponse</c> rows from the generated <see cref="X_C_RfQResponse"/> instead; existing
/// responses can now be loaded and completed through this class (<see cref="checkComplete"/>,
/// <see cref="GetLines(bool)"/>). Its no-response path still cannot create a response, because Java's
/// <c>new MRfQResponse(rfq, bp)</c> is one of the omitted parent constructors (the absent <c>MRfQ</c>/<c>MRfQLine</c>/
/// <c>MRfQResponseLine</c> models are needed to create the response lines).</para>
/// <para><b>Port note on <c>createPDF</c>:</b> the ported <c>ReportEngine.Get</c> exists, but its
/// <c>GetPDF()</c> throws <see cref="NotSupportedException"/> (the layout/PDF engine is not ported) and it has no
/// <c>getPDF(File)</c> overload, so <see cref="CreatePDF(FileInfo?)"/> calls <c>GetPDF()</c> and documents that the target
/// file argument has no counterpart here.</para>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class MRfQResponse : X_C_RfQResponse
{
    // ---------------------------------------------------------------- Java generated-constant mirror

    /// <summary>Quote type: total amount only.</summary>
    private const string QUOTETYPE_QuoteTotalOnly = "T";

    /// <summary>Quote type: all lines.</summary>
    private const string QUOTETYPE_QuoteAllLines = "A";

    /// <summary>Logger (Java's inherited <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(MRfQResponse));

    /// <summary>Underlying RfQ (the absent <c>MRfQ</c> model is replaced by the generated record).</summary>
    private X_C_RfQ? m_rfq;

    /// <summary>Lines (the absent <c>MRfQResponseLine</c> model is replaced by the generated record).</summary>
    private X_C_RfQResponseLine[]? m_lines;

    /// <summary>
    /// Standard Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="C_RfQResponse_ID">id.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQResponse(IDictionary<string, object?> ctx, int C_RfQResponse_ID, string? trxName)
        : base(ctx, C_RfQResponse_ID, trxName)
    {
        if (C_RfQResponse_ID == 0)
        {
            IsComplete = "N"; //	setIsComplete (false)
            IsSelectedWinner = "N"; //	setIsSelectedWinner (false)
            IsSelfService = "N"; //	setIsSelfService (false)
            Price = 0m; //	setPrice (Env.ZERO)
            Processed = "N"; //	setProcessed(false)
            Processing = "N"; //	setProcessing(false)
        }
    }

    /// <summary>
    /// Load Constructor.
    /// </summary>
    /// <param name="ctx">context.</param>
    /// <param name="rs">result set.</param>
    /// <param name="trxName">transaction.</param>
    public MRfQResponse(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    }

    /// <summary>
    /// Parent constructor from an RfQ topic subscriber (Java <c>MRfQResponse(MRfQ, MRfQTopicSubscriber)</c>).
    /// </summary>
    /// <param name="rfq">rfq.</param>
    /// <param name="subscriber">topic subscriber.</param>
    public MRfQResponse(MRfQ rfq, MRfQTopicSubscriber subscriber)
        : this(rfq, subscriber, subscriber.C_BPartner_ID, subscriber.C_BPartner_Location_ID,
            subscriber.AD_User_ID)
    {
    }

    /// <summary>
    /// Parent constructor from a business partner (Java <c>MRfQResponse(MRfQ, MBPartner)</c>).
    /// </summary>
    /// <param name="rfq">rfq.</param>
    /// <param name="partner">business partner.</param>
    public MRfQResponse(MRfQ rfq, MBPartner partner)
        : this(rfq, null, partner.C_BPartner_ID, partner.GetPrimaryC_BPartner_Location_ID(),
            partner.GetPrimaryAD_User_ID())
    {
    }

    /// <summary>
    /// Parent constructor: seeds the response (and one response line per active RfQ line, filtered by the
    /// subscriber's "only" list) from the RfQ. Saved automatically when lines are created.
    /// Port of Java <c>MRfQResponse(MRfQ, MRfQTopicSubscriber, int, int, int)</c>.
    /// </summary>
    /// <param name="rfq">rfq.</param>
    /// <param name="subscriber">optional subscriber.</param>
    /// <param name="bpId">business partner.</param>
    /// <param name="bpLocationId">business partner location.</param>
    /// <param name="adUserId">business partner user.</param>
    public MRfQResponse(MRfQ rfq, MRfQTopicSubscriber? subscriber,
        int bpId, int bpLocationId, int adUserId)
        : base(rfq.GetCtx(), 0, rfq.Get_TrxName())
    {
        SetClientOrg(rfq);
        Set_ValueOfColumn("C_RfQ_ID", rfq.C_RfQ_ID);
        C_Currency_ID = rfq.C_Currency_ID;
        Set_ValueOfColumn("Name", rfq.Get_ValueAsString(rfq.GetColumnIndex("Name")));
        m_rfq = rfq;
        //	Subscriber info
        C_BPartner_ID = bpId;
        C_BPartner_Location_ID = bpLocationId;
        Set_ValueOfColumn("AD_User_ID", adUserId);

        //	Create Lines
        foreach (var line in rfq.GetLines())
        {
            if (line.IsActive != "Y")
            {
                continue;
            }

            //	Product on "Only" list
            if (subscriber is not null
                && !subscriber.IsIncluded(line.M_Product_ID))
            {
                continue;
            }

            //
            if (GetID() == 0)	//	save Response
            {
                SaveEx();
            }

            _ = new MRfQResponseLine(this, line);
            //	line is not saved (dumped) if there are no Qtys
        }
    }

    /// <summary>
    /// Get Response Lines.
    /// </summary>
    /// <param name="requery">requery.</param>
    /// <returns>array of Response Lines.</returns>
    /// <remarks>Java returns <c>MRfQResponseLine[]</c>; the absent model is replaced by the generated
    /// <see cref="X_C_RfQResponseLine"/> record (Java's SQL, active filter and transaction names are kept).</remarks>
    public X_C_RfQResponseLine[] GetLines(bool requery)
    {
        if (m_lines is not null && !requery)
        {
            foreach (var cachedLine in m_lines)
            {
                cachedLine.Set_TrxName(Get_TrxName());
            }

            return m_lines;
        }

        var list = new List<X_C_RfQResponseLine>();
        const string Sql = "SELECT * FROM C_RfQResponseLine "
                           + "WHERE C_RfQResponse_ID=? AND IsActive='Y'";
        try
        {
            //	Java closes the statement explicitly; the ported SqlStatement is IDisposable and is disposed here.
            using var statement = DB.PrepareStatement(Sql, null, Get_TrxName());
            using var reader = statement.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new X_C_RfQResponseLine(GetCtx(), reader, Get_TrxName()));
            }
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "getLines", e);
        }

        m_lines = [.. list];
        return m_lines;
    }

    /// <summary>
    /// Get Response Lines (no requery).
    /// </summary>
    /// <returns>array of Response Lines.</returns>
    public X_C_RfQResponseLine[] GetLines() => GetLines(false);

    /// <summary>
    /// Get RfQ.
    /// </summary>
    /// <returns>rfq.</returns>
    /// <remarks>Java caches an <c>MRfQ</c>; that model is absent, so the <c>C_RfQ</c> row is loaded as the generated
    /// <see cref="X_C_RfQ"/> record by key (the same record, without Java's <c>CCache</c>).</remarks>
    public X_C_RfQ GetRfQ()
    {
        m_rfq ??= new X_C_RfQ(GetCtx(), C_RfQ_ID, Get_TrxName());
        return m_rfq;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("MRfQResponse[");
        sb.Append(GetID())
            .Append(",Complete=").Append(IsComplete == "Y")
            .Append(",Winner=").Append(IsSelectedWinner == "Y")
            .Append("]");
        return sb.ToString();
    }

    /// <summary>
    /// Create PDF.
    /// </summary>
    /// <returns>File or null.</returns>
    public FileInfo? CreatePDF() => CreatePDF(null);

    /// <summary>
    /// Create PDF file.
    /// </summary>
    /// <param name="file">output file (Java's <c>ReportEngine.getPDF(File)</c> target).</param>
    /// <returns>File or null.</returns>
    /// <remarks>The ported <see cref="ReportEngine.GetPDF()"/> takes no target and throws
    /// <see cref="NotSupportedException"/> (the layout/PDF engine is not ported); the argument is therefore not used and is
    /// kept only for the Java signature.</remarks>
    public FileInfo? CreatePDF(FileInfo? file)
    {
        var re = ReportEngine.Get(GetCtx(), ReportEngine.RFQ, C_RfQResponse_ID);
        if (re is null)
        {
            return null;
        }

        return re.GetPDF();
    }

    /// <summary>
    /// Check if Response is Complete.
    /// </summary>
    /// <returns>null if complete - error message otherwise.</returns>
    /// <remarks>
    /// The Java name is kept verbatim (lower-case <c>c</c>): the generated <see cref="X_C_RfQResponse"/> exposes the
    /// <c>CheckComplete</c> button column as the <c>CheckComplete</c> property, and a Pascal-named method would hide
    /// (CS0108) — and thereby make unusable — that column property. Keeping Java's case makes both members distinct, the
    /// same convention <c>MInvoice</c>/<c>MOrder</c> document for <c>getGrandTotal</c>/<c>setProcessed</c>/<c>isSOTrx</c>.
    /// </remarks>
    public string? checkComplete()
    {
        if (IsComplete == "Y")
        {
            IsComplete = "N";
        }

        var rfq = GetRfQ();

        //	Is RfQ Total valid
        var error = CheckQuoteTotalAmtOnly(rfq);
        if (!global::Compiere.Util.Util.IsEmpty(error))
        {
            return error;
        }

        //	Do we have Total Amount ?
        if (rfq.IsQuoteTotalAmt == "Y" || IsQuoteTotalAmtOnly(rfq))
        {
            var amt = Price;
            if (amt is null || amt <= 0m)
            {
                return "No Total Amount";
            }
        }

        //	Do we have an amount/qty for all lines
        if (IsQuoteAllLines(rfq))
        {
            var lines = GetLines(false);
            foreach (var line in lines)
            {
                if (line.IsActive != "Y")
                {
                    return "Line " + GetRfQLine(line.C_RfQLine_ID).Line
                           + ": Not Active";
                }

                var validAmt = false;
                var qtys = GetQtys(line);
                foreach (var qty in qtys)
                {
                    if (qty.IsActive != "Y")
                    {
                        continue;
                    }

                    var amt = GetNetAmt(qty);
                    if (amt is not null && amt > 0m)
                    {
                        validAmt = true;
                        break;
                    }
                }

                if (!validAmt)
                {
                    return "Line " + GetRfQLine(line.C_RfQLine_ID).Line
                           + ": No Amount";
                }
            }
        }

        //	Do we have an amount for all line qtys
        if (rfq.IsQuoteAllQty == "Y")
        {
            var allQtyLines = GetLines(false);
            foreach (var allQtyLine in allQtyLines)
            {
                var allQtys = GetQtys(allQtyLine);
                foreach (var allQty in allQtys)
                {
                    if (allQty.IsActive != "Y")
                    {
                        return "Line " + GetRfQLine(allQtyLine.C_RfQLine_ID).Line
                               + " Qty=" + GetRfQLineQty(allQty.C_RfQLineQty_ID).Qty
                               + ": Not Active";
                    }

                    var allQtyAmt = GetNetAmt(allQty);
                    if (allQtyAmt is null || allQtyAmt <= 0m)
                    {
                        return "Line " + GetRfQLine(allQtyLine.C_RfQLine_ID).Line
                               + " Qty=" + GetRfQLineQty(allQty.C_RfQLineQty_ID).Qty
                               + ": No Amount";
                    }
                }
            }
        }

        IsComplete = "Y";
        return null;
    }

    /// <summary>
    /// Is Quote Total Amt Only.
    /// </summary>
    /// <returns>true if only Total.</returns>
    public bool IsQuoteTotalAmtOnly() => IsQuoteTotalAmtOnly(GetRfQ());

    /// <summary>
    /// Send the RfQ to the response's business partner through the notification queue and stamp the invitation date.
    /// Port of Java <c>sendRfQ()</c>.
    /// </summary>
    /// <returns>true when the notification was queued.</returns>
    /// <remarks>
    /// <para><b>Java → C# substitutions</b>: <c>ReportEngine.get(ctx, RFQ, id)</c> → the ported
    /// <see cref="ReportEngine.Get(IDictionary{string,object?},int,int)"/>; <c>notifier.addAttachment(File, name)</c> →
    /// <see cref="DefaultNotifier.AddAttachment(FileInfo?,string?)"/>.</para>
    /// <para><b>Documented gaps</b>: (1) <see cref="ReportEngine.GetPDF()"/> throws
    /// <see cref="NotSupportedException"/> because the layout/PDF engine is not ported, so the PDF attachment is skipped
    /// (the notification itself is still queued with subject and body) — the same PDF gap documented on
    /// <see cref="CreatePDF()"/>; (2) the ported <see cref="MRole"/> has no <c>GetSupervisor()</c> accessor, so the
    /// supervisor recipient is read from the generated <c>AD_Role.Supervisor_ID</c> column, which is the same id Java's
    /// accessor returns.</para>
    /// </remarks>
    public bool SendRfQ()
    {
        var role = new MRole(GetCtx(), Env.GetAD_Role_ID(GetCtx()), Get_TrxName());
        //	Get instance for notifier
        //	(Java casts the QueueLoader result to DefaultNotifier; the ported DefaultNotifier is a standalone
        //	class with the same fluent API, so it is constructed directly — the substitution the ported
        //	PaySelectionSendRemittance/InvoicePrint/DunningPrint use.)
        var notifier = new DefaultNotifier()
            .WithQueueTypeId(MADQueueType.GetByQueueType(GetCtx(),
                DefaultNotifier.QUEUETYPE_DefaultNotifier, Get_TrxName())?.GetID() ?? 0)
            .WithContext(Env.GetCtx())
            .WithTransactionName(Get_TrxName());
        var rfq = GetRfQ();
        //	Prepare message
        var message = rfq.Get_ValueAsString(rfq.GetColumnIndex("Description"));
        var help = rfq.Get_ValueAsString(rfq.GetColumnIndex("Help"));
        if (string.IsNullOrEmpty(message))
        {
            message = help;
        }
        else if (help is not null)
        {
            message += "\n" + help;
        }

        if (message is null)
        {
            message = Get_ValueAsString(GetColumnIndex("Name"));
        }

        //	Send notification to queue
        notifier
            .ClearMessage()
            .WithApplicationType(DefaultNotifier.DefaultNotificationType_UserDefined)
            .WithUserId(Env.GetAD_User_ID(GetCtx()))
            .WithText(message)
            .AddRecipient(AD_User_ID)
            .WithDescription(Msg.ParseTranslation(GetCtx(), "@C_RfQ_ID@: ") + ToString())
            .WithEntity(this);
        //	Attachment with name
        var reportEngine = ReportEngine.Get(GetCtx(), ReportEngine.RFQ, GetID());
        if (reportEngine is not null)
        {
            try
            {
                var pdf = reportEngine.GetPDF();
                if (pdf is not null)
                {
                    notifier.AddAttachment(pdf, reportEngine.GetName());
                }
            }
            catch (NotSupportedException)
            {
                //	PDF rendering is not ported (see the remarks).
            }
        }

        //	Sender and recipient
        var supervisorId = role.Get_ValueAsInt(role.GetColumnIndex("Supervisor_ID"));
        if (supervisorId > 0)
        {
            notifier.AddRecipient(supervisorId);
        }

        notifier.AddToQueue();
        //	Save
        DateInvited = DateTime.Now;
        SaveEx();
        return true;
    }

    /// <summary>
    /// Before Save.
    /// </summary>
    /// <param name="newRecord">new.</param>
    /// <returns>true.</returns>
    protected override bool BeforeSave(bool newRecord)
    {
        //	Calculate Complete Date (also used to verify)
        if (DateWorkStart is not null && DeliveryDays != 0)
        {
            DateWorkComplete = TimeUtil.AddDays(DateWorkStart, DeliveryDays);
        }
        //	Calculate Delivery Days
        else if (DateWorkStart is not null && DeliveryDays == 0 && DateWorkComplete is not null)
        {
            DeliveryDays = TimeUtil.GetDaysBetween(DateWorkStart, DateWorkComplete);
        }
        //	Calculate Start Date
        else if (DateWorkStart is null && DeliveryDays != 0 && DateWorkComplete is not null)
        {
            DateWorkStart = TimeUtil.AddDays(DateWorkComplete, DeliveryDays * -1);
        }

        return true;
    }

    // ---------------------------------------------------------------- substitutes for the absent RfQ models

    /// <summary>
    /// Is the quote type "total amount only" (Java <c>MRfQ.isQuoteTotalAmtOnly</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>true if the quote type is <c>T</c>.</returns>
    private static bool IsQuoteTotalAmtOnly(X_C_RfQ rfq)
        => string.Equals(QUOTETYPE_QuoteTotalOnly, rfq.QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is the quote type "all lines" (Java <c>MRfQ.isQuoteAllLines</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>true if the quote type is <c>A</c>.</returns>
    private static bool IsQuoteAllLines(X_C_RfQ rfq)
        => string.Equals(QUOTETYPE_QuoteAllLines, rfq.QuoteType, StringComparison.Ordinal);

    /// <summary>
    /// Is "Quote Total Amt Only" valid (Java <c>MRfQ.checkQuoteTotalAmtOnly</c>).
    /// </summary>
    /// <param name="rfq">RfQ row.</param>
    /// <returns>null or error message.</returns>
    /// <remarks>Java walks <c>MRfQ.getLines()</c> and <c>MRfQLine.getQtys()</c>; both models are absent, so the same two
    /// queries are issued through <see cref="Query"/> over the generated <see cref="X_C_RfQLine"/>/
    /// <see cref="X_C_RfQLineQty"/> rows (same conditions and ordering, active records only).</remarks>
    /// <summary>
    /// Is "Quote Total Amt Only" valid for this response's RfQ (the Java call is
    /// <c>getRfQ().checkQuoteTotalAmtOnly()</c>).
    /// </summary>
    /// <returns>error message or null.</returns>
    public string? CheckQuoteTotalAmtOnly() => CheckQuoteTotalAmtOnly(GetRfQ());

    private static string? CheckQuoteTotalAmtOnly(X_C_RfQ rfq)
    {
        if (!IsQuoteTotalAmtOnly(rfq))
        {
            return null;
        }

        //	Need to check Line Qty
        var lines = new Query(rfq.GetCtx(), X_C_RfQLine.Table_Name, X_C_RfQLine.COLUMNNAME_C_RfQ_ID + "=?",
                rfq.Get_TrxName())
            .SetParameters(rfq.C_RfQ_ID)
            .SetOnlyActiveRecords(true)
            .SetOrderBy(X_C_RfQLine.COLUMNNAME_Line)
            .List<X_C_RfQLine>();
        foreach (var line in lines)
        {
            var qtys = GetRfQLineQtys(rfq, line.C_RfQLine_ID);
            if (qtys.Length > 1)
            {
                Log.Warning("isQuoteTotalAmtOnlyValid - #" + qtys.Length + " - " + line);
                return "@Line@ " + line.Line
                       + ": #@C_RfQLineQty@=" + qtys.Length + " - @IsQuoteTotalAmt@";
            }
        }

        return null;
    }

    /// <summary>
    /// The quantities of an RfQ line (Java <c>MRfQLine.getQtys</c>).
    /// </summary>
    /// <param name="rfq">RfQ row (context and transaction).</param>
    /// <param name="cRfQLine_ID">RfQ line.</param>
    /// <returns>the quantity rows.</returns>
    private static X_C_RfQLineQty[] GetRfQLineQtys(X_C_RfQ rfq, int cRfQLine_ID)
    {
        return
        [
            .. new Query(rfq.GetCtx(), X_C_RfQLineQty.Table_Name, X_C_RfQLineQty.COLUMNNAME_C_RfQLine_ID + "=?",
                    rfq.Get_TrxName())
                .SetParameters(cRfQLine_ID)
                .SetOnlyActiveRecords(true)
                .List<X_C_RfQLineQty>()
        ];
    }

    /// <summary>
    /// The quantities of a response line (Java <c>MRfQResponseLine.getQtys(false)</c>).
    /// </summary>
    /// <param name="line">response line.</param>
    /// <returns>the quantity rows.</returns>
    private X_C_RfQResponseLineQty[] GetQtys(X_C_RfQResponseLine line)
    {
        return
        [
            .. new Query(GetCtx(), X_C_RfQResponseLineQty.Table_Name,
                    X_C_RfQResponseLineQty.COLUMNNAME_C_RfQResponseLine_ID + "=?", Get_TrxName())
                .SetParameters(line.C_RfQResponseLine_ID)
                .SetOnlyActiveRecords(true)
                .List<X_C_RfQResponseLineQty>()
        ];
    }

    /// <summary>
    /// The RfQ line of a response line (Java <c>MRfQResponseLine.getRfQLine()</c>).
    /// </summary>
    /// <param name="cRfQLine_ID">RfQ line.</param>
    /// <returns>the RfQ line row.</returns>
    private X_C_RfQLine GetRfQLine(int cRfQLine_ID) => new(GetCtx(), cRfQLine_ID, Get_TrxName());

    /// <summary>
    /// The RfQ line quantity of a response quantity (Java <c>MRfQResponseLineQty.getRfQLineQty()</c>).
    /// </summary>
    /// <param name="cRfQLineQty_ID">RfQ line quantity.</param>
    /// <returns>the RfQ line quantity row.</returns>
    private X_C_RfQLineQty GetRfQLineQty(int cRfQLineQty_ID) => new(GetCtx(), cRfQLineQty_ID, Get_TrxName());

    /// <summary>
    /// Get Net Amt (price minus discount in %) (Java <c>MRfQResponseLineQty.getNetAmt</c>).
    /// </summary>
    /// <param name="qty">response quantity row.</param>
    /// <returns>net amount or null.</returns>
    private static decimal? GetNetAmt(X_C_RfQResponseLineQty qty)
    {
        if (qty.Price is not { } price || price == 0m)
        {
            return null;
        }

        //
        if (qty.Discount is not { } discount || discount == 0m)
        {
            return price;
        }

        //	Calculate
        //	double result = price.doubleValue() * (100.0 - discount.doubleValue()) / 100.0;
        var factor = 100m - discount;
        return Math.Round(price * factor / 100m, 2, MidpointRounding.AwayFromZero);
    }
}
