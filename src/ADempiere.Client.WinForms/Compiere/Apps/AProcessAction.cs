using Adempiere.Apps.Toolbar;
using Adempiere.Core.Domains.Models;
using Compiere.Grid;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;
using Compiere.Process;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Process Action: an <see cref="AppsAction"/> whose button opens a popup with every process that applies to the current
/// window tab, and starts the chosen process. Port of <c>org.compiere.apps.AProcessAction</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>The process list, its display name and its description come from the ported
/// <see cref="AProcessActionModel"/> (<c>org.adempiere.apps.toolbar.AProcessActionModel</c>): <c>getActionName</c> →
/// <see cref="AProcessActionModel.GetActionName"/>, <c>fetchProcesses(ctx, GridTab)</c> →
/// <see cref="AProcessActionModel.FetchProcesses"/>, <c>getDisplayName</c>/<c>getDescription</c> →
/// <see cref="AProcessActionModel.GetDisplayName"/>/<see cref="AProcessActionModel.GetDescription"/>.</item>
/// <item><c>JPopupMenu</c> → <see cref="ContextMenuStrip"/>; <c>popup.add(CMenuItem)</c> →
/// <see cref="ToolStrip.Items"/>. <c>CMenuItem</c> → the ported <see cref="CMenuItem"/>.</item>
/// <item><c>ActionListener</c> → the delegate <see cref="AppsAction.ActionListenerHandler"/> for the toolbar action
/// (<see cref="AppsAction.SetDelegate"/>) and the menu items' <c>Click</c> events; the Java anonymous inner classes become
/// lambdas with the same bodies.</item>
/// <item><c>button.isShowing()</c> → <see cref="Control.Visible"/>; <c>popup.show(button, 0, button.getHeight())</c> →
/// <see cref="ContextMenuStrip.Show(Control, Point)"/> below the button.</item>
/// <item><c>MProcess.get_Translation(String)</c> (login language) → <see cref="PO.Get_Translation(string?, string?)"/>
/// with <see cref="Env.GetAD_Language(IDictionary{string,object}?)"/>, i.e. the language the Java one-argument overload
/// resolves internally.</item>
/// <item><c>I_AD_Process.COLUMNNAME_*</c> → the generated-row constants in <c>Adempiere.Core.Domains.Models</c>;
/// <c>process.getAD_Process_ID()</c> → the generated <c>AD_Process_ID</c> property; <c>process.get_Translation</c> → as
/// above.</item>
/// <item><b>Gap — <c>APanel.getCurrentTab()</c>.</b> The ported <see cref="APanel"/> is a documented partial slice without
/// that public accessor; <see cref="GetCurrentTab"/> resolves the panel's <see cref="VTabbedPane"/> child (the same pane
/// <c>APanel</c> builds) and returns its selected tab.</item>
/// <item><b>Gap — <c>APanel.actionButton(VButton)</c>.</b> The Java method (APanel lines 2446-2708) is not part of the
/// ported <see cref="APanel"/> and depends on client process UI that is not ported either (<c>ProcessModalDialog</c>,
/// <c>VPayment</c>, <c>VDocAction</c>, <c>VCreateFromFactory</c>, <c>FormFrame</c>/<c>VBrowser</c>). The private
/// <see cref="ActionButton"/> reproduces the process-start tail that the process-button case reaches: save the current
/// record when needed, validate the role's process access, build the <see cref="ProcessInfo"/> and start it through the
/// ported <see cref="ServerProcessCtl"/>. The Java parameter dialog (which collects the process parameters before starting)
/// has no ported counterpart, so the process is started with the parameters already stored on the instance; the form and
/// browse branches of Java's method have no ported windows and are not reachable from this button. This is the documented
/// cost of the missing <c>APanel.actionButton</c>.</item>
/// </list>
/// <para>All Java members are ported: the <c>model</c>, <c>parent</c> and <c>action</c> fields, <c>createAppsAction</c>,
/// both constructors, <c>initAction</c>, <c>getPopupMenu</c>, <c>showPopup</c>, <c>createProcessMenuItem</c> and
/// <c>startProcess</c>. The class declares no constants and no nested types.</para>
/// </remarks>
public class AProcessAction
{
    /// <summary>The process action model (Java <c>model</c>).</summary>
    private readonly AProcessActionModel model = new();

    /// <summary>The window panel that owns the action (Java <c>parent</c>).</summary>
    private readonly APanel parent;

    /// <summary>The toolbar action (Java <c>action</c>); assigned by <see cref="InitAction"/> from the constructor.</summary>
    private AppsAction? action;

    /// <summary>
    /// Creates the action for a window panel, building the <see cref="AppsAction"/> and its popup handler
    /// (Java <c>AProcessAction(APanel)</c>).
    /// </summary>
    /// <param name="parent">the window panel.</param>
    public AProcessAction(APanel parent)
    {
        ArgumentNullException.ThrowIfNull(parent);

        this.parent = parent;
        InitAction();
    }

    /// <summary>
    /// Creates the toolbar action for a window panel (Java <c>createAppsAction</c>).
    /// </summary>
    /// <param name="parent">the window panel.</param>
    /// <returns>the action, ready to be turned into a toolbar button by the caller.</returns>
    public static AppsAction CreateAppsAction(APanel parent)
    {
        var app = new AProcessAction(parent);
        //	InitAction always assigns the action.
        return app.action!;
    }

    /// <summary>
    /// Builds the action and wires it to <see cref="ShowPopup"/> (Java <c>initAction</c>).
    /// </summary>
    private void InitAction()
    {
        action = new AppsAction(model.GetActionName(), null, false);
        action.SetDelegate((_, _) => ShowPopup());
    }

    /// <summary>
    /// Builds the popup with one item per applicable process (Java <c>getPopupMenu</c>).
    /// </summary>
    /// <returns>the popup, or <see langword="null"/> when the tab has no process.</returns>
    private ContextMenuStrip? GetPopupMenu()
    {
        var popup = new ContextMenuStrip { Name = "ProcessMenu" };

        var processes = model.FetchProcesses(Env.GetCtx(), GetCurrentTab(parent));
        if (processes.Count == 0)
        {
            return null;
        }

        foreach (var process in processes)
        {
            var menuItem = CreateProcessMenuItem(process);
            popup.Items.Add(menuItem);
        }

        return popup;
    }

    /// <summary>
    /// Shows the process popup below the action's button (Java <c>showPopup</c>).
    /// </summary>
    public void ShowPopup()
    {
        var popup = GetPopupMenu();
        if (popup is null)
        {
            return;
        }

        var button = action?.GetButton();
        if (button is null)
        {
            return;
        }

        //	Java: if (button.isShowing()) popup.show(button, 0, button.getHeight()).
        if (button.Visible)
        {
            popup.Show(button, new Point(0, button.Height));
        }
    }

    /// <summary>
    /// Creates the popup item of one process (Java <c>createProcessMenuItem</c>).
    /// </summary>
    /// <param name="process">the process.</param>
    /// <returns>the menu item.</returns>
    private CMenuItem CreateProcessMenuItem(MProcess process)
    {
        var menuItem = new CMenuItem(model.GetDisplayName(process) ?? string.Empty);
        menuItem.ToolTipText = model.GetDescription(process);
        menuItem.Click += (_, _) => StartProcess(process);
        return menuItem;
    }

    /// <summary>
    /// Creates the process button for the chosen process and runs it (Java <c>startProcess</c>).
    /// </summary>
    /// <param name="process">the process to start.</param>
    private void StartProcess(MProcess process)
    {
        var language = Env.GetAD_Language(process.GetCtx());
        var button = new VButton(
            "StartProcess",	//	columnName
            false,	//	mandatory
            false,	//	isReadOnly
            true,	//	isUpdateable
            process.Get_Translation(I_AD_Process.COLUMNNAME_Name, language),
            process.Get_Translation(I_AD_Process.COLUMNNAME_Description, language),
            process.Get_Translation(I_AD_Process.COLUMNNAME_Help, language),
            process.AD_Process_ID);
        ActionButton(button);
    }

    /// <summary>
    /// Starts a process button's process — the local substitute for the unported <c>APanel.actionButton(VButton)</c> (see
    /// the type remarks).
    /// </summary>
    /// <param name="button">the process button.</param>
    private void ActionButton(VButton button)
    {
        var tab = GetCurrentTab(parent);
        if (tab is null)
        {
            return;
        }

        //	Save first.
        if (tab.NeedSave(true, false) && !tab.DataSave(true))
        {
            return;
        }

        var processId = button.GetProcess_ID();
        if (processId == 0)
        {
            return;
        }

        //	Validate Access.
        var role = MRole.GetDefault(Env.GetCtx(), false);
        var access = role.CheckProcessAccess(processId);
        if (access is null || access is false)
        {
            ADialog.Error(parent.GetWindowNo(), parent, "AccessCannotProcess");
            return;
        }

        //	Start process.
        var title = button.GetDescription();
        if (string.IsNullOrEmpty(title))
        {
            title = button.GetName();
        }

        var processInfo = new ProcessInfo(title, processId, tab.GetAD_Table_ID(), tab.GetRecord_ID());
        processInfo.SetAD_User_ID(Env.GetAD_User_ID(Env.GetCtx()));
        processInfo.SetAD_Client_ID(Env.GetAD_Client_ID(Env.GetCtx()));

        //	The Java parameter dialog is not ported; the ported controller starts the instance directly.
        ServerProcessCtl.Process(null, processInfo, null);
    }

    /// <summary>
    /// Returns the selected tab of the panel (substitute for the unported <c>APanel.getCurrentTab</c>).
    /// </summary>
    /// <param name="panel">the window panel.</param>
    /// <returns>the selected tab, or <see langword="null"/>.</returns>
    private static GridTab? GetCurrentTab(APanel panel)
        => panel.Controls.OfType<VTabbedPane>().FirstOrDefault()?.GetSelectedTab();
}
