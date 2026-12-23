using Adempiere.Util;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Report;

/// <summary>
/// Financial Report engine that, after the standard financial report has filled <c>T_Report</c>, hands the report to the
/// JasperReports process associated with the <c>PA_Report</c> definition.
/// Port of <c>org.compiere.report.FinReportJasper</c> (113 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; Java package <c>org.compiere.report</c> → C#
/// namespace <see cref="Compiere.Report"/> (the namespace of the ported <c>Compiere\Report\FinReport.cs</c>), so it
/// belongs in <c>Compiere\Report\FinReportJasper.cs</c> after the lead relocates it.</para>
/// <para><b>Jasper render gap (deliberate, no invented report/PDF library).</b> The Java class does no rendering itself:
/// it runs <c>super.doIt()</c> to fill <c>T_Report</c>, assembles the sub-process invocation (a <c>MProcess</c> from
/// <c>PA_Report.JasperProcess_ID</c>, an <c>MPInstance</c>, the parameter array including
/// <c>T_Report_AD_PInstance_ID</c>, and a <c>ProcessInfo</c> with preview) and calls
/// <c>ProcessUtil.startJavaProcess</c>. The rendering is performed by the JVM class
/// <c>ProcessUtil.JASPER_STARTER_CLASS</c> (<c>org.compiere.jr.report.ReportStarter</c>), i.e. JasperReports: a
/// <c>.jrxml</c> compiled against <c>T_Report</c> and rendered, server-side, into PDF/HTML/XLS depending on
/// <c>AD_Process</c> settings. Neither the JasperReports library nor the ReportStarter class exists in this port, and
/// no report/PDF library is invented here (the precedent of the ported <see cref="Adempiere.Pdf.SmjPdfReport"/>, which
/// replaces iText with a text document: no binary PDF writer is fabricated). Unlike that report, this class has not
/// even a layout model of its own to render as text - the layout is the external <c>.jrxml</c> and the engine that
/// reads it is absent - so the port stops exactly where the JVM hand-off would happen. The ported
/// <see cref="ProcessUtil.StartJavaProcess(IDictionary{string, object?}, ProcessInfo, Trx?)"/> is still called with the
/// fully assembled <see cref="ProcessInfo"/>: it cannot resolve <c>ReportStarter</c>, returns <see langword="false"/>
/// and records "No Instance for ..." in the process summary (<c>MProcess.JasperReport</c> still identifies the process
/// as Jasper, so the Java branch selection itself is reproduced). No PDF and no report file is produced. This is the
/// complete, precise render gap; everything before the hand-off is ported line for line.</para>
/// <para><b>Export-format selection:</b> the Java class selects no format itself. The only output-related flag it sets is
/// <c>poInfo.setPrintPreview(true)</c> (ported as <see cref="ProcessInfo.SetPrintPreview"/>); the actual format
/// (PDF/HTML/XLS/...) is chosen by the Jasper sub-process from <c>AD_Process</c>/<c>PA_Report</c> configuration and from
/// the <c>.jrxml</c> itself. That selection therefore lives entirely inside the absent Jasper engine and is part of the
/// render gap below - the port assembles and passes every input the selection depends on (the process definition, the
/// preview flag, the <c>T_Report</c> instance parameter), but cannot execute the selection or the rendering.</para>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.util.ArrayList&lt;ProcessInfoParameter&gt;</c> → <see cref="List{T}"/>; <c>list.toArray(pars)</c> →
/// <see cref="List{T}.ToArray"/>.</item>
/// <item><c>Integer.valueOf(getAD_PInstance_ID())</c> → the boxed <see cref="int"/> (a nullable <see cref="object"/>
/// argument), same value.</item>
/// <item><c>MReport.getJasperProcess_ID()</c> → the generated <see cref="Adempiere.Core.Domains.Models.X_PA_Report.JasperProcess_ID"/>
/// property inherited by <see cref="MReport"/>; <c>MProcess.getName()</c>/<c>getAD_Process_ID()</c> →
/// <see cref="Adempiere.Core.Domains.Models.X_AD_Process.Name"/>/<see cref="Adempiere.Core.Domains.Models.X_AD_Process.AD_Process_ID"/>;
/// <c>MPInstance.getAD_PInstance_ID()</c> → <see cref="Adempiere.Core.Domains.Models.X_AD_PInstance.AD_PInstance_ID"/>.
/// <c>saveEx()</c> → <see cref="PO.SaveEx()"/>.</item>
/// <item><c>Trx.get(get_TrxName(), true)</c> → <see cref="Trx.Get(string?, bool)"/> (the <c>true</c> is Java's
/// <c>createNew</c>); <c>trx.commit()</c> → <see cref="Trx.Commit()"/>.</item>
/// <item><c>DB.prepareCall(sql)</c> → <see cref="DB.PrepareStatement(string, string?)"/> opened from the default
/// (auto-commit) connection, the same connection Java's parameter-less <c>prepareCall</c> obtains; Java's
/// <c>cstmt.setInt(1, getAD_PInstance_ID())</c> becomes the positional parameter array and
/// <c>cstmt.executeUpdate()</c>/<c>cstmt.close()</c> the statement's <see cref="SqlStatement.ExecuteUpdate"/> and
/// <c>using</c> scope. Java's "ro??" note about a read-only/updatable cursor has no ADO.NET counterpart and is
/// irrelevant for a <c>CallableStatement</c>.</item>
/// <item><c>log.log(Level.SEVERE, sql, e)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/> with
/// <see cref="LogLevel.Severe"/>; <c>e.getLocalizedMessage()</c> → <see cref="Exception.Message"/>.</item>
/// <item><c>ProcessUtil.startJavaProcess(getCtx(), poInfo, trx)</c> → the ported
/// <see cref="ProcessUtil.StartJavaProcess(IDictionary{string, object?}, ProcessInfo, Trx?)"/>; Java ignores its
/// <c>boolean</c> result and so does the port.</item>
/// <item><c>throws Exception</c> on <c>doIt</c> is not declared (C# has no checked exceptions); the members can still
/// throw exactly where Java throws.</item>
/// </list>
/// <para>Omitted members: none of the Java members is dropped - the single private field <c>m_report</c> and the single
/// overridden <c>doIt</c> are both carried. The two Java comments that only describe TODO/dead work
/// ("allow java class preprocess if the classname &lt;&gt; ProcessUtil.JASPER_STARTER_CLASS") are kept as comments.</para>
/// </remarks>
public class FinReportJasper : FinReport
{
    /// <summary>Report definition (Java <c>m_report</c>).</summary>
    private MReport? m_report = null;

    /// <summary>
    /// Perform process.
    /// </summary>
    /// <returns>Message to be translated (the message of the standard financial report).</returns>
    protected override string? DoIt()
    {
        //	Call the normal FinReport to fill the T_Report table
        var finReportMsg = base.DoIt();

        //	Now invoke the associated jasper report (must report on the T_Report table)
        var list = new List<ProcessInfoParameter>();

        //	Copy the list of parameters from the financial report
        var oldpara = GetParameter();
        for (var i = 0; i < oldpara.Length; i++)
        {
            list.Add(oldpara[i]);
        }

        //	and add the T_Report_AD_PInstance_ID parameter
        list.Add(new ProcessInfoParameter("T_Report_AD_PInstance_ID", GetAD_PInstance_ID(), null, null, null));
        var pars = list.ToArray();

        //	Load Report Definition
        m_report = new MReport(GetCtx(), GetRecord_ID(), Get_TrxName());

        var proc = new MProcess(GetCtx(), m_report.JasperProcess_ID, Get_TrxName());
        var instance = new MPInstance(proc, GetRecord_ID());
        instance.SaveEx();
        var poInfo = new ProcessInfo(proc.Name, proc.AD_Process_ID);
        poInfo.SetParameter(pars);
        poInfo.SetRecord_ID(GetRecord_ID());
        poInfo.SetAD_Process_ID(proc.AD_Process_ID);
        poInfo.SetAD_PInstance_ID(instance.AD_PInstance_ID);
        poInfo.SetPrintPreview(true);

        //	need to commit in order to allow jasper to view the data
        var trx = Trx.Get(Get_TrxName() ?? "", true)!;
        trx.Commit();

        //	CarlosRuiz - globalqss - allow procedure preprocess
        if (proc.ProcedureName is not null && proc.ProcedureName.Length > 0)
        {
            //	execute on this thread/connection
            var sql = "{call " + proc.ProcedureName + "(?)}";
            try
            {
                //	Java: DB.prepareCall(sql); cstmt.setInt(1, getAD_PInstance_ID()); cstmt.executeUpdate(); cstmt.close();
                using var cstmt = DB.PrepareStatement(sql, new object?[] { GetAD_PInstance_ID() });
                cstmt.ExecuteUpdate();
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, sql, e);
                poInfo.SetSummary(Msg.GetMsg(Env.GetCtx(), "ProcessRunError") + " " + e.Message);
            }
        }

        //	TODO - allow java class preprocess if the classname <> ProcessUtil.JASPER_STARTER_CLASS

        //	Java: ProcessUtil.startJavaProcess(getCtx(), poInfo, trx). The ported runner cannot resolve the Jasper
        //	ReportStarter class (see the type remarks); it returns false and records "No Instance for ...".
        ProcessUtil.StartJavaProcess(GetCtx(), poInfo, trx);

        return finReportMsg;
    } //	DoIt
} //	FinReportJasper
