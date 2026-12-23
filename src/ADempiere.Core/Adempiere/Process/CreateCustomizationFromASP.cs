using Adempiere.Core.Domains.Models;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Util;

namespace Adempiere.Process;

/// <summary>
/// Create Customization from ASP or Menu.
/// Port of <c>org.adempiere.process.CreateCustomizationFromASP</c> (254 Java lines); the generated base
/// <c>CreateCustomizationFromASPAbstract</c> is already ported in the compiled slice
/// (<see cref="CreateCustomizationFromASPAbstract"/>), so this class extends it.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c>; <c>ADempiere.Core.csproj</c> excludes
/// <c>Adempiere\Process\Staging\**\*.cs</c> from compilation, so this file is staged rather than built.</para>
/// <para><b>Language mappings</b> (house rules): <c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>?; <c>Enumeration&lt;?&gt;</c> → the ported
/// <see cref="MTreeNode.PreorderEnumeration"/> sequence iterated with <c>foreach</c>;
/// <c>DB.getSQLValueEx</c> → <see cref="DB.GetSQLValueEx"/>; <c>equals</c> on the menu action →
/// <see cref="string.Equals(string?, string?, StringComparison)"/> (null-safe, the same comparison);
/// <c>I_AD_Menu</c>/<c>I_ASP_Level</c> table ids and column names are the generated
/// <see cref="I_AD_Menu"/>/<see cref="I_ASP_Level"/> constants.</para>
/// <para><b>Generated-column setters</b>: Java calls the generated <c>setASP_Level_ID</c>/<c>setAD_Window_ID</c>/
/// <c>setAD_Browse_ID</c> setters. In the port those columns are getter-only on the generated base
/// (<see cref="X_AD_WindowCustom"/>, <see cref="X_AD_BrowseCustom"/>, <see cref="X_AD_ProcessCustom"/>), so they are
/// written through <see cref="PO.Set_ValueOfColumn(string?, object?)"/> - the house rule for getter-only generated
/// columns (the same convention the sibling customization models document). <c>setHierarchyType</c> is the generated
/// <c>HierarchyType</c> property setter, and <c>setAD_Process_ID</c>/<c>setAD_Tab_ID</c>/<c>setAD_Field_ID</c>/
/// <c>setAD_Process_Para_ID</c>/<c>setAD_Browse_Field_ID</c> are the ported model methods of the same names
/// (Pascal-cased).</para>
/// <para><b>MColumn is PO-based</b>: <c>MColumn.get(getCtx(), id)</c> is <see cref="MColumn.Get"/>;
/// <c>column.getAD_Reference_ID()</c> is the ported <see cref="MColumn.GetAD_Reference_ID"/>, while
/// <c>column.getAD_Process_ID()</c> (a generated <c>X_AD_Column</c> getter in Java) is read through
/// <see cref="PO.Get_ValueAsInt(int)"/>/<see cref="PO.GetColumnIndex(string?)"/> because the ported model is PO-based
/// rather than generated-based.</para>
/// <para><b>Browse fields</b>: the ported <see cref="MBrowse.getFields()"/> returns the generated
/// <see cref="X_AD_Browse_Field"/> rows from the same query; the loop and the
/// <see cref="MBrowseFieldCustom.SetAD_Browse_Field_ID"/> write are unchanged (Java iterates the
/// <c>MBrowseField</c> rows, whose ids come from the same <c>AD_Browse_Field</c> table).</para>
/// <para><b>Tabs</b>: <c>MWindow.getTabs(true, trxName)</c> returns the generated <see cref="X_AD_Tab"/> rows in the
/// port (the model does not materialize <c>MTab</c> objects), so each row is materialized as
/// <see cref="MTab"/> by id before <c>tab.getFields(true, trxName)</c> - the same <c>AD_Tab</c> row and the same
/// <c>AD_Field</c> query Java iterates.</para>
/// <para><b>Model classes on disk</b>: <c>MWindowCustom</c>, <c>MTabCustom</c>, <c>MFieldCustom</c>,
/// <c>MProcessCustom</c>, <c>MProcessParaCustom</c>, <c>MBrowseCustom</c>, <c>MBrowseFieldCustom</c>, <c>MMenu</c>,
/// <c>MWindow</c>, <c>MTab</c>, <c>MField</c>, <c>MBrowse</c>, <c>MClientInfo</c>, <c>MTree</c>, <c>MTreeNode</c>,
/// <c>MProcess</c> and <c>MProcessPara</c> are all ported, so no class is substituted. The Java local
/// <c>MWindowCustom customWindow = null</c> (assigned in both branches) becomes a definitely-assigned local.</para>
/// </remarks>
public class CreateCustomizationFromASP : CreateCustomizationFromASPAbstract
{
    /// <summary>Number of windows added.</summary>
    private int noWindows = 0;

    /// <summary>Number of tabs added.</summary>
    private int noTabs = 0;

    /// <summary>Number of fields added.</summary>
    private int noFields = 0;

    /// <summary>Number of processes added.</summary>
    private int noProcesses = 0;

    /// <summary>Number of process parameters added.</summary>
    private int noParameters = 0;

    /// <summary>Number of browses added.</summary>
    private int noBrowses = 0;

    /// <summary>Number of browse fields added.</summary>
    private int noBrowseFields = 0;

    /// <summary>Menu id to start from.</summary>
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

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var clientInfo = MClientInfo.Get(GetCtx(), GetAD_Client_ID(), Get_TrxName());
        var AD_Tree_ID = clientInfo.AD_Tree_Menu_ID;
        var thisTree = new MTree(GetCtx(), AD_Tree_ID, true, true, null, Get_TrxName());
        MTreeNode? node;
        if (menuId > 0)
        {
            node = thisTree.GetRoot()!.FindNode(menuId);
        }
        else
        {
            node = thisTree.GetRoot();
        }

        // Navigate the menu and add every non-summary node
        if (node is not null)
        {
            if (node.IsSummary())
            {
                foreach (var childNode in node.PreorderEnumeration())
                {
                    if (!childNode.IsSummary())
                    {
                        AddNodeToLevel(childNode);
                    }
                }
            }
            else
            {
                AddNodeToLevel(node);
            }
        }
        if (noWindows > 0)
        {
            AddLog("@AD_Window_ID@ (" + noWindows + ")");
        }

        if (noTabs > 0)
        {
            AddLog("@AD_Tab_ID@ (" + noTabs + ")");
        }

        if (noFields > 0)
        {
            AddLog("@AD_Field_ID@ (" + noFields + ")");
        }

        if (noProcesses > 0)
        {
            AddLog("@AD_Process_ID@ (" + noProcesses + ")");
        }

        if (noParameters > 0)
        {
            AddLog("@AD_Process_Para_ID@ (" + noParameters + ")");
        }

        if (noBrowses > 0)
        {
            AddLog("@AD_Browse_ID@ (" + noBrowses + ")");
        }

        if (noBrowseFields > 0)
        {
            AddLog("@AD_Browse_Field_ID@ (" + noBrowseFields + ")");
        }

        return "@OK@";
    }

    /// <summary>
    /// Add one menu node to the ASP level.
    /// </summary>
    /// <param name="nn">Menu tree node.</param>
    private void AddNodeToLevel(MTreeNode nn)
    {
        // Add Menu
        var menu = new MMenu(GetCtx(), nn.GetNode_ID(), Get_TrxName());

        if (string.Equals(menu.Action, MMenu.ACTION_Window, StringComparison.Ordinal))
        {
            var window = new MWindow(GetCtx(), menu.AD_Window_ID, Get_TrxName());
            var customWindowId = DB.GetSQLValueEx(Get_TrxName(),
                "SELECT AD_WindowCustom_ID FROM AD_WindowCustom WHERE ASP_Level_ID = ? AND AD_Window_ID = ?",
                GetRecord_ID(), window.AD_Window_ID);
            MWindowCustom customWindow;
            if (customWindowId < 1)
            {
                // Add Window, Tabs and Fields (if IsGenerateFields)
                customWindow = new MWindowCustom(GetCtx(), 0, Get_TrxName());
                customWindow.Set_ValueOfColumn(X_AD_WindowCustom.COLUMNNAME_ASP_Level_ID, GetLevelId());
                customWindow.Set_ValueOfColumn(X_AD_WindowCustom.COLUMNNAME_AD_Window_ID, window.AD_Window_ID);
                customWindow.HierarchyType = GetHierarchyType();
                customWindow.SaveEx();
                noWindows++;
                customWindowId = customWindow.AD_WindowCustom_ID;
            }
            else
            {
                customWindow = new MWindowCustom(GetCtx(), customWindowId, Get_TrxName());
            }

            // tabs
            foreach (var tabRow in window.GetTabs(true, Get_TrxName()))
            {
                //	MWindow.GetTabs returns the generated AD_Tab rows in the port; Java iterates MTab,
                //	so each row is materialized as MTab by id for tab.getFields(true, trxName)
                var tab = new MTab(GetCtx(), tabRow.AD_Tab_ID, Get_TrxName());
                var tabId = DB.GetSQLValueEx(Get_TrxName(),
                    "SELECT AD_TabCustom_ID FROM AD_TabCustom WHERE AD_WindowCustom_ID = ? AND AD_Tab_ID = ?",
                    customWindowId, tab.AD_Tab_ID);
                MTabCustom customTab;
                if (tabId < 1)
                {
                    customTab = new MTabCustom(customWindow);
                    customTab.SetAD_Tab_ID(tab.AD_Tab_ID);
                    customTab.SaveEx();
                    noTabs++;
                    tabId = customTab.AD_TabCustom_ID;
                }
                else
                {
                    customTab = new MTabCustom(GetCtx(), tabId, Get_TrxName());
                }

                // fields
                if (IsAllFields())
                {
                    foreach (var field in tab.GetFields(true, Get_TrxName()))
                    {
                        if (field.IsActive == "Y")
                        {
                            if (DB.GetSQLValueEx(
                                    Get_TrxName(),
                                    "SELECT COUNT(*) FROM AD_FieldCustom WHERE AD_TabCustom_ID = ? AND AD_Field_ID = ?",
                                    customTab.AD_TabCustom_ID, field.AD_Field_ID) < 1)
                            {
                                var customField = new MFieldCustom(customTab);
                                customField.SetAD_Field_ID(field.AD_Field_ID);
                                customField.SaveEx();
                                noFields++;
                            }
                        }

                        // verify if a field is a button and assign permission to the corresponding process
                        var column = MColumn.Get(GetCtx(), field.AD_Column_ID);
                        if (column.GetAD_Reference_ID() == DisplayType.Button)
                        {
                            if (column.Get_ValueAsInt(column.GetColumnIndex("AD_Process_ID")) > 0)
                            {
                                GenerateProcess(column.Get_ValueAsInt(column.GetColumnIndex("AD_Process_ID")));
                            }
                        }
                    }
                }
            }
        }
        else if (string.Equals(menu.Action, MMenu.ACTION_Process, StringComparison.Ordinal)
                 || string.Equals(menu.Action, MMenu.ACTION_Report, StringComparison.Ordinal))
        {
            GenerateProcess(menu.AD_Process_ID);
        }
        else if (string.Equals(menu.Action, MMenu.ACTION_SmartBrowse, StringComparison.Ordinal))
        {
            // Add Browse
            var browse = new MBrowse(GetCtx(), menu.AD_Browse_ID, Get_TrxName());
            if (DB.GetSQLValueEx(
                    Get_TrxName(),
                    "SELECT COUNT(*) FROM AD_BrowseCustom WHERE ASP_Level_ID = ? AND AD_Browse_ID = ?",
                    GetRecord_ID(), browse.AD_Browse_ID) < 1)
            {
                var customBrowse = new MBrowseCustom(GetCtx(), 0, Get_TrxName());
                customBrowse.Set_ValueOfColumn(X_AD_BrowseCustom.COLUMNNAME_ASP_Level_ID, GetLevelId());
                customBrowse.Set_ValueOfColumn(X_AD_BrowseCustom.COLUMNNAME_AD_Browse_ID, browse.AD_Browse_ID);
                customBrowse.HierarchyType = GetHierarchyType();
                customBrowse.SaveEx();
                //	For Browse Field
                if (IsAllFields())
                {
                    foreach (var browseField in browse.getFields())
                    {
                        if (DB.GetSQLValueEx(
                                Get_TrxName(),
                                "SELECT COUNT(*) FROM AD_BrowseFieldCustom WHERE AD_BrowseCustom_ID = ? AND AD_Browse_Field_ID = ?",
                                customBrowse.AD_BrowseCustom_ID, browseField.AD_Browse_Field_ID) < 1)
                        {
                            var customBrowseField = new MBrowseFieldCustom(customBrowse);
                            customBrowseField.SetAD_Browse_Field_ID(browseField.AD_Browse_Field_ID);
                            customBrowseField.SaveEx();
                            noBrowseFields++;
                        }
                    }
                }
                noBrowses++;
            }
        }
    }

    /// <summary>
    /// Add a process (and its parameters) to the ASP level.
    /// </summary>
    /// <param name="processId">Process id.</param>
    private void GenerateProcess(int processId)
    {
        // Add Process and Parameters
        var process = new MProcess(GetCtx(), processId, Get_TrxName());
        var customprocessId = DB.GetSQLValueEx(Get_TrxName(),
            "SELECT AD_ProcessCustom_ID FROM AD_ProcessCustom WHERE ASP_Level_ID = ? AND AD_Process_ID = ?",
            GetRecord_ID(), process.AD_Process_ID);
        MProcessCustom customProcess;
        if (customprocessId < 1)
        {
            customProcess = new MProcessCustom(GetCtx(), 0, Get_TrxName());
            customProcess.Set_ValueOfColumn(X_AD_ProcessCustom.COLUMNNAME_ASP_Level_ID, GetLevelId());
            customProcess.SetAD_Process_ID(process.AD_Process_ID);
            customProcess.HierarchyType = GetHierarchyType();
            customProcess.SaveEx();
            noProcesses++;
            customprocessId = customProcess.AD_ProcessCustom_ID;
        }
        else
        {
            customProcess = new MProcessCustom(GetCtx(), customprocessId, Get_TrxName());
        }
        //	
        if (IsAllFields())
        {
            // parameters
            foreach (var processParameter in process.GetParameters())
            {
                if (DB.GetSQLValueEx(
                        Get_TrxName(),
                        "SELECT COUNT(*) FROM AD_ProcessParaCustom WHERE AD_ProcessCustom_ID = ? AND AD_Process_Para_ID = ?",
                        customprocessId, processParameter.AD_Process_Para_ID) < 1)
                {
                    var customProcessPara = new MProcessParaCustom(customProcess);
                    customProcessPara.SetAD_Process_Para_ID(processParameter.AD_Process_Para_ID);
                    customProcessPara.SaveEx();
                    noParameters++;
                }
            }
        }
    }
}
