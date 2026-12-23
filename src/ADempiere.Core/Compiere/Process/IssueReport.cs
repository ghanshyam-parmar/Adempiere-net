using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Compiere.Process;

/// <summary>
/// Report System Issue.
/// Port of <c>org.compiere.process.IssueReport</c> (65 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> -&gt; <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> -&gt; <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>log.info(...)</c> -&gt; <see cref="CLogger.Info(string)"/> on the inherited process logger.</item>
/// <item><c>MSystem.get(getCtx()).isAutoErrorReport()</c>: the generated flag is a Y/N text column, so it is read with
/// <see cref="PO.Get_ValueAsBoolean(string)"/> and <see cref="X_AD_System.COLUMNNAME_IsAutoErrorReport"/>, following
/// the ported <c>MIssue.Create</c>; the C# <see cref="MSystem.Get"/> additionally returns <see langword="null"/> when
/// no <c>AD_System</c> row exists, which is treated as "reporting disabled" (the Java getter cannot return
/// <see langword="null"/>).</item>
/// <item><c>new MIssue(...)</c>, <c>get_ID()</c>, <c>report()</c>, <c>save()</c> and <c>getRequestDocumentNo()</c>
/// -&gt; the ported <see cref="MIssue"/> constructor, <see cref="PO.GetID"/>, <see cref="MIssue.Report"/>,
/// <see cref="PO.Save()"/> and <see cref="MIssue.GetRequestDocumentNo"/>.</item>
/// <item><c>AdempiereSystemError</c> is not ported as a separate type (project convention); the failures are thrown as
/// <see cref="AdempiereException"/> with the same messages.</item>
/// <item>The Java <c>throws Exception</c> declaration has no C# counterpart (no checked exceptions).</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c> (no Java serialization).</para>
/// </remarks>
public class IssueReport : SvrProcess
{
    /// <summary>Issue to report.</summary>
    private int m_AD_Issue_ID;

    /// <summary>Prepare.</summary>
    protected override void Prepare()
    {
        m_AD_Issue_ID = GetRecord_ID();
    }

    /// <summary>Do It.</summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("AD_Issue_ID=" + m_AD_Issue_ID);
        var system = MSystem.Get(GetCtx());
        if (system is null || !system.Get_ValueAsBoolean(X_AD_System.COLUMNNAME_IsAutoErrorReport))
        {
            return "NOT reported - Enable Error Reporting in Window System";
        }

        //
        var issue = new MIssue(GetCtx(), m_AD_Issue_ID, Get_TrxName());
        if (issue.GetID() == 0)
        {
            return "No Issue to report - ID=" + m_AD_Issue_ID;
        }

        //
        var error = issue.Report();
        if (error is not null)
        {
            throw new AdempiereException(error);
        }

        if (issue.Save())
        {
            return "Issue Reported: " + issue.GetRequestDocumentNo();
        }

        throw new AdempiereException("Issue Not Saved");
    }
}   //	IssueReport
