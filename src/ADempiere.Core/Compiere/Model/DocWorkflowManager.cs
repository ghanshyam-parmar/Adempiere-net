using System.Text;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Compiere.Model;

/// <summary>
/// Document Workflow Manager.
/// Line-for-line port of <c>org.compiere.wf.DocWorkflowManager</c> (215 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage19</c>; the <c>Stage*</c> folders are excluded from
/// compilation. Java package <c>org.compiere.wf</c> → C# namespace <see cref="Compiere.Model"/> (the namespace of the
/// already-ported workflow classes; the <see cref="DocWorkflowMgr"/> interface itself is ported in
/// <c>Compiere\Model\Stage17</c> and has the same namespace).</para>
/// <para><b>Java → C# substitutions</b> (house rules): <c>java.sql.PreparedStatement</c> →
/// <see cref="SqlStatement"/> via <see cref="DB.PrepareStatement(string, IReadOnlyList{object?}?, string?, int)"/>;
/// <c>ResultSet</c> → <see cref="System.Data.Common.DbDataReader"/>; <c>rs.next()</c> → <c>rs.Read()</c>;
/// <c>ResultSet</c>/<c>PreparedStatement</c> are declared with <c>using</c> instead of Java's <c>finally
/// DB.close(...)</c>; <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>ProcessInfo</c> stays
/// <see cref="ProcessInfo"/>; <c>document.getCtx()</c>/<c>getAD_Client_ID()</c>/<c>get_TrxName()</c>/<c>get_ID()</c>/
/// <c>get_TableName()</c>/<c>get_Table_ID()</c>/<c>get_KeyColumns()</c> → <see cref="PO.GetCtx"/>/
/// <see cref="PO.GetAD_Client_ID"/>/<see cref="PO.Get_TrxName"/>/<see cref="PO.GetID"/>/<see cref="PO.Get_TableName"/>/
/// <see cref="PO.Get_Table_ID"/>/<see cref="PO.Get_KeyColumns"/>; <c>wf.getName()</c>/<c>getDocValueLogic()</c> →
/// the generated <see cref="Compiere.Model.Wf.MWorkflow"/> properties <c>Name</c>/<c>DocValueLogic</c>;
/// <c>Env.getAD_User_ID(ctx)</c> → <see cref="Env.GetAD_User_ID(IDictionary{string,object?}?)"/>;
/// <c>pi.setAD_User_ID/setAD_Client_ID/setTransactionName</c> →
/// <see cref="ProcessInfo.SetAD_User_ID(int)"/>/<see cref="ProcessInfo.SetAD_Client_ID(int)"/>/
/// <see cref="ProcessInfo.SetTransactionName(string?)"/>; <c>Evaluator.evaluateLogic</c> →
/// <see cref="Evaluator.EvaluateLogic(Evaluatee,string?)"/> (<see cref="PO"/> implements <see cref="Evaluatee"/>);
/// <c>Msg</c> is not used by this class; <c>log</c> is the static <see cref="CLogger"/> like Java's
/// <c>CLogger.getCLogger(DocWorkflowManager.class)</c>; <c>log.severe/fine/config</c> →
/// <see cref="CLogger.Severe(string)"/>/<see cref="CLogger.Fine(string)"/>/<see cref="CLogger.Config(string)"/>;
/// <c>log.log(Level.SEVERE, message, throwable)</c> → <see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</para>
/// <para><b>Documented gaps</b> (absent ported members):</para>
/// <list type="bullet">
/// <item><description>The Java static initializer <c>static { PO.setDocWorkflowMgr(get()); }</c> cannot be ported:
/// the port's <see cref="PO"/> has no <c>setDocWorkflowMgr</c>/<c>getDocWorkflowMgr</c> hook. The static
/// constructor is therefore omitted; callers obtain the manager through <see cref="Get"/> instead.</description></item>
/// <item><description><c>MWorkflow.start(ProcessInfo)</c> is a documented gap of the ported
/// <see cref="MWorkflow"/> (Java 707-773): it needs <c>MWFProcess.getActivities</c>/<c>startWork</c>, which the
/// parallel <see cref="MWFProcess"/> port defers. The port creates the same workflow process instance with
/// the <see cref="MWFProcess"/> constructor - the construction/validation half of Java <c>start</c>, the same
/// substitution <c>ProcessUtil.StartWorkFlow</c> uses - and treats a non-null instance as "started". The workflow is
/// therefore created but not advanced; a runtime error in the constructor is logged and treated like Java's
/// <c>start()</c> returning <see langword="null"/>.</description></item>
/// </list>
/// <para><b>Omitted</b>: <c>serialVersionUID</c> (no Java serialization); <c>throws Exception</c> has no C#
/// counterpart (the private helper catches <see cref="Exception"/>, which is what Java's catch does).</para>
/// </remarks>
public class DocWorkflowManager : DocWorkflowMgr
{
    /// <summary>
    /// Get Document Workflow Manager.
    /// </summary>
    /// <returns>mgr.</returns>
    public static DocWorkflowManager Get()
    {
        s_mgr ??= new DocWorkflowManager();
        return s_mgr;
    }   //	get

    //	Java: static { PO.setDocWorkflowMgr(get()); } - the port's PO has no doc-workflow-manager hook (documented gap).

    /// <summary>Document Workflow Manager.</summary>
    private static DocWorkflowManager? s_mgr;

    /// <summary>Logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(DocWorkflowManager));

    /// <summary>
    /// Doc Workflow Manager.
    /// </summary>
    private DocWorkflowManager()
    {
        //	Java calls super() here; there is no base-class work to do in the port.
        if (s_mgr is null)
        {
            s_mgr = this;
        }
    }   //	DocWorkflowManager

    /// <summary>Number of documents handled.</summary>
    private int m_noCalled;

    /// <summary>Number of workflows started.</summary>
    private int m_noStarted;

    /// <summary>
    /// Process Document Value Workflow.
    /// </summary>
    /// <param name="document">document.</param>
    /// <param name="AD_Table_ID">table.</param>
    /// <returns>true if WF started.</returns>
    public bool Process(PO document, int AD_Table_ID)
    {
        m_noCalled++;
        var wfs = MWorkflow.GetDocValue(document.GetCtx(),
            document.GetAD_Client_ID(), AD_Table_ID
            , document.Get_TrxName() // Bug 1568766 Trx should be kept all along the road
        );
        if (wfs is null || wfs.Length == 0)
        {
            return false;
        }

        var started = false;
        for (var i = 0; i < wfs.Length; i++)
        {
            var wf = wfs[i];
            //	We have a Document Workflow
            var logic = wf.DocValueLogic;
            if (global::Compiere.Util.Util.IsEmpty(logic))
            {
                log.Severe("Workflow has no Logic - " + wf.Name);
                continue;
            }

            //	Re-check: Document must be same Client as workflow
            if (wf.GetAD_Client_ID() != document.GetAD_Client_ID())
            {
                continue;
            }

            //	Check Logic
            var sql = logic!.StartsWith("SQL=", StringComparison.Ordinal);
            if (sql && !TestStart(wf, document))
            {
                log.Fine("SQL Logic evaluated to false (" + logic + ")");
                continue;
            }

            if (!sql && !Evaluator.EvaluateLogic(document, logic))
            {
                log.Fine("Logic evaluated to false (" + logic + ")");
                continue;
            }

            //	Start Workflow
            log.Fine(logic);
            const int AD_Process_ID = 305;		//	HARDCODED
            var pi = new ProcessInfo(wf.Name, AD_Process_ID,
                AD_Table_ID, document.GetID());
            pi.SetAD_User_ID(Env.GetAD_User_ID(document.GetCtx()));
            pi.SetAD_Client_ID(document.GetAD_Client_ID());
            pi.SetTransactionName(document.Get_TrxName());
            //
            // Java: if (wf.start(pi) != null). MWorkflow.start is a documented gap; the MWFProcess constructor
            // performs the same construction/validation (see the type remarks).
            MWFProcess? workflowProcess;
            try
            {
                workflowProcess = new MWFProcess(wf, pi);
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "start", e);
                workflowProcess = null;
            }

            if (workflowProcess is not null)
            {
                log.Config(wf.Name ?? string.Empty);
                m_noStarted++;
                started = true;
            }
        }

        return started;
    }   //	process

    /// <summary>
    /// Test Start condition.
    /// </summary>
    /// <param name="wf">workflow.</param>
    /// <param name="document">document.</param>
    /// <returns>true if WF should be started.</returns>
    private bool TestStart(MWorkflow wf, PO document)
    {
        var retValue = false;
        var logic = wf.DocValueLogic!;
        logic = logic[4..];		//	"SQL="
        //
        var tableName = document.Get_TableName();
        var keyColumns = document.Get_KeyColumns();
        if (keyColumns.Length != 1)
        {
            log.Severe("Tables with more then one key column not supported - "
                + tableName + " = " + keyColumns.Length);
            return false;
        }

        var keyColumn = keyColumns[0];
        var sql = new StringBuilder("SELECT ")
            .Append(keyColumn).Append(" FROM ").Append(tableName)
            .Append(" WHERE AD_Client_ID=? AND ")		//	#1
                .Append(keyColumn).Append("=? AND ")	//	#2
            .Append(logic)
        //	Duplicate Open Workflow test
            .Append(" AND NOT EXISTS (SELECT * FROM AD_WF_Process wfp ")
                .Append("WHERE wfp.AD_Table_ID=? AND wfp.Record_ID=")	//	#3
                .Append(tableName).Append(".").Append(keyColumn)
                .Append(" AND wfp.AD_Workflow_ID=?")	//	#4
                .Append(" AND SUBSTR(wfp.WFState,1,1)='O')");
        try
        {
            using var pstmt = DB.PrepareStatement(sql.ToString(),
                new object?[]
                {
                    wf.GetAD_Client_ID(),
                    document.GetID(),
                    document.Get_Table_ID(),
                    wf.AD_Workflow_ID
                }, document.Get_TrxName());
            using var rs = pstmt.ExecuteReader();
            if (rs.Read())
            {
                retValue = true;
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "Logic=" + logic
                + " - SQL=" + sql, e);
        }

        return retValue;
    }   //	testStart

    /// <summary>
    /// String Representation.
    /// </summary>
    /// <returns>info.</returns>
    public override string ToString()
    {
        var sb = new StringBuilder("DocWorkflowManager[");
        sb.Append("Called=").Append(m_noCalled)
            .Append(",Stated=").Append(m_noStarted)
            .Append("]");
        return sb.ToString();
    }   //	toString
}   //	DocWorkflowManager
