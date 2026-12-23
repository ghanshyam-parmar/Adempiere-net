using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Model.Wf;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Generate ASP entries for a level.
/// Line-for-line port of <c>org.adempiere.process.ASPGenerateLevel</c> (335 Java lines); Java package
/// <c>org.adempiere.process</c> → C# namespace <c>Adempiere.Process</c>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere.Process.Stage4</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere/Process/Stage4/**</c> from compilation, so this file is staged rather than built. Its generated base
/// class <see cref="ASPGenerateLevelAbstract"/> is staged in the same folder (the Java class extends it; no other port
/// declares it).</para>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>?;
/// <c>Enumeration&lt;?&gt;</c> + <c>hasMoreElements()</c>/<c>nextElement()</c> →
/// <see cref="MTreeNode.PreorderEnumeration"/> iterated with <c>foreach</c> (the C# port returns
/// <see cref="IEnumerable{T}"/>, so no cast to <see cref="MTreeNode"/> is needed).</item>
/// <item><c>SvrProcess.getCtx/getAD_Client_ID/get_TrxName/getParameterAsInt/getRecord_ID/getTable_ID</c> →
/// <c>SvrProcess.GetCtx()</c>, <c>SvrProcess.GetAD_Client_ID()</c>, <c>SvrProcess.Get_TrxName()</c>,
/// <c>SvrProcess.GetParameterAsInt(name)</c>, <c>SvrProcess.GetRecord_ID()</c> and <c>SvrProcess.GetTable_ID()</c>.
/// <c>log.info</c> → <c>log.Info</c>, <c>addLog</c> → <c>SvrProcess.AddLog(string)</c>.</item>
/// <item><c>new MTree(ctx, AD_Tree_ID, true, true, null, trxName)</c> → the six-argument <c>MTree</c> constructor;
/// Java <c>thisTree.getRoot().findNode(menuId)</c> → <c>MTree.GetRoot()</c> plus <c>MTreeNode.FindNode(int)</c> with the
/// null-forgiving operator on the root, because Java dereferences <c>getRoot()</c> directly there.</item>
/// <item><c>window.getTabs(true, trxName)</c>: Java returns <c>List&lt;MTab&gt;</c>, but the ported
/// <see cref="MWindow.GetTabs"/> reads the <c>AD_Tab</c> rows through <see cref="Query"/> and returns the generated
/// <c>X_AD_Tab</c> array (its type remarks say <c>MTab</c> was not ported when it was written; <see cref="MTab"/> does
/// exist in the port now). Each row is therefore wrapped with
/// <c>new MTab(ctx, row.AD_Tab_ID, trxName)</c> before <see cref="MTab.GetFields"/>, which loads the same record the
/// Java iterator held; the extra row load per tab is the only difference.</item>
/// <item><c>MColumn.get(ctx, id)</c> → <see cref="MColumn.Get"/>; <c>DisplayType.Button</c> →
/// <see cref="DisplayType.Button"/>; <c>MMenu.ACTION_*</c> constants are unchanged.</item>
/// <item><b>Generated <c>X_ASP_*</c> setters</b>: the C# domain generator emits settable properties only for the flag
/// and list columns; the Java foreign-key setters (<c>setASP_Level_ID</c>, <c>setAD_Window_ID</c>, …) have no property.
/// The port writes those columns with the public <c>PO.Set_ValueOfColumn(string, object?)</c>, which is the
/// cross-instance setter used by the already-ported ASP code (see <c>ASPUtil</c>), and keeps the generated
/// <c>ASP_Status</c> property for the list column.</item>
/// <item><c>save()</c>/<c>saveEx()</c> → <c>PO.Save()</c>/<c>PO.SaveEx()</c>; <c>AllFields</c> is a
/// flag column, so the Java boolean setter is expressed as <c>"Y"</c>/<c>"N"</c> (the generated Java setter writes the
/// same values).</item>
/// <item><c>DB.getSQLValueEx(trxName, sql, params)</c> → <c>DB.GetSQLValueEx(trxName, sql, params)</c>;
/// the SQL text is byte-for-byte the Java text.</item>
/// <item>Java declares the locals <c>aspWindow</c>/<c>aspProcess</c> outside their branches but only reads them in the
/// branch that creates the record; the <c>else</c> branch loads the existing row into a local that is never read. The
/// port scopes those locals to the creation branch and omits the read-only <c>else</c> load (it loads a record and
/// discards it - no observable behaviour, not even a save).</item>
/// <item><c>java.io.Serializable</c>, <c>serialVersionUID</c>, and any desktop UI toolkit types: not used by this
/// class.</item>
/// </list>
/// <para><b>Absent models used by this class</b>: none - <c>MClientInfo</c>, <c>MTree</c>, <c>MTreeNode</c>,
/// <c>MMenu</c>, <c>MWindow</c>, <c>MTab</c>, <c>MField</c>, <c>MColumn</c>, <c>MProcess</c>, <c>MProcessPara</c>,
/// <c>MForm</c>, <c>MTask</c>, <c>MWorkflow</c> and <c>MBrowse</c> are all ported, and the <c>X_ASP_*</c> rows are the
/// generated domain models.</para>
/// </remarks>
public class ASPGenerateLevel : ASPGenerateLevelAbstract
{
    private int noWindows = 0;
    private int noTabs = 0;
    private int noFields = 0;
    private int noProcesses = 0;
    private int noParameters = 0;
    private int noForms = 0;
    private int noBrowses = 0;
    private int noTasks = 0;
    private int noWorkflows = 0;
    private int menuId = 0;

    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetTable_ID() == I_AD_Menu.Table_ID)
        {
            menuId = GetRecord_ID();
        }
        else if (GetTable_ID() == I_ASP_Level.Table_ID)
        {
            menuId = GetParameterAsInt(I_AD_Menu.COLUMNNAME_AD_Menu_ID);
            SetLevelId(GetRecord_ID());
        }
    }

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Info message (<c>@OK@</c>).</returns>
    protected override string? DoIt()
    {
        log.Info("ASP_Status=" + GetStatus()
            + ", AD_Menu_ID=" + menuId
            + ", IsGenerateFields=" + IsGenerateFields()
            );

        MClientInfo clientInfo = MClientInfo.Get(GetCtx(), GetAD_Client_ID(), Get_TrxName());
        int AD_Tree_ID = clientInfo.AD_Tree_Menu_ID;
        //	Yamel Senih [ 9223372036854775807 ]
        //	Change Constructor
        MTree thisTree = new MTree(GetCtx(), AD_Tree_ID, true, true, null, Get_TrxName());
        //	End Yamel Senih
        MTreeNode? node;
        if (menuId > 0)
            node = thisTree.GetRoot()!.FindNode(menuId);
        else
            node = thisTree.GetRoot();

        // Navigate the menu and add every non-summary node
        if (node is not null && node.IsSummary())
        {
            foreach (var nn in node.PreorderEnumeration())
            {
                if (!nn.IsSummary())
                    AddNodeToLevel(nn);
            }
        }

        if (noWindows > 0)
            AddLog("@AD_Window_ID@ (" + noWindows + ")");
        if (noTabs > 0)
            AddLog("@AD_Tab_ID@ (" + noTabs + ")");
        if (noFields > 0)
            AddLog("@AD_Field_ID@ (" + noFields + ")");
        if (noProcesses > 0)
            AddLog("@AD_Process_ID@ (" + noProcesses + ")");
        if (noParameters > 0)
            AddLog("@AD_Process_Para_ID@ (" + noParameters + ")");
        if (noForms > 0)
            AddLog("@AD_Form_ID@ (" + noForms + ")");
        if (noBrowses > 0)
            AddLog("@AD_Browse_ID@ (" + noBrowses + ")");
        if (noTasks > 0)
            AddLog("@AD_Task_ID@ (" + noTasks + ")");
        if (noWorkflows > 0)
            AddLog("@AD_Workflow_ID@ (" + noWorkflows + ")");

        return "@OK@";
    }	//	doIt

    /// <summary>
    /// Add Node.
    /// </summary>
    /// <param name="nn">Menu tree node.</param>
    private void AddNodeToLevel(MTreeNode nn)
    {
        // Add Menu
        MMenu menu = new MMenu(GetCtx(), nn.GetNode_ID(), Get_TrxName());

        if (menu.Action!.Equals(MMenu.ACTION_Window))
        {
            MWindow window = new MWindow(GetCtx(), menu.AD_Window_ID, Get_TrxName());
            int asp_window_id = DB.GetSQLValueEx(Get_TrxName(),
                    "SELECT ASP_Window_ID FROM ASP_Window WHERE ASP_Level_ID = ? AND AD_Window_ID = ?",
                    GetLevelId(), window.AD_Window_ID);
            if (asp_window_id < 1)
            {
                // Add Window, Tabs and Fields (if IsGenerateFields)
                var aspWindow = new X_ASP_Window(GetCtx(), 0, Get_TrxName());
                aspWindow.Set_ValueOfColumn(X_ASP_Window.COLUMNNAME_ASP_Level_ID, GetLevelId());
                aspWindow.Set_ValueOfColumn(X_ASP_Window.COLUMNNAME_AD_Window_ID, window.AD_Window_ID);
                aspWindow.ASP_Status = GetStatus();
                if (aspWindow.Save())
                {
                    noWindows++;
                    asp_window_id = aspWindow.ASP_Window_ID;
                }
            }
            // Java's else branch loads the existing window into an unread local; omitted (see type remarks).
            // tabs
            foreach (var tabRow in window.GetTabs(true, Get_TrxName()))
            {
                var tab = new MTab(GetCtx(), tabRow.AD_Tab_ID, Get_TrxName());
                int asp_tab_id = DB.GetSQLValueEx(Get_TrxName(),
                        "SELECT ASP_Tab_ID FROM ASP_Tab WHERE ASP_Window_ID = ? AND AD_Tab_ID = ?",
                        asp_window_id, tab.AD_Tab_ID);
                X_ASP_Tab aspTab;
                if (asp_tab_id < 1)
                {
                    aspTab = new X_ASP_Tab(GetCtx(), 0, Get_TrxName());
                    aspTab.Set_ValueOfColumn(X_ASP_Tab.COLUMNNAME_ASP_Window_ID, asp_window_id);
                    aspTab.Set_ValueOfColumn(X_ASP_Tab.COLUMNNAME_AD_Tab_ID, tab.AD_Tab_ID);
                    aspTab.ASP_Status = GetStatus();
                    aspTab.AllFields = !IsGenerateFields() ? "Y" : "N";
                    if (aspTab.Save())
                    {
                        noTabs++;
                        asp_tab_id = aspTab.ASP_Tab_ID;
                    }
                }
                else
                {
                    aspTab = new X_ASP_Tab(GetCtx(), asp_tab_id, Get_TrxName());
                }
                // fields
                foreach (var field in tab.GetFields(true, Get_TrxName()))
                {
                    if (IsGenerateFields())
                    {
                        if (DB.GetSQLValueEx(
                                Get_TrxName(),
                                "SELECT COUNT(*) FROM ASP_Field WHERE ASP_Tab_ID = ? AND AD_Field_ID = ?",
                                aspTab.ASP_Tab_ID, field.AD_Field_ID) < 1)
                        {
                            var aspField = new X_ASP_Field(GetCtx(), 0, Get_TrxName());
                            aspField.Set_ValueOfColumn(X_ASP_Field.COLUMNNAME_ASP_Tab_ID, aspTab.ASP_Tab_ID);
                            aspField.Set_ValueOfColumn(X_ASP_Field.COLUMNNAME_AD_Field_ID, field.AD_Field_ID);
                            aspField.ASP_Status = GetStatus();
                            aspField.SaveEx();
                            noFields++;
                        }
                    }
                    // verify if a field is a button and assign permission to the corresponding process
                    MColumn column = MColumn.Get(GetCtx(), field.AD_Column_ID);
                    if (column.GetAD_Reference_ID() == DisplayType.Button)
                    {
                        var processId = column.Get_ValueAsInt(column.GetColumnIndex("AD_Process_ID"));
        if (processId > 0)
                        {
                            GenerateProcess(processId);
                        }
                    }
                }
            }
        }
        else if (menu.Action!.Equals(MMenu.ACTION_Process)
                || menu.Action!.Equals(MMenu.ACTION_Report))
        {
            GenerateProcess(menu.AD_Process_ID);
        }
        else if (menu.Action!.Equals(MMenu.ACTION_Form))
        {
            // Add Form
            MForm form = new MForm(GetCtx(), menu.AD_Form_ID, Get_TrxName());
            if (DB.GetSQLValueEx(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM ASP_Form WHERE ASP_Level_ID = ? AND AD_Form_ID = ?",
                    GetLevelId(), form.AD_Form_ID) < 1)
            {
                var aspForm = new X_ASP_Form(GetCtx(), 0, Get_TrxName());
                aspForm.Set_ValueOfColumn(X_ASP_Form.COLUMNNAME_ASP_Level_ID, GetLevelId());
                aspForm.Set_ValueOfColumn(X_ASP_Form.COLUMNNAME_AD_Form_ID, form.AD_Form_ID);
                aspForm.ASP_Status = GetStatus();
                aspForm.SaveEx();
                noForms++;
            }
        }
        else if (menu.Action!.Equals(MMenu.ACTION_SmartBrowse))
        {
            // Add Browse
            MBrowse browse = new MBrowse(GetCtx(), menu.AD_Browse_ID, Get_TrxName());
            if (DB.GetSQLValueEx(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM ASP_Browse WHERE ASP_Level_ID = ? AND AD_Browse_ID = ?",
                    GetLevelId(), browse.AD_Browse_ID) < 1)
            {
                var aspBrowse = new X_ASP_Browse(GetCtx(), 0, Get_TrxName());
                aspBrowse.Set_ValueOfColumn(X_ASP_Browse.COLUMNNAME_ASP_Level_ID, GetLevelId());
                aspBrowse.Set_ValueOfColumn(X_ASP_Browse.COLUMNNAME_AD_Browse_ID, browse.AD_Browse_ID);
                aspBrowse.ASP_Status = GetStatus();
                aspBrowse.SaveEx();
                noBrowses++;
            }
        }
        else if (menu.Action!.Equals(MMenu.ACTION_Task))
        {
            // Add Task
            MTask task = new MTask(GetCtx(), menu.AD_Task_ID, Get_TrxName());
            if (DB.GetSQLValueEx(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM ASP_Task WHERE ASP_Level_ID = ? AND AD_Task_ID = ?",
                    GetLevelId(), task.AD_Task_ID) < 1)
            {
                var aspTask = new X_ASP_Task(GetCtx(), 0, Get_TrxName());
                aspTask.Set_ValueOfColumn(X_ASP_Task.COLUMNNAME_ASP_Level_ID, GetLevelId());
                aspTask.Set_ValueOfColumn(X_ASP_Task.COLUMNNAME_AD_Task_ID, task.AD_Task_ID);
                aspTask.ASP_Status = GetStatus();
                aspTask.SaveEx();
                noTasks++;
            }
        }
        else if (menu.Action!.Equals(MMenu.ACTION_WorkFlow))
        {
            GenerateWorkflow(menu.AD_Workflow_ID);
        }
    }

    /// <summary>
    /// For Process.
    /// </summary>
    /// <param name="p_AD_Process_ID">Process id.</param>
    private void GenerateProcess(int p_AD_Process_ID)
    {
        // Add Process and Parameters
        MProcess process = new MProcess(GetCtx(), p_AD_Process_ID, Get_TrxName());
        int asp_process_id = DB.GetSQLValueEx(Get_TrxName(),
                "SELECT ASP_Process_ID FROM ASP_Process WHERE ASP_Level_ID = ? AND AD_Process_ID = ?",
                GetLevelId(), process.AD_Process_ID);
        if (asp_process_id < 1)
        {
            var aspProcess = new X_ASP_Process(GetCtx(), 0, Get_TrxName());
            aspProcess.Set_ValueOfColumn(X_ASP_Process.COLUMNNAME_ASP_Level_ID, GetLevelId());
            aspProcess.Set_ValueOfColumn(X_ASP_Process.COLUMNNAME_AD_Process_ID, process.AD_Process_ID);
            aspProcess.ASP_Status = GetStatus();
            if (aspProcess.Save())
            {
                noProcesses++;
                asp_process_id = aspProcess.ASP_Process_ID;
            }
        }
        // Java's else branch loads the existing process into an unread local; omitted (see type remarks).
        // parameters
        foreach (MProcessPara processpara in process.GetParameters())
        {
            if (DB.GetSQLValueEx(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM ASP_Process_Para WHERE ASP_Process_ID = ? AND AD_Process_Para_ID = ?",
                    asp_process_id, processpara.AD_Process_Para_ID) < 1)
            {
                var aspProcess_Para = new X_ASP_Process_Para(GetCtx(), 0, Get_TrxName());
                aspProcess_Para.Set_ValueOfColumn(X_ASP_Process_Para.COLUMNNAME_ASP_Process_ID, asp_process_id);
                aspProcess_Para.Set_ValueOfColumn(X_ASP_Process_Para.COLUMNNAME_AD_Process_Para_ID, processpara.AD_Process_Para_ID);
                aspProcess_Para.ASP_Status = GetStatus();
                if (aspProcess_Para.Save())
                    noParameters++;
            }
        }
        if (process.AD_Workflow_ID > 0)
        {
            GenerateWorkflow(process.AD_Workflow_ID);
        }
    }

    /// <summary>
    /// For Workflow.
    /// </summary>
    /// <param name="p_AD_Workflow_ID">Workflow id.</param>
    private void GenerateWorkflow(int p_AD_Workflow_ID)
    {
        // Add Workflow and Nodes
        MWorkflow workflow = new MWorkflow(GetCtx(), p_AD_Workflow_ID, Get_TrxName());
        if (DB.GetSQLValueEx(
                Get_TrxName(),
                "SELECT COUNT(*) FROM ASP_Workflow WHERE ASP_Level_ID = ? AND AD_Workflow_ID = ?",
                GetLevelId(), workflow.AD_Workflow_ID) < 1)
        {
            var aspWorkflow = new X_ASP_Workflow(GetCtx(), 0, Get_TrxName());
            aspWorkflow.Set_ValueOfColumn(X_ASP_Workflow.COLUMNNAME_ASP_Level_ID, GetLevelId());
            aspWorkflow.Set_ValueOfColumn(X_ASP_Workflow.COLUMNNAME_AD_Workflow_ID, workflow.AD_Workflow_ID);
            aspWorkflow.ASP_Status = GetStatus();
            aspWorkflow.SaveEx();
            noWorkflows++;
        }
    }
}	//	ASPGenerateLevel
