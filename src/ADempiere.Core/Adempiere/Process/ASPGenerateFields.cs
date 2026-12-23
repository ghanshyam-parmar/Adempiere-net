using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Process;
using Compiere.Model.Wf;
using Compiere.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate ASP fields for a window.
/// Port of <c>org.adempiere.process.ASPGenerateFields</c> (189 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into the compile-isolated staging folder <c>Adempiere\Process\Staging</c>, which is
/// excluded from <c>ADempiere.Core.csproj</c> compilation until integration.</para>
/// <para><b>Language mappings</b>: the Java enhanced <c>for (ProcessInfoParameter para : getParameter())</c> is kept as
/// a <c>foreach</c> over <see cref="SvrProcess.GetParameter"/>; <c>addLog(String)</c> →
/// <see cref="SvrProcess.AddLog(string?)"/>; <c>log.info</c> → <see cref="CLogger.Info"/>; <c>save()</c> →
/// <see cref="PO.Save()"/> (the boolean is tested, as in Java); <c>getRecord_ID()</c> → <see cref="SvrProcess.GetRecord_ID"/>.</para>
/// <para><b>Generated columns</b>: <c>ASP_Status</c> is the generated property with a setter. The generated foreign-key
/// columns of the <c>ASP_*</c> rows (<c>ASP_Tab_ID</c>, <c>AD_Field_ID</c>, <c>ASP_Level_ID</c>, <c>AD_Process_ID</c>,
/// <c>ASP_Process_ID</c>, <c>AD_Process_Para_ID</c>, <c>AD_Workflow_ID</c>) are getter-only in the port, so the Java
/// <c>set*</c> calls are written through the public <see cref="PO.Set_ValueOfColumn(string?, object?)"/> with the
/// generated column-name constants - the same column write, not a cross-instance <c>Set_ValueNoCheck</c>.</para>
/// <para><b>Substitution</b>: <c>asptab.getASP_Window().getASP_Level_ID()</c> - the ported <see cref="X_ASP_Tab"/> has no
/// relation accessor, so the related <see cref="X_ASP_Window"/> row is loaded by <c>ASP_Window_ID</c> and its
/// <c>ASP_Level_ID</c> read, which is the same lookup Java's generated accessor performs.</para>
/// <para><b>Unused-local removal</b>: Java declares <c>X_ASP_Process aspProcess = null</c> and, when the row already
/// exists, assigns a freshly loaded row to it, but the variable is never read afterwards. The load has no side effect and
/// the port may not keep unused locals, so only the creating branch remains; the existing row's id is read with the same
/// follow-up query, exactly as Java does.</para>
/// </remarks>
public class ASPGenerateFields : SvrProcess
{
    /// <summary>ASP status.</summary>
    private string? p_ASP_Status;

    /// <summary>ASP level id, read from the ASP window of the tab.</summary>
    private int p_ASP_Level_ID;

    /// <summary>Number of fields created.</summary>
    private int noFields = 0;

    /// <summary>Number of processes created.</summary>
    private int noProcesses = 0;

    /// <summary>Number of process parameters created.</summary>
    private int noParameters = 0;

    /// <summary>Number of workflows created.</summary>
    private int noWorkflows = 0;

    /// <summary>ASP tab id of the process record.</summary>
    private int p_ASP_Tab_ID;

    /// <summary>
    /// Prepare.
    /// </summary>
    protected override void Prepare()
    {
        foreach (var para in GetParameter())
        {
            var name = para.GetParameterName();
            if (para.GetParameter() is null)
            {
                //	Nothing to do
            }
            else if ("ASP_Status".Equals(name))
            {
                p_ASP_Status = para.GetParameterAsString();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }

        p_ASP_Tab_ID = GetRecord_ID();
    }

    /// <summary>
    /// Generate the ASP fields, processes, parameters and workflows.
    /// </summary>
    /// <returns>Info.</returns>
    protected override string? DoIt()
    {
        log.Info("ASP_Status=" + p_ASP_Status
                                 + ", ASP_Tab_ID=" + p_ASP_Tab_ID
        );

        var asptab = new X_ASP_Tab(GetCtx(), p_ASP_Tab_ID, Get_TrxName());
        p_ASP_Level_ID = new X_ASP_Window(GetCtx(), asptab.ASP_Window_ID, Get_TrxName()).ASP_Level_ID;

        // tabs
        var tab = new MTab(GetCtx(), asptab.AD_Tab_ID, Get_TrxName());
        // fields
        foreach (var field in tab.GetFields(true, Get_TrxName()))
        {
            if (DB.GetSQLValue(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM ASP_Field WHERE ASP_Tab_ID = ? AND AD_Field_ID = ?",
                    p_ASP_Tab_ID, field.AD_Field_ID) < 1)
            {
                var aspField = new X_ASP_Field(GetCtx(), 0, Get_TrxName());
                aspField.Set_ValueOfColumn(X_ASP_Field.COLUMNNAME_ASP_Tab_ID, p_ASP_Tab_ID);
                aspField.Set_ValueOfColumn(X_ASP_Field.COLUMNNAME_AD_Field_ID, field.AD_Field_ID);
                aspField.ASP_Status = p_ASP_Status;
                if (aspField.Save())
                {
                    noFields++;
                }
            }

            // verify if a field is a button and assign permission to the corresponding process
            var column = MColumn.Get(GetCtx(), field.AD_Column_ID);
            if (column.GetAD_Reference_ID() == DisplayType.Button)
            {
                var columnProcessId = column.Get_ValueAsInt(column.GetColumnIndex("AD_Process_ID"));
                if (columnProcessId > 0)
                {
                    GenerateProcess(columnProcessId);
                }
            }
        }

        if (noFields > 0)
        {
            AddLog("Field " + noFields);
        }
        if (noProcesses > 0)
        {
            AddLog("Process " + noProcesses);
        }
        if (noParameters > 0)
        {
            AddLog("Process Parameter " + noParameters);
        }
        if (noWorkflows > 0)
        {
            AddLog("Workflow " + noWorkflows);
        }

        return "@OK@";
    }

    /// <summary>
    /// Adds the ASP process (and its parameters) of the button process.
    /// </summary>
    /// <param name="p_AD_Process_ID">Process id.</param>
    private void GenerateProcess(int p_AD_Process_ID)
    {
        // Add Process and Parameters
        var process = new MProcess(GetCtx(), p_AD_Process_ID, Get_TrxName());
        var asp_process_id = DB.GetSQLValueEx(Get_TrxName(),
            "SELECT COUNT(*) FROM ASP_Process WHERE ASP_Level_ID = ? AND AD_Process_ID = ?",
            p_ASP_Level_ID, process.AD_Process_ID);
        if (asp_process_id < 1)
        {
            var aspProcess = new X_ASP_Process(GetCtx(), 0, Get_TrxName());
            aspProcess.Set_ValueOfColumn(X_ASP_Process.COLUMNNAME_ASP_Level_ID, p_ASP_Level_ID);
            aspProcess.Set_ValueOfColumn(X_ASP_Process.COLUMNNAME_AD_Process_ID, process.AD_Process_ID);
            aspProcess.ASP_Status = p_ASP_Status;
            if (aspProcess.Save())
            {
                noProcesses++;
                asp_process_id = aspProcess.ASP_Process_ID;
            }
        }

        // parameters
        foreach (var processpara in process.GetParameters())
        {
            if (DB.GetSQLValueEx(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM ASP_Process_Para WHERE ASP_Process_ID = ? AND AD_Process_Para_ID = ?",
                    asp_process_id, processpara.AD_Process_Para_ID) < 1)
            {
                var aspProcess_Para = new X_ASP_Process_Para(GetCtx(), 0, Get_TrxName());
                aspProcess_Para.Set_ValueOfColumn(X_ASP_Process_Para.COLUMNNAME_ASP_Process_ID, asp_process_id);
                aspProcess_Para.Set_ValueOfColumn(X_ASP_Process_Para.COLUMNNAME_AD_Process_Para_ID,
                    processpara.AD_Process_Para_ID);
                aspProcess_Para.ASP_Status = p_ASP_Status;
                if (aspProcess_Para.Save())
                {
                    noParameters++;
                }
            }
        }

        if (process.AD_Workflow_ID > 0)
        {
            GenerateWorkflow(process.AD_Workflow_ID);
        }
    }

    /// <summary>
    /// Adds the ASP workflow of the button process.
    /// </summary>
    /// <param name="p_AD_Workflow_ID">Workflow id.</param>
    private void GenerateWorkflow(int p_AD_Workflow_ID)
    {
        // Add Workflow and Nodes
        var workflow = new MWorkflow(GetCtx(), p_AD_Workflow_ID, Get_TrxName());
        if (DB.GetSQLValueEx(
                Get_TrxName(),
                "SELECT COUNT(*) FROM ASP_Workflow WHERE ASP_Level_ID = ? AND AD_Workflow_ID = ?",
                p_ASP_Level_ID, workflow.AD_Workflow_ID) < 1)
        {
            var aspWorkflow = new X_ASP_Workflow(GetCtx(), 0, Get_TrxName());
            aspWorkflow.Set_ValueOfColumn(X_ASP_Workflow.COLUMNNAME_ASP_Level_ID, p_ASP_Level_ID);
            aspWorkflow.Set_ValueOfColumn(X_ASP_Workflow.COLUMNNAME_AD_Workflow_ID, workflow.AD_Workflow_ID);
            aspWorkflow.ASP_Status = p_ASP_Status;
            if (aspWorkflow.Save())
            {
                noWorkflows++;
            }
        }
    }
}
