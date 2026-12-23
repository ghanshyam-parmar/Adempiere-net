using Compiere.Apps;
using Compiere.Apps.Search;
using Compiere.Model;
using Compiere.Model.Lookup;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps.Forms;

/// <summary>
/// Merge dialog: one from/to lookup pair per mergeable column (organisation, business partner, user, product), the merge
/// confirmation and the merge itself through <see cref="Merge"/>. Port of <c>org.compiere.apps.form.VMerge</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <see cref="Merge"/> and implements <c>FormPanel</c> and <c>ActionListener</c>; the port implements
/// <see cref="FormPanel"/> and maps the listener to <see cref="ActionPerformed(string)"/>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>BorderLayout</c> → <see cref="DockStyle"/>; <c>GridLayout(3 columns, n rows)</c> → a
/// <see cref="TableLayoutPanel"/> with three columns (empty heading cell, "Merge From" and "Merge To") and one row per merge
/// pair.</item>
/// <item><c>CLabel</c> → <see cref="CLabel"/>; <c>VLookup</c> → the ported <see cref="VLookup"/>; the bold heading font is
/// applied with <see cref="Font"/> as in Java.</item>
/// <item><c>ActionListener</c> with <c>e.getActionCommand()</c> → <see cref="ConfirmPanel.AddActionListener"/> and
/// <see cref="ActionPerformed(string)"/>.</item>
/// <item><c>ADialog.ask(windowNo, panel, "MergeQuestion", detail)</c> (4 arguments, unported) →
/// <see cref="ShowAsk"/>, which folds the detail into the translated question and calls <see cref="ADialog.Ask"/>; the same
/// fold is used for <c>ADialog.info</c>/<c>ADialog.error</c> in <see cref="ShowInfo"/> and <see cref="ShowError"/>.</item>
/// <item>The Java public fields become the ported <see cref="Merge"/> properties: <c>m_WindowNo</c> →
/// <see cref="Merge.WindowNo"/>, <c>m_totalCount</c> → <see cref="Merge.TotalCount"/>, <c>m_errorLog</c> →
/// <see cref="Merge.ErrorLog"/>, <c>m_columnName</c> → <see cref="Merge.ColumnNames"/>; <c>merge</c>/<c>postMerge</c>/
/// <c>updateDeleteTable</c> → <see cref="Merge.MergeRecords"/>/<see cref="Merge.PostMerge"/>/
/// <see cref="Merge.UpdateDeleteTable"/>.</item>
/// <item><c>VLookup.getDisplay()</c> → <see cref="VLookup.GetDisplay"/>; the Java <c>value instanceof Integer</c> test becomes
/// an <see cref="int"/> pattern match.</item>
/// </list>
/// <para>The class has no constant and no nested type in Java.</para>
/// </remarks>
public class VMerge : Merge, FormPanel
{
    /// <summary>The dialog parent panel (Java <c>panel</c>).</summary>
    private readonly CPanel m_panel = new();

    /// <summary>The hosting frame (Java <c>m_frame</c>).</summary>
    private FormFrame? m_frame;

    /// <summary>The column labels (Java <c>m_label</c>).</summary>
    private CLabel[]? m_label;

    /// <summary>The from lookups (Java <c>m_from</c>).</summary>
    private VLookup[]? m_from;

    /// <summary>The to lookups (Java <c>m_to</c>).</summary>
    private VLookup[]? m_to;

    /// <summary>The center panel (Java <c>CenterPanel</c>).</summary>
    private readonly CPanel m_centerPanel = new();

    /// <summary>The "merge from" heading (Java <c>mergeFromLabel</c>).</summary>
    private readonly CLabel m_mergeFromLabel = new();

    /// <summary>The "merge to" heading (Java <c>mergeToLabel</c>).</summary>
    private readonly CLabel m_mergeToLabel = new();

    /// <summary>The confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>
    /// Initialises the panel (Java <c>init</c>).
    /// </summary>
    /// <param name="WindowNo">the window number.</param>
    /// <param name="frame">the hosting frame.</param>
    public void Init(int WindowNo, FormFrame frame)
    {
        this.WindowNo = WindowNo;
        m_frame = frame;
        log.Info("VMerge.init - WinNo=" + WindowNo);
        try
        {
            PreInit();
            JbInit();
            frame.GetContentPane()?.Controls.Add(m_panel);
        }
        catch (Exception ex)
        {
            log.Severe("VMerge.init: " + ex);
        }
    }

    /// <summary>
    /// Creates the merge-pair editors (Java <c>preInit</c>).
    /// </summary>
    public void PreInit()
    {
        const int count = 4;			//	** Update **
        ColumnNames = new string[count];
        m_label = new CLabel[count];
        m_from = new VLookup[count];
        m_to = new VLookup[count];

        //	** Update **
        PreInitLine(0, 2163, DisplayType.TableDir, AD_ORG_ID);		//	C_Order.AD_Org_ID
        PreInitLine(1, 2762, DisplayType.Search, C_BPARTNER_ID);	//	C_Order.C_BPartner_ID
        PreInitLine(2, 971, DisplayType.Search, AD_USER_ID);		//	AD_User_Roles.AD_User_ID
        PreInitLine(3, 2221, DisplayType.Search, M_PRODUCT_ID);		//	C_OrderLine.M_Product_ID
    }

    /// <summary>
    /// Creates one merge pair (Java <c>preInit(index, AD_Column_ID, displayType, ColumnName)</c>).
    /// </summary>
    /// <param name="index">the pair index.</param>
    /// <param name="AD_Column_ID">the column id.</param>
    /// <param name="displayType">the display type.</param>
    /// <param name="columnName">the column name.</param>
    private void PreInitLine(int index, int AD_Column_ID, int displayType, string columnName)
    {
        ColumnNames![index] = columnName;
        var what = Msg.Translate(Env.GetCtx(), columnName);
        m_label![index] = new CLabel(what);
        m_from![index] = new VLookup(columnName, false, false, true,
            MLookupFactory.Get(Env.GetCtx(), WindowNo, 0, AD_Column_ID, displayType));
        m_to![index] = new VLookup(columnName, false, false, true,
            MLookupFactory.Get(Env.GetCtx(), WindowNo, 0, AD_Column_ID, displayType));
    }

    /// <summary>
    /// Builds the UI (Java <c>jbInit</c>).
    /// </summary>
    private void JbInit()
    {
        m_panel.Dock = DockStyle.Fill;
        m_panel.Padding = new Padding(5);
        //
        //	Java (VMerge.java:127-140): panel is a BorderLayout(5,5) — CenterPanel CENTER, confirmPanel SOUTH; CenterPanel is a
        //	GridLayout(hgap 5, vgap 5, 3 columns, m_label.length+1 rows). The port uses the ported managers.
        var mainLayout = new Compiere.Swing.Layout.BorderLayout(5, 5);
        m_panel.SetLayout(mainLayout);
        var centerLayout = new Compiere.Swing.Layout.GridLayout((m_label?.Length ?? 0) + 1, 3, 5, 5);
        m_centerPanel.SetLayout(centerLayout);
        mainLayout.Add(m_panel, m_centerPanel, Compiere.Swing.Layout.BorderLayout.CENTER);
        mainLayout.Add(m_panel, m_confirmPanel, Compiere.Swing.Layout.BorderLayout.SOUTH);
        m_confirmPanel.AddActionListener(OnActionPerformed);
        //
        centerLayout.Add(m_centerPanel, new CLabel());
        centerLayout.Add(m_centerPanel, m_mergeFromLabel);
        centerLayout.Add(m_centerPanel, m_mergeToLabel);
        //
        var heading = global::Adempiere.Plaf.AdempierePLAF.GetFont_Label();	//	no per-class style: the theme font is used
        m_mergeFromLabel.Font = heading;
        m_mergeFromLabel.Text = Msg.GetMsg(Env.GetCtx(), "MergeFrom");
        m_mergeToLabel.Font = heading;
        m_mergeToLabel.Text = Msg.GetMsg(Env.GetCtx(), "MergeTo");
        //
        if (m_label is null || m_from is null || m_to is null)
        {
            return;
        }

        for (var i = 0; i < m_label.Length; i++)
        {
            centerLayout.Add(m_centerPanel, m_label[i]);
            centerLayout.Add(m_centerPanel, m_from[i]);
            centerLayout.Add(m_centerPanel, m_to[i]);
        }
    }

    /// <summary>
    /// Disposes the panel and its window (Java <c>dispose</c>).
    /// </summary>
    public void Dispose()
    {
        if (m_frame is not null)
        {
            m_frame.Dispose();
        }

        m_frame = null;
    }

    /// <summary>
    /// Handles the confirm panel actions (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the Java action command.</param>
    public void ActionPerformed(string actionCommand)
    {
        if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
            return;
        }

        string? columnName = null;
        string? from_Info = null;
        string? to_Info = null;
        var from_ID = 0;
        var to_ID = 0;

        //	get first merge pair
        for (var i = 0; i < ColumnNames!.Length && from_ID == 0 && to_ID == 0; i++)
        {
            var value = m_from![i].GetValue();
            if (value is not null)
            {
                if (value is int intValue)
                {
                    from_ID = intValue;
                }
                else
                {
                    continue;
                }

                value = m_to![i].GetValue();
                if (value is int toValue)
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
                    from_Info = m_from[i].GetDisplay();
                    to_Info = m_to[i].GetDisplay();
                }
            }
        }	//	get first merge pair

        if (from_ID == 0 || from_ID == to_ID)
        {
            return;
        }

        var msg = Msg.GetMsg(Env.GetCtx(), "MergeFrom") + " = " + from_Info
            + Environment.NewLine + Msg.GetMsg(Env.GetCtx(), "MergeTo") + " = " + to_Info;
        if (!ShowAsk("MergeQuestion", msg))
        {
            return;
        }

        UpdateDeleteTable(columnName!);

        m_panel.Cursor = Cursors.WaitCursor;
        m_confirmPanel.GetOKButton().Enabled = false;
        //
        var success = MergeRecords(columnName!, from_ID, to_ID);
        PostMerge(columnName!, to_ID);
        //
        m_confirmPanel.GetOKButton().Enabled = true;
        m_panel.Cursor = Cursors.Default;
        //
        if (success)
        {
            ShowInfo("MergeSuccess", msg + " #" + TotalCount);
        }
        else
        {
            ShowError("MergeError", ErrorLog.ToString());
            return;
        }

        Dispose();
    }

    /// <summary>
    /// Shows a question with a detail (substitute for the unported 4-argument <c>ADialog.ask</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    /// <returns>whether the user answered yes.</returns>
    private bool ShowAsk(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        return ADialog.Ask(WindowNo, m_panel, text);
    }

    /// <summary>
    /// Shows an information dialog with a detail (substitute for the unported 4-argument <c>ADialog.info</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowInfo(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Info(WindowNo, m_panel, text);
    }

    /// <summary>
    /// Shows an error dialog with a detail (substitute for the unported 4-argument <c>ADialog.error</c>).
    /// </summary>
    /// <param name="adMessage">the message key.</param>
    /// <param name="detail">the detail.</param>
    private void ShowError(string adMessage, string? detail)
    {
        var text = Msg.GetMsg(Env.GetCtx(), adMessage);
        if (!string.IsNullOrEmpty(detail))
        {
            text += Environment.NewLine + detail;
        }

        ADialog.Error(WindowNo, m_panel, text);
    }

    /// <summary>
    /// The confirm panel handler (the <see cref="AppsAction.ActionListenerHandler"/> shape).
    /// </summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control (unused).</param>
    private void OnActionPerformed(string actionCommand, Control? source)
    {
        _ = source;
        ActionPerformed(actionCommand);
    }
}
