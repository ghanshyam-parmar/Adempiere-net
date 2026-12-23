using Compiere.Acct;
using Compiere.Apps.Search;
using Compiere.Grid.Ed;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Menu construction and common menu-action dispatch. Port of the menu half of <c>org.compiere.apps.AEnv</c>
/// (<c>getMenu</c>, <c>addMenuItem</c>, <c>actionPerformed</c>, <c>isWorkflowProcess</c>, <c>canAccessInfo</c>,
/// <c>setTextMnemonic</c>, <c>getMnemonic</c>).
/// </summary>
/// <remarks>
/// <para>The window-management half lives in <c>AEnv.cs</c>; this file is a partial of the same class so the Java class stays
/// one entity in the port.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JMenu</c>/<c>JMenuItem</c>/<c>JMenuBar</c> â†’ <see cref="ToolStripMenuItem"/>/<see cref="MenuStrip"/>: the ported
/// <see cref="CMenuItem"/> is a <see cref="ToolStripMenuItem"/>, and a menu is the same type with drop-down items, so
/// <see cref="GetMenu"/> and <see cref="AddMenuItem"/> return that type.</item>
/// <item><c>KeyStroke</c> accelerators â†’ <see cref="Keys"/> + <see cref="ToolStripMenuItem.ShortcutKeys"/>.</item>
/// <item><c>Env.getImageIcon2(name + "16")</c> â†’ Font Awesome glyphs through <see cref="AIcon"/> (the port ships no GIF
/// resources); the Java icon names are mapped in <see cref="GetMenuIcon"/>.</item>
/// <item><c>ActionListener</c> â†’ an <see cref="Action{String}"/> receiving the action command, which is the same contract the
/// port's dialogs use.</item>
/// <item><c>Env.getFrame(Container)</c> â†’ the container's <see cref="Control.FindForm"/>.</item>
/// <item><c>Env.getWindow(0)</c> â†’ <see cref="GetAMenu"/>; <c>AMenu.dispose/logout</c> â†’
/// <see cref="Form.Dispose()"/>/<see cref="AMenu.Logout"/>.</item>
/// <item><c>Env.startBrowser</c> â†’ <see cref="StartBrowser"/>, which starts the same URL with the shell.</item>
/// <item><c>ADialog.createSupportEMail(frame, title, "\n\n")</c> â†’ <see cref="ADialog.CreateSupportEMail"/> (ported in
/// <c>ADialog</c>; the previous local mail-to helper is gone).</item>
/// <item>The <c>Info*</c> windows, <c>InfoSchedule</c>, the account viewer, the calculator, the calendar, the editor and the
/// preferences dialog are the ported classes, so every Java menu command now opens its real window; no command is left as a
/// "not ported" placeholder.</item>
/// </list>
/// </remarks>
public static partial class AEnv
{
    /// <summary>Whether the workflow-process view is enabled, cached (Java <c>s_workflow</c>).</summary>
    private static bool? s_workflow;

    /// <summary>
    /// Creates a menu title, translating it and setting the mnemonic Java encodes as '&amp;' (Java <c>getMenu</c>).
    /// </summary>
    /// <param name="AD_Message">the message key.</param>
    /// <returns>the menu.</returns>
    public static CMenuItem GetMenu(string AD_Message)
    {
        var text = Msg.GetMsg(Env.GetCtx(), AD_Message) ?? AD_Message;
        var menu = new CMenuItem();
        var pos = text.IndexOf('&');
        if (pos != -1 && text.Length > pos + 1)	//	We have a mnemonic
        {
            var ch = char.ToUpperInvariant(text[pos + 1]);
            if (ch != ' ')
            {
                text = text.Remove(pos, 1);
                //	WinForms has no mnemonic property on a menu item: the '&' marker is kept in the text so the framework
                //	underlines it, which is the counterpart of JMenu.setMnemonic.
                menu.Text = text[..pos] + "&" + text[pos..];
                return menu;
            }
        }

        menu.Text = text;
        return menu;
    }

    /// <summary>
    /// Creates and registers a menu item (Java <c>addMenuItem</c>).
    /// </summary>
    /// <param name="actionName">the action command (also the message key).</param>
    /// <param name="iconName">the optional icon name; defaults to the action name.</param>
    /// <param name="keys">the optional shortcut.</param>
    /// <param name="menu">the menu to add the item to, or <see langword="null"/>.</param>
    /// <param name="listener">the optional action listener (receives the action command).</param>
    /// <returns>the created item.</returns>
    public static CMenuItem AddMenuItem(string actionName, string? iconName, Keys? keys,
        ToolStripMenuItem? menu, Action<string>? listener)
    {
        iconName ??= actionName;
        var text = Msg.GetMsg(Env.GetCtx(), actionName) ?? actionName;
        var icon = GetMenuIcon(iconName);
        var mi = icon is null ? new CMenuItem(text) : new CMenuItem(text, icon);
        mi.Name = actionName;
        mi.Tag = actionName;
        if (keys is { } shortcut)
        {
            try
            {
                mi.ShortcutKeys = shortcut;
            }
            catch (System.ComponentModel.InvalidEnumArgumentException)
            {
                //	Java's KeyStroke accepts keys WinForms refuses as a menu shortcut (PrintScreen, for example). The key is
                //	still shown as the item's shortcut text and stays handled by the form's key processing.
                mi.ShortcutKeyDisplayString = shortcut.ToString();
            }
        }

        if (menu is not null)
        {
            _ = menu.DropDownItems.Add(mi);
        }

        if (listener is not null)
        {
            mi.Click += (_, _) => listener(actionName);
        }

        return mi;
    }

    /// <summary>
    /// Performs a common menu action (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the known action command.</param>
    /// <param name="windowNo">the window number.</param>
    /// <param name="c">the calling container.</param>
    /// <returns><see langword="true"/> when the command was recognised and performed.</returns>
    public static bool ActionPerformed(string actionCommand, int windowNo, Control? c)
    {
        var role = MRole.GetDefault();
        var frame = c?.FindForm();

        //	File menu.
        if (actionCommand == "PrintScreen")
        {
            PrintScreenPainter.PrintScreen(frame);
        }
        else if (actionCommand == "ScreenShot")
        {
            _ = ScreenShot.CreateJPEG(frame, null);
        }
        else if (actionCommand == "Exit")
        {
            if (ADialog.Ask(windowNo, c, "ExitApplication?"))
            {
                GetAMenu()?.Dispose();
            }
        }
        else if (actionCommand == "Logout")
        {
            GetAMenu()?.Logout();
        }

        //	View menu.
        else if (actionCommand == "InfoProduct")
        {
            if (CanAccessInfo("PRODUCT"))
            {
                Info.ShowProduct(frame, windowNo);
            }
        }
        else if (actionCommand == "InfoBPartner")
        {
            if (CanAccessInfo("BPARTNER"))
            {
                Info.ShowBPartner(frame, windowNo);
            }
        }
        else if (actionCommand == "InfoAsset")
        {
            if (CanAccessInfo("ASSET"))
            {
                Info.ShowAsset(frame, windowNo);
            }
        }
        else if (actionCommand == "InfoAccount")
        {
            if (role.IsShowAcct == "Y" && CanAccessInfo("ACCOUNT"))
            {
                _ = new AcctViewer();
            }
        }
        else if (actionCommand == "InfoSchedule")
        {
            if (CanAccessInfo("SCHEDULE"))
            {
                _ = new InfoSchedule(frame, null, false);
            }
        }

        //	FR [ 1966328 ] â€” the MRP/CRP info windows are opened through their menu item, as in Java.
        else if (actionCommand == "InfoMRP")
        {
            if (CanAccessInfo("MRP"))
            {
                StartInfoMenu("MRP Info");
            }
        }
        else if (actionCommand == "InfoCRP")
        {
            if (CanAccessInfo("CRP"))
            {
                StartInfoMenu("CRP Info");
            }
        }
        else if (actionCommand == "InfoOrder")
        {
            if (CanAccessInfo("ORDER"))
            {
                Info.ShowOrder(frame, windowNo, "");
            }
        }
        else if (actionCommand == "InfoInvoice")
        {
            if (CanAccessInfo("INVOICE"))
            {
                Info.ShowInvoice(frame, windowNo, "");
            }
        }
        else if (actionCommand == "InfoInOut")
        {
            if (CanAccessInfo("INOUT"))
            {
                Info.ShowInOut(frame, windowNo, "");
            }
        }
        else if (actionCommand == "InfoPayment")
        {
            if (CanAccessInfo("PAYMENT"))
            {
                Info.ShowPayment(frame, windowNo, "");
            }
        }
        else if (actionCommand == "InfoCashLine")
        {
            if (CanAccessInfo("CASHJOURNAL"))
            {
                Info.ShowCashLine(frame, windowNo, "");
            }
        }
        else if (actionCommand == "InfoAssignment")
        {
            if (CanAccessInfo("RESOURCE"))
            {
                Info.ShowAssignment(frame, windowNo, "");
            }
        }

        //	Go menu.
        else if (actionCommand == "WorkFlow")
        {
            StartWorkflowProcess(0, 0);
        }
        else if (actionCommand == "Home")
        {
            //	Java: showWindow(Env.getWindow(0)) â€” bring the main window to the front.
            if (GetAMenu() is { } main)
            {
                ShowWindow(main);
            }
        }

        //	Tools menu.
        else if (actionCommand == "Calculator")
        {
            var calc = new Calculator(frame);
            calc.SetDisposeOnEqual(false);
            ShowCenterScreen(calc);
        }
        else if (actionCommand == "Calendar")
        {
            ShowCenterScreen(new Calendar(frame));
        }
        else if (actionCommand == "Editor")
        {
            ShowCenterScreen(new Editor(frame));
        }
        else if (actionCommand == "Script")
        {
            _ = new BeanShellEditor(frame);
        }
        else if (actionCommand == "Preference")
        {
            if (role.IsShowPreference())
            {
                ShowCenterScreen(new Preference(frame, windowNo));
            }
        }

        //	Help menu.
        else if (actionCommand == "Online")
        {
            _ = StartBrowser(global::Compiere.Adempiere.GetOnlineHelpURL());
        }
        else if (actionCommand == "EMailSupport")
        {
            ADialog.CreateSupportEMail(frame, frame?.Text, "\n\n");
        }
        else if (actionCommand == "About")
        {
            ShowCenterScreen(new AboutBox(frame));
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Opens an info window through its menu item (Java's <c>InfoMRP</c>/<c>InfoCRP</c> branch: an
    /// <c>AMenuStartItem</c> started asynchronously).
    /// </summary>
    /// <param name="menuName">the <c>AD_Menu.Name</c> of the info window.</param>
    private static void StartInfoMenu(string menuName)
    {
        var menuId = MMenu.GetMenu_ID(menuName);
        if (menuId <= 0)
        {
            ADialog.Warn(0, GetAMenu(), "NotFound", menuName);
            return;
        }

        var item = new AMenuStartItem(menuId, true, Msg.Translate(Env.GetCtx(), menuName), GetAMenu());
        item.Start();	//	async load
    }

    /// <summary>Whether the workflow-process view is enabled (Java <c>isWorkflowProcess</c>).</summary>
    /// <returns><see langword="true"/> when the role can read the workflow tables.</returns>
    public static bool IsWorkflowProcess()
    {
        if (s_workflow is null)
        {
            s_workflow = false;
            var adTableId = 645;	//	AD_WF_Process
            if (MRole.GetDefault().IsTableAccess(adTableId, true))
            {
                s_workflow = true;
            }
            else
            {
                adTableId = 644;	//	AD_WF_Activity
                if (MRole.GetDefault().IsTableAccess(adTableId, true))
                {
                    s_workflow = true;
                }
                else
                {
                    Log.Config("IsWorkflowProcess=" + s_workflow);
                }
            }

            //	Get the window.
            if (s_workflow == true)
            {
                s_workflow_Window_ID = DB.GetSQLValue(null,
                    "SELECT AD_Window_ID FROM AD_Table WHERE AD_Table_ID=?", adTableId);
                if (s_workflow_Window_ID == 0)
                {
                    s_workflow_Window_ID = 297;	//	fallback HARDCODED
                }

                Log.Config(s_workflow + ", Window=" + s_workflow_Window_ID);
            }
        }

        return s_workflow.Value;
    }

    /// <summary>
    /// Whether the role may open the named info window (Java <c>canAccessInfo</c>): the <c>ALLOW_INFO_&lt;name&gt;</c> column of
    /// <c>AD_Role</c> must be <c>Y</c>.
    /// </summary>
    /// <param name="infoWindowName">the upper-case info name, e.g. <c>PRODUCT</c>.</param>
    /// <returns><see langword="true"/> when the role allows it.</returns>
    public static bool CanAccessInfo(string infoWindowName)
    {
        var roleId = Env.GetAD_Role_ID(Env.GetCtx());
        var sql = "SELECT COUNT(AD_Role_ID) FROM AD_Role WHERE AD_Role_ID=" + roleId
            + " AND ALLOW_INFO_" + infoWindowName + "='Y'";
        try
        {
            return DB.GetSQLValueEx(null, sql) > 0;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "canAccessInfo: " + e, e);
            return false;
        }
    }

    /// <summary>Sets text and mnemonic of a button (Java <c>setTextMnemonic</c>).</summary>
    /// <param name="b">the button.</param>
    /// <param name="text">the text with an optional '&amp;' mnemonic.</param>
    public static void SetTextMnemonic(CButton? b, string? text)
    {
        if (string.IsNullOrEmpty(text) || b is null)
        {
            return;
        }

        //	WinForms derives the mnemonic from the '&' marker, so the text is stored with it (the same substitution the other
        //	ported classes carry); Java stripped it and called setMnemonic.
        b.Text = text;
    }

    /// <summary>Gets the mnemonic character of a text (Java <c>getMnemonic</c>).</summary>
    /// <param name="text">the text with '&amp;'.</param>
    /// <returns>the mnemonic, or <c>'\0'</c>.</returns>
    public static char GetMnemonic(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return '\0';
        }

        var pos = text.IndexOf('&');
        return pos == -1 || text.Length <= pos + 1 ? '\0' : text[pos + 1];
    }

    /// <summary>Maps the Java image name to the port's Font Awesome glyph.</summary>
    /// <param name="iconName">the Java icon name, without the size suffix.</param>
    /// <returns>the glyph image, or <see langword="null"/> when the icon has no glyph (as a missing Java image).</returns>
    private static Image? GetMenuIcon(string iconName)
    {
        var glyph = iconName switch
        {
            "PrintScreen" => AIcon.Camera,
            "ScreenShot" => AIcon.Camera,
            "Logout" => AIcon.Logout,
            "Exit" => AIcon.Exit,
            "Info" or "InfoProduct" or "InfoBPartner" or "InfoAsset" or "InfoAccount" or "InfoSchedule" or "InfoMRP"
                or "InfoCRP" or "InfoOrder" or "InfoInvoice" or "InfoInOut" or "InfoPayment" or "InfoCashLine"
                or "InfoAssignment" => AIcon.Query,
            "WorkFlow" => AIcon.Workflow,
            "Home" => AIcon.Home,
            "Calculator" => AIcon.Calculator,
            "Calendar" => AIcon.Calendar,
            "Editor" => AIcon.Editor,
            "Script" => AIcon.Editor,
            "Preference" => AIcon.Preference,
            "Online" => AIcon.Help,
            "EMailSupport" => AIcon.Mail,
            "About" => AIcon.Help,
            _ => '\0',
        };

        return glyph == '\0' ? null : AIcon.GetIcon(glyph, 16);
    }

    /// <summary>Opens a URL in the default browser (Java <c>Env.startBrowser</c>).</summary>
    /// <param name="url">the URL.</param>
    /// <returns><see langword="true"/> when the browser process was started.</returns>
    private static bool StartBrowser(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            {
                UseShellExecute = true,
            });
            return true;
        }
        catch (Exception e)
        {
            Log.Warning("startBrowser: " + e.Message);
            return false;
        }
    }
}