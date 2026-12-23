using System.Data.Common;
using System.Net;
using System.Text;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Issue Report Model.
/// Port of <c>org.compiere.model.MIssue</c> (556 Java lines), Java package <c>org.compiere.model</c>
/// → C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para>Java → C# substitutions:</para>
/// <list type="bullet">
/// <item><description><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>java.sql.ResultSet</c> → <see cref="DbDataReader"/>;
/// <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>serialVersionUID</c> is omitted.</description></item>
/// <item><description><b>LogRecord</b>: <c>java.util.logging.LogRecord</c> is not part of the .NET framework; the port
/// carries the same data in <see cref="Compiere.Util.LogRecord"/> (the stand-in that
/// <see cref="CLogErrorBuffer"/> already consumes), so the Java constructor is ported against it. Java's
/// <c>Throwable.getStackTrace()</c>/<c>StackTraceElement</c> and <c>printStackTrace</c> have no counterpart; as in
/// <see cref="CLogErrorBuffer.CreateIssue"/> the frames are read from <see cref="Exception.StackTrace"/> text, the
/// source class/method and the line number are taken from the first matching frame text (the .NET trace does not expose
/// the Java frame objects, so <c>LineNo</c> is left at 0), and the full stack trace is
/// <see cref="Exception.ToString"/> (which, like Java's <c>printStackTrace</c>, contains message and frames).</description></item>
/// <item><description><b>MSystem</b> (not ported): the system record is loaded exactly as <c>MSystem.get</c> loads it
/// (<c>Query(AD_System).orderBy(AD_System_ID).firstOnly()</c>) and represented by the generated
/// <see cref="X_AD_System"/> row; <c>isAutoErrorReport()</c> is the generated flag accessor
/// (<see cref="PO.Get_ValueAsBoolean(string)"/>). <c>system.getStatisticsInfo(true)</c>/<c>getProfileInfo(true)</c>
/// build live runtime statistics in Java and are not available from the row; that branch of <see cref="Init"/> is
/// therefore a documented GAP.</description></item>
/// <item><description><b>Adempiere system information</b>: <c>Adempiere.DATE_VERSION</c>, <c>getOSInfo</c>,
/// <c>getJavaInfo</c> and <c>getImplementationVersion</c> are not part of the ported <see cref="Compiere.Adempiere"/>
/// (which only keeps the name/copyright/home members). The four corresponding assignments of <see cref="Init"/> are
/// documented GAPs instead of invented values. <c>InetAddress.getLocalHost().toString()</c> (host name plus address) is
/// reproduced with <see cref="Dns.GetHostName"/> (host name only; no address lookup).</description></item>
/// <item><description><b>PO accessors</b>: the columns the Java generated class exposes with getter <em>and</em> setter
/// have both here; the getter-only generated columns (<c>Name</c>, <c>UserName</c>, <c>DBAddress</c>, <c>ReleaseNo</c>,
/// <c>DatabaseInfo</c>, <c>Local_Host</c>, <c>Record_ID</c>, <c>Processed</c>) are written through the public
/// <see cref="PO.Set_ValueOfColumn"/> escape hatch, which is exactly what the Java <c>set_Value...</c> calls do. The
/// truncating Java overrides <c>setIssueSummary</c>/<c>setStackTrace</c>/<c>setErrorTrace</c>/<c>setComments</c>/
/// <c>setResponseText</c> cannot override a C# property, so they are exposed as <c>Set*</c> methods (same names the Java
/// overrides had) and every use inside this class goes through them.</description></item>
/// <item><description><b>Omitted members</b> (documented, not portable): <c>create(Properties, String hexInput)</c> and the
/// <c>MIssue(Properties, HashMap&lt;String,String&gt;)</c> constructor rely on Java object serialization
/// (<c>ObjectInputStream</c>) and on <c>PO.load(HashMap)</c>, neither of which exists in the port; <c>report()</c> returns
/// <c>"-"</c> unconditionally in Java (<c>if (true) return "-";</c>), so its network code and its private
/// <c>readResponse</c> helper are unreachable and omitted together with the <c>DELIMITER</c> constant they use.</description></item>
/// </list>
/// </remarks>
public class MIssue : X_AD_Issue
{
    /// <summary>Logger (Java <c>s_log</c>).</summary>
    private static readonly CLogger s_log = CLogger.GetCLogger(typeof(MIssue));

    /// <summary>Length of Info Fields (Java <c>INFOLENGTH</c>).</summary>
    private const int INFOLENGTH = 2000;

    /// <summary>Value of the Java generated <c>X_AD_Issue.SYSTEMSTATUS_Evaluation</c> constant.</summary>
    private const string SYSTEMSTATUS_Evaluation = "E";

    /// <summary>Create and report issue.</summary>
    /// <param name="record">Log record.</param>
    /// <returns>Reported issue or <see langword="null"/>.</returns>
    /// <remarks>Java <c>create(LogRecord)</c>. The absent <c>MSystem</c> is the <see cref="X_AD_System"/> row, see the
    /// type remarks.</remarks>
    public static MIssue? Create(LogRecord record)
    {
        s_log.Config(record.Message ?? "");
        var system = GetSystem(Env.GetCtx());
        if (!DB.IsConnected()
            || system is null
            || !system.Get_ValueAsBoolean(X_AD_System.COLUMNNAME_IsAutoErrorReport))
        {
            return null;
        }

        //
        var issue = new MIssue(record);
        var error = issue.Report();
        issue.SaveEx();
        if (error is not null)
        {
            return null;
        }

        return issue;
    } //	create

    /// <summary>Standard Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="adIssueId">Issue.</param>
    /// <param name="trxName">Transaction.</param>
    public MIssue(IDictionary<string, object?> ctx, int adIssueId, string? trxName)
        : base(ctx, adIssueId, trxName)
    {
        if (adIssueId == 0)
        {
            Set_ValueOfColumn(COLUMNNAME_Processed, "N"); // Java: setProcessed(false)
            SystemStatus = SYSTEMSTATUS_Evaluation;
            try
            {
                Init(ctx);
            }
            catch (Exception)
            {
                // Java: e.getStackTrace(); (the result is discarded, so nothing is logged here either)
            }
        }
    } //	MIssue

    /// <summary>Load Constructor.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="rs">Result set.</param>
    /// <param name="trxName">Transaction.</param>
    public MIssue(IDictionary<string, object?> ctx, DbDataReader rs, string? trxName)
        : base(ctx, rs, trxName)
    {
    } //	MIssue

    /// <summary>Log Record Constructor.</summary>
    /// <param name="record">Log record.</param>
    public MIssue(LogRecord record)
        : this(Env.GetCtx(), 0, null)
    {
        var summary = record.Message;
        SourceClassName = record.SourceClassName;
        SourceMethodName = record.SourceMethodName;
        LoggerName = record.LoggerName;
        if (record.Thrown is { } thrown)
        {
            if (summary is not null && summary.Length > 0)
            {
                summary = thrown + " " + summary;
            }

            if (summary is null || summary.Length == 0)
            {
                summary = thrown.ToString();
            }

            //
            var error = new StringBuilder();
            var trace = thrown.StackTrace?.Split(["\r\n", "\n"], StringSplitOptions.None) ?? [];
            var count = 0;
            for (var i = 0; i < trace.Length; i++)
            {
                var element = trace[i].Trim();
                if (element.Contains("adempiere", StringComparison.OrdinalIgnoreCase))
                {
                    error.Append(element).Append('\n');
                    if (count == 0)
                    {
                        var paren = element.IndexOf('(');
                        var source = paren != -1 ? element[..paren] : element;
                        var at = source.IndexOf(" at ", StringComparison.Ordinal);
                        if (at != -1)
                        {
                            source = source[(at + 4)..];
                        }

                        SourceClassName = source.Trim();
                        LineNo = 0; // Java: element.getLineNumber(); the .NET trace text carries no frame object
                    }

                    count++;
                }

                if (count > 5 || error.Length > 2000)
                {
                    break;
                }
            }

            SetErrorTrace(error.ToString());
            //	Stack
            SetStackTrace(thrown.ToString());
        }

        if (summary is null || summary.Length == 0)
        {
            summary = "??";
        }

        SetIssueSummary(summary);
        Set_ValueOfColumn(COLUMNNAME_Record_ID, 1);
    } //	MIssue

    /// <summary>Initialize.</summary>
    /// <param name="ctx">Context.</param>
    /// <remarks>GAP: the <c>Adempiere.DATE_VERSION</c>/<c>getOSInfo</c>/<c>getJavaInfo</c>/
    /// <c>getImplementationVersion</c> values and the live <c>getStatisticsInfo(true)</c>/<c>getProfileInfo(true)</c>
    /// branch are not ported (see the type remarks); every other assignment of the Java body is kept.</remarks>
    private void Init(IDictionary<string, object?> ctx)
    {
        var system = GetSystem(ctx);
        if (system is null)
        {
            return;
        }

        Set_ValueOfColumn(COLUMNNAME_Name, system.Name);
        Set_ValueOfColumn(COLUMNNAME_UserName, system.UserName);
        Set_ValueOfColumn(COLUMNNAME_DBAddress, system.DBAddress);
        SystemStatus = system.SystemStatus;
        Set_ValueOfColumn(COLUMNNAME_ReleaseNo, system.ReleaseNo); //	DB
        //	GAP: setVersion(Adempiere.DATE_VERSION); - the ported Compiere.Adempiere has no DATE_VERSION.
        Set_ValueOfColumn(COLUMNNAME_DatabaseInfo, DB.GetDatabaseInfo());
        //	GAP: setOperatingSystemInfo(Adempiere.getOSInfo()); - not part of the ported Compiere.Adempiere.
        //	GAP: setJavaInfo(Adempiere.getJavaInfo()); - not part of the ported Compiere.Adempiere.
        //	GAP: setReleaseTag(Adempiere.getImplementationVersion()); - not part of the ported Compiere.Adempiere.
        Set_ValueOfColumn(COLUMNNAME_Local_Host, Dns.GetHostName());
        if (system.Get_ValueAsBoolean(X_AD_System.COLUMNNAME_IsAllowStatistics))
        {
            //	GAP: setStatisticsInfo(system.getStatisticsInfo(true)) and setProfileInfo(system.getProfileInfo(true))
            //	build live runtime statistics in the absent MSystem; they are not available from the AD_System row.
        }
    } //	init

    /// <summary>Set Issue Summary. Truncate it to 2000 char.</summary>
    /// <param name="issueSummary">Summary.</param>
    public void SetIssueSummary(string? issueSummary)
    {
        if (issueSummary is null)
        {
            return;
        }

        issueSummary = issueSummary.Replace("java.lang.", "", StringComparison.Ordinal);
        issueSummary = issueSummary.Replace("java.sql.", "", StringComparison.Ordinal);
        if (issueSummary.Length > INFOLENGTH)
        {
            issueSummary = issueSummary[..(INFOLENGTH - 1)];
        }

        IssueSummary = issueSummary;
    } //	setIssueSummary

    /// <summary>Set Stack Trace. Truncate it to 2000 char.</summary>
    /// <param name="stackTrace">Trace.</param>
    public void SetStackTrace(string? stackTrace)
    {
        if (stackTrace is null)
        {
            return;
        }

        stackTrace = stackTrace.Replace("java.lang.", "", StringComparison.Ordinal);
        stackTrace = stackTrace.Replace("java.sql.", "", StringComparison.Ordinal);
        if (stackTrace.Length > INFOLENGTH)
        {
            stackTrace = stackTrace[..(INFOLENGTH - 1)];
        }

        StackTrace = stackTrace;
    } //	setStackTrace

    /// <summary>Set Error Trace. Truncate it to 2000 char.</summary>
    /// <param name="errorTrace">Trace.</param>
    public void SetErrorTrace(string? errorTrace)
    {
        if (errorTrace is null)
        {
            return;
        }

        errorTrace = errorTrace.Replace("java.lang.", "", StringComparison.Ordinal);
        errorTrace = errorTrace.Replace("java.sql.", "", StringComparison.Ordinal);
        if (errorTrace.Length > INFOLENGTH)
        {
            errorTrace = errorTrace[..(INFOLENGTH - 1)];
        }

        ErrorTrace = errorTrace;
    } //	setErrorTrace

    /// <summary>Add Comments.</summary>
    /// <param name="comments">Comments.</param>
    public void AddComments(string? comments)
    {
        if (comments is null || comments.Length == 0)
        {
            return;
        }

        var old = Comments;
        if (old is null || old.Length == 0)
        {
            SetComments(comments);
        }
        else if (!old.Equals(comments, StringComparison.Ordinal)
                 && old.IndexOf(comments, StringComparison.Ordinal) == -1) //	 something new
        {
            SetComments(comments + " | " + old);
        }
    } //	addComments

    /// <summary>Set Comments. Truncate it to 2000 char.</summary>
    /// <param name="comments">Comments.</param>
    public void SetComments(string? comments)
    {
        if (comments is null)
        {
            return;
        }

        if (comments.Length > INFOLENGTH)
        {
            comments = comments[..(INFOLENGTH - 1)];
        }

        Comments = comments;
    } //	setComments

    /// <summary>Set ResponseText. Truncate it to 2000 char.</summary>
    /// <param name="responseText">Response text.</param>
    public void SetResponseText(string? responseText)
    {
        if (responseText is null)
        {
            return;
        }

        if (responseText.Length > INFOLENGTH)
        {
            responseText = responseText[..(INFOLENGTH - 1)];
        }

        //	The generated ResponseText column is getter-only, so the value is written like Java's set_Value call.
        Set_ValueOfColumn(COLUMNNAME_ResponseText, responseText);
    } //	setResponseText

    /// <summary>Process Request.</summary>
    /// <returns>Answer.</returns>
    /// <remarks>GAP: the Java body first calls <c>MIssueProject.get(this)</c> (which also sets the asset),
    /// <c>MIssueSystem.get(this)</c> and <c>MIssueUser.get(this)</c>; none of the three model classes is ported, so only
    /// the answer creation is kept.</remarks>
    public string Process()
    {
        //	MIssueProject.get(this);	//	sets also Asset  - GAP: not ported
        //	MIssueSystem.get(this);   - GAP: not ported
        //	MIssueUser.get(this);     - GAP: not ported
        //
        //	setR_IssueKnown_ID(0);
        //	setR_Request_ID(0);
        return CreateAnswer();
    } //	process

    /// <summary>Create Answer to send to User.</summary>
    /// <returns>Answer.</returns>
    public string CreateAnswer()
    {
        var sb = new StringBuilder();
        if (A_Asset_ID != 0)
        {
            sb.Append("Sign up for support at http://www.adempiere.org to receive answers.");
        }
        else
        {
            if (R_IssueKnown_ID != 0)
            {
                sb.Append("Known Issue\n");
            }

            if (R_Request_ID != 0)
            {
                sb.Append("Request: ")
                    .Append(GetRequest()?.DocumentNo)
                    .Append("\n");
            }
        }

        return sb.ToString();
    } //	createAnswer

    /// <summary>Get Request.</summary>
    /// <returns>Request or <see langword="null"/>.</returns>
    public X_R_Request? GetRequest()
    {
        if (R_Request_ID == 0)
        {
            return null;
        }

        return new X_R_Request(GetCtx(), R_Request_ID, null);
    } //	getRequestDocumentNo

    /// <summary>Get Request Document No.</summary>
    /// <returns>Request Document No.</returns>
    public string GetRequestDocumentNo()
    {
        if (R_Request_ID == 0)
        {
            return "";
        }

        var r = GetRequest()!;
        //	Java returns getDocumentNo() as-is; the C# accessor is nullable, so the empty string stands in for null
        //	(the column is mandatory).
        return r.DocumentNo ?? "";
    } //	getRequestDocumentNo

    /// <summary>Get System Status.</summary>
    /// <returns>System status.</returns>
    public string GetSystemStatus()
    {
        var s = SystemStatus;
        if (s is null || s.Length == 0)
        {
            s = SYSTEMSTATUS_Evaluation;
        }

        return s;
    } //	getSystemStatus

    /// <summary>Report/Update Issue.</summary>
    /// <returns>Error message.</returns>
    /// <remarks>Java's body starts with <c>if (true) return "-";</c>; the remaining network code (including the private
    /// <c>readResponse</c> helper and the <c>DELIMITER</c> constant) is unreachable in Java and is omitted here.</remarks>
    public string? Report()
    {
        return "-";
    } //	report

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new StringBuilder("MIssue[");
        sb.Append(GetID())
            .Append("-").Append(IssueSummary)
            .Append(",Record=").Append(Record_ID)
            .Append("]");
        return sb.ToString();
    } //	toString

    /// <summary>Returns the system record (Java <c>MSystem.get(ctx)</c>, whose body is this Query).</summary>
    /// <param name="ctx">Context.</param>
    /// <returns>The system row, or <see langword="null"/>.</returns>
    /// <remarks><c>MSystem</c> is not ported; its query and the generated <see cref="X_AD_System"/> row are used.</remarks>
    private static X_AD_System? GetSystem(IDictionary<string, object?> ctx)
        => new Query(ctx, X_AD_System.Table_Name, null, null)
            .SetOrderBy(X_AD_System.COLUMNNAME_AD_System_ID)
            .First<X_AD_System>();
}
