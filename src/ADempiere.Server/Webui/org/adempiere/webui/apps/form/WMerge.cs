using Compiere.Apps.Forms;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using org.adempiere.webui.apps;
using org.adempiere.webui.desktop;
using org.adempiere.webui.editor;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.window;
using org.zkoss.zk.au.@out;
using org.zkoss.zk.ui.util;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WMerge</c> (Java 299 lines): the merge dialog. It extends the ported
/// <see cref="Merge"/> controller (the non-visual merge of records: update/delete tables, MergeRecords, PostMerge) and
/// adds the web UI: four merge columns (AD_Org_ID TableDir, C_BPartner_ID/AD_User_ID/M_Product_ID search editors) with
/// labels, the "MergeFrom"/"MergeTo" header row, the confirm panel (OK/Cancel), and the event handling: Cancel closes the
/// window; OK reads the first complete from/to integer pair (both set and different), asks the "MergeQuestion"
/// confirmation, selects the delete-instead-of-update tables for the column, shows the BusyDialog, and echoes
/// "runProcess" with an AuEcho; the background MergeRunnable calls merge/PostMerge and then hides the busy message and
/// echoes "onAfterProcess", which reports MergeSuccess/MergeError (error log) and disposes the form.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Merge</c> (Java <c>org.compiere.apps.form.Merge</c>) → the ported <see cref="Merge"/> (moved to the Core
/// project, same namespace <c>Compiere.Apps.Forms</c>); its public fields are the ported properties
/// <see cref="Merge.WindowNo"/>/<see cref="Merge.ColumnNames"/>/<see cref="Merge.TotalCount"/>/
/// <see cref="Merge.ErrorLog"/> and its methods are PascalCase (<see cref="Merge.UpdateDeleteTable"/>,
/// <see cref="Merge.MergeRecords"/>, <see cref="Merge.PostMerge"/>); <c>merge(columnName, from, to)</c> →
/// <see cref="Merge.MergeRecords"/> (the C# member cannot share the type name).</item>
/// <item>ZK <c>Borderlayout</c>/<c>Center</c>/<c>South</c>/<c>Panel</c>/<c>Grid</c>/<c>Rows</c>/<c>Row</c>/<c>Label</c>/
/// <c>ConfirmPanel</c> → the ported components; <c>WSearchEditor</c>/<c>WTableDirEditor</c> → the ported editors;
/// <c>MLookupFactory.get</c> → <see cref="MLookupFactory.Get(IDictionary{string,object?}, int, int, int, int)"/>.</item>
/// <item><c>WMergeUI</c> → the ported <see cref="WMergeUI"/> (<see cref="CustomForm"/> wrapper); <c>form.appendChild</c>,
/// <c>form.getPage()</c> → the ported form members.</item>
/// <item><c>BusyDialog</c> → the ported <see cref="BusyDialog"/> (<c>setPage</c>/<c>doHighlighted</c>);
/// <c>Clients.response(new AuEcho(...))</c> → the ported <see cref="Clients.response(object?)"/> recording with the
/// added <see cref="AuEcho"/> stand-in (the ZK client echo is not ported; the host event loop calls
/// <see cref="runProcess"/>/<see cref="onAfterProcess"/>).</item>
/// <item><c>FDialog.ask/info/error</c> → the ported <see cref="FDialog"/> (via the ported
/// <see cref="Component.Messagebox"/>; ask returns true for the default OK button of OK|CANCEL).</item>
/// <item><c>SessionManager.getAppDesktop().closeActiveWindow()</c> → the ported
/// <see cref="SessionManager.getAppDesktop"/> / <see cref="IDesktop.closeActiveWindow"/>.</item>
/// <item>Java's inner <c>MergeRunnable implements Runnable</c> → a private nested class with a <see cref="Run"/> method;
/// the Java <c>Runnable.run()</c> is invoked from <see cref="runProcess"/> synchronously (the echoed background
/// execution is driven by the host).</item>
/// </list>
/// </remarks>
public class WMerge : Merge, IFormController
{
    private WMergeUI? form;

    private Component.Label[]? m_label = null;

    private WEditor?[]? m_from = null;

    private WEditor?[]? m_to = null;

    private readonly Component.Borderlayout mainLayout = new();

    private readonly Component.Panel CenterPanel = new();

    private readonly Component.Grid centerLayout = Component.GridFactory.newGridLayout();

    private readonly Component.Label mergeFromLabel = new();

    private readonly Component.Label mergeToLabel = new();

    private readonly Component.ConfirmPanel confirmPanel = new(true);

    private string? m_msg;

    private bool m_success;

    private BusyDialog? progressWindow;

    private MergeRunnable? runnable;

    /// <summary>Java <c>WMerge()</c>: logs the initialisation, then preInit and zkInit (logging failures).</summary>
    public WMerge()
    {
        log.Info("VMerge.init - WinNo=" + WindowNo);
        try
        {
            preInit();
            zkInit();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", ex);
        }
    }  //  init

    /// <summary>Java private <c>preInit()</c>: the four merge columns (labels, from/to editors) — AD_Org_ID (TableDir,
    /// column 2163), C_BPartner_ID (Search, 2762), AD_User_ID (Search, 971), M_Product_ID (Search, 2221).</summary>
    private void preInit()
    {
        var count = 4;  //  ** Update **
        ColumnNames = new string[count];
        m_label = new Component.Label[count];
        m_from = new WEditor?[count];
        m_to = new WEditor?[count];

        //  ** Update **
        preInit(0, 2163, DisplayType.TableDir, AD_ORG_ID);        //  C_Order.AD_Org_ID
        preInit(1, 2762, DisplayType.Search, C_BPARTNER_ID);      //  C_Order.C_BPartner_ID
        preInit(2, 971, DisplayType.Search, AD_USER_ID);          //  AD_User_Roles.AD_User_ID
        preInit(3, 2221, DisplayType.Search, M_PRODUCT_ID);       //  C_OrderLine.M_Product_ID
    }  //  preInit

    /// <summary>Java private <c>preInit(int index, int AD_Column_ID, int displayType, String ColumnName)</c>: the column
    /// name, translated label and the from/to editors (WSearchEditor for Search, WTableDirEditor otherwise) built from
    /// the lookup of the column.</summary>
    private void preInit(int index, int AD_Column_ID, int displayType, string ColumnName)
    {
        ColumnNames![index] = ColumnName;
        var what = Msg.Translate(Env.GetCtx(), ColumnName);
        m_label![index] = new Component.Label(what);
        Lookup lookup = MLookupFactory.Get(Env.GetCtx(), WindowNo, 0, AD_Column_ID, displayType);
        if (displayType == DisplayType.Search)
        {
            m_from![index] = new WSearchEditor(ColumnName, false, false, true, lookup);
            m_to![index] = new WSearchEditor(ColumnName, false, false, true, lookup);
        }
        else
        {
            m_from![index] = new WTableDirEditor(ColumnName, false, false, true, lookup);
            m_to![index] = new WTableDirEditor(ColumnName, false, false, true, lookup);
        }
    }  //  preInit

    /// <summary>Java <c>zkInit()</c>: the WMergeUI form, full-size border layout, confirm panel in the south (with the
    /// action listener), center grid panel in the center, header row (empty label, MergeFrom, MergeTo bold labels) and
    /// one row per merge column with its label, from editor component and to editor component.</summary>
    private void zkInit()
    {
        form = new WMergeUI(this);
        form.appendChild(mainLayout);
        mainLayout.setHeight("100%");
        mainLayout.setWidth("100%");
        //
        var south = new Component.South();
        mainLayout.appendChild(south);
        south.appendChild(confirmPanel);
        confirmPanel.addActionListener(this);
        //
        var rows = centerLayout.newRows();

        //
        CenterPanel.appendChild(centerLayout);

        var center = new Component.Center();
        mainLayout.appendChild(center);
        center.appendChild(CenterPanel);

        var row = rows.newRow();
        row.appendChild(new Component.Label());
        row.appendChild(mergeFromLabel);
        row.appendChild(mergeToLabel);
        //
        mergeFromLabel.setText(Msg.GetMsg(Env.GetCtx(), "MergeFrom"));
        mergeFromLabel.setStyle("font-weight: bold");
        mergeToLabel.setText(Msg.GetMsg(Env.GetCtx(), "MergeTo"));
        mergeToLabel.setStyle("font-weight: bold");
        //
        for (var i = 0; i < m_label!.Length; i++)
        {
            row = rows.newRow();
            row.appendChild(m_label[i]);
            row.appendChild(m_from![i]!.getComponent());
            row.appendChild(m_to![i]!.getComponent());
        }
    }  //  jbInit

    /// <summary>Java <c>dispose()</c>: closes the active desktop window.</summary>
    public void dispose()
    {
        if (SessionManager.getAppDesktop() is IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    }  //  dispose

    /// <summary>
    /// Java <c>onEvent(Event e)</c>: Cancel disposes; otherwise the first column with a complete, different from/to
    /// integer pair is confirmed with "MergeQuestion", its delete-table list selected, the BusyDialog highlighted and
    /// the "runProcess" echo posted (the merge itself runs in the MergeRunnable).
    /// </summary>
    public void onEvent(object? eventArg)
    {
        var target = eventArg is ZkEvent zk ? zk.getTarget() : eventArg;
        var targetId = target as string ?? (target as Component.Button)?.getId();
        if (targetId == Component.ConfirmPanel.A_CANCEL)
        {
            dispose();
            return;
        }

        //
        string? columnName = null;
        string? from_Info = null;
        string? to_Info = null;
        var from_ID = 0;
        var to_ID = 0;
        //  get first merge pair
        for (var i = 0; i < ColumnNames!.Length && from_ID == 0 && to_ID == 0; i++)
        {
            var value = m_from![i]!.getValue();
            if (value != null)
            {
                if (value is int fromValue)
                {
                    from_ID = fromValue;
                }
                else
                {
                    continue;
                }

                value = m_to![i]!.getValue();
                if (value != null && value is int toValue)
                {
                    to_ID = toValue;
                }
                else
                {
                    from_ID = 0;
                }

                if (from_ID != 0)
                {
                    columnName = ColumnNames[i];
                    from_Info = m_from[i]!.getDisplay();
                    to_Info = m_to[i]!.getDisplay();
                }
            }
        }  //  get first merge pair

        if (from_ID == 0 || from_ID == to_ID)
        {
            return;
        }

        m_msg = Msg.GetMsg(Env.GetCtx(), "MergeFrom") + " = " + from_Info
            + "\n" + Msg.GetMsg(Env.GetCtx(), "MergeTo") + " = " + to_Info;
        if (!FDialog.ask(WindowNo, form, "MergeQuestion", m_msg))
        {
            return;
        }

        UpdateDeleteTable(columnName!);

        progressWindow = new BusyDialog();
        progressWindow.setPage(form!.getPage());
        progressWindow.doHighlighted();

        runnable = new MergeRunnable(this, columnName!, from_ID, to_ID);
        Clients.response(new AuEcho(form, "runProcess", null));
    }  //  actionPerformed

    /// <summary>Java inner class <c>MergeRunnable</c>: runs the merge (MergeRecords) and PostMerge for the selected
    /// column/ids, then hides the busy message and echoes "onAfterProcess".</summary>
    private sealed class MergeRunnable
    {
        private readonly WMerge owner;
        private readonly int to_ID;
        private readonly int from_ID;
        private readonly string columnName;

        public MergeRunnable(WMerge owner, string columnName, int from_ID, int to_ID)
        {
            this.owner = owner;
            this.columnName = columnName;
            this.from_ID = from_ID;
            this.to_ID = to_ID;
        }

        /// <summary>Java <c>run()</c>.</summary>
        public void Run()
        {
            try
            {
                owner.m_success = owner.MergeRecords(columnName, from_ID, to_ID);
                owner.PostMerge(columnName, to_ID);
            }
            finally
            {
                Clients.showBusy(null, false);
                Clients.response(new AuEcho(owner.form, "onAfterProcess", null));
            }
        }
    }

    /// <summary>Java <c>runProcess()</c>: runs the prepared MergeRunnable (the echoed runProcess event).</summary>
    public void runProcess()
    {
        runnable?.Run();
    }

    /// <summary>Java <c>onAfterProcess()</c>: reports MergeSuccess (message + total count) or MergeError (error log) and
    /// disposes the form on success.</summary>
    public void onAfterProcess()
    {
        if (m_success)
        {
            FDialog.info(WindowNo, form, "MergeSuccess",
                m_msg + " #" + TotalCount);
        }
        else
        {
            FDialog.error(WindowNo, form, "MergeError",
                ErrorLog.ToString());
            return;
        }

        dispose();
    }

    /// <summary>Java <c>getForm()</c>: the WMergeUI container form.</summary>
    public ADForm getForm()
    {
        return form!;
    }

    /// <summary><see cref="IFormController"/> explicit member (the port interface uses <c>GetForm</c>).</summary>
    ADForm? IFormController.GetForm() => form;
}  //  VMerge
