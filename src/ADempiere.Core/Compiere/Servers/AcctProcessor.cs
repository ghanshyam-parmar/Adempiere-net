using Compiere.Acct;
using Compiere.Model;
using Compiere.Model.Acct.Core;
using Compiere.Util;

namespace Compiere.Servers;

/// <summary>
/// Accounting processor: posts the unposted documents of the accounting schemas of an <c>C_AcctProcessor</c> row.
/// Port of <c>org.compiere.server.AcctProcessor</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b> Java keeps an <c>MAcctSchemaProvider</c> field and posts through
/// <c>SessionPoster.withAccountingSchemas(...).post()</c>; the port does the same with the ported <see cref="MAcctSchemaProvider"/> and
/// <see cref="SessionPoster"/>. <c>java.util.Properties ctx</c> â†’ <see cref="IDictionary{TKey,TValue}"/> of <c>string, object?</c>.</para>
/// </remarks>
public class AcctProcessor : AdempiereServer
{
    /// <summary>The accounting schema provider (Java <c>provider</c>).</summary>
    private readonly MAcctSchemaProvider m_provider = new();

    /// <summary>The posting session (Java <c>sessionPoster</c>).</summary>
    private readonly SessionPoster m_sessionPoster = new();

    /// <summary>The dictionary row (Java <c>model</c>).</summary>
    private readonly MAcctProcessor m_model;

    /// <summary>Last summary (Java <c>summary</c>).</summary>
    private string m_summary = "Just initialized ";

    /// <summary>Creates the accounting processor for its dictionary row (Java <c>AcctProcessor(MAcctProcessor)</c>).</summary>
    /// <param name="model">the <c>C_AcctProcessor</c> row.</param>
    public AcctProcessor(MAcctProcessor model)
        : base(model.Name)
    {
        m_model = model;
        SetProcessor(model);
        //	Java: super(model, 30) - 30 second delay.
        SetSleepSeconds(30);
    }

    /// <summary>The dictionary row (port-only accessor).</summary>
    public MAcctProcessor GetModel() => m_model;

    /// <summary>The accounting schema provider (Java <c>getAcctSchemaProvider</c>).</summary>
    public MAcctSchemaProvider GetAcctSchemaProvider() => m_provider;

    /// <summary>The posting session (Java <c>getSessionPoster</c>).</summary>
    public SessionPoster GetSessionPoster() => m_sessionPoster;

    /// <inheritdoc />
    public override string? GetProcessorName() => m_model.Name;

    /// <inheritdoc />
    public override bool CanDoWork()
    {
        var dateNextRun = m_model.GetDateNextRun(true);
        return dateNextRun is null || DateTime.Now >= dateNextRun.Value;
    }

    /// <inheritdoc />
    public override bool DoWork()
    {
        var results = m_sessionPoster
            .WithAccountingSchemas(GetAcctSchemas())
            .Post();
        UpdateLog(results);
        return true;
    }

    /// <summary>The server info line (Java <c>getServerInfo</c>).</summary>
    public string GetServerInfo() => "#" + GetWorkCount() + " - Last=" + m_summary;

    /// <summary>The accounting schemas of the row's client and schema (Java <c>getAcctSchemas</c>).</summary>
    private MAcctSchema[] GetAcctSchemas()
        => m_provider.GetAcctSchemas(Env.GetCtx(), m_model.AD_Client_ID, m_model.C_AcctSchema_ID, null);

    /// <summary>Records the run summary and the log row (Java <c>updateLog</c>).</summary>
    /// <param name="results">the posting summary.</param>
    private void UpdateLog(string? results)
    {
        m_summary = results ?? string.Empty;
        var deletedLogs = m_model.DeleteLog();
        m_summary += " Logs deleted=" + deletedLogs;
        var log = new MAcctProcessorLog(m_model, m_summary, null);
        log.Reference = "#" + GetWorkCount() + " - " + TimeUtil.FormatElapsed(GetStart());
        log.SaveEx();
    }

    /// <inheritdoc />
    public override string ToString() => "AcctProcessor[" + m_model.Name + ", " + GetStatistics() + "]";
}