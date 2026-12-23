using Compiere.Apps;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid;

/// <summary>
/// Record access dialog: edits the per-role access of one record (<c>AD_Record_Access</c>) — role, active, exclude,
/// read-only and dependent-entities flags — with previous/next navigation, new and delete. Port of
/// <c>org.compiere.grid.RecordAccessDialog</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CDialog</c>; the constructor loads the model (<c>dynInit</c>), builds the UI (<c>jbInit</c>) and
/// shows the dialog centred on its owner. The port keeps every field, both <c>setLine</c> overloads, the action handling,
/// <c>cmd_save</c> and <c>cmd_delete</c>.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CDialog</c> → the ported <see cref="CDialog"/> (a <see cref="Form"/>); <c>JFrame</c> owner → <see cref="Form"/>
/// owner (WinForms has one window type); <c>JLabel</c> → <see cref="CLabel"/>; <c>JCheckBox"/> →
/// <see cref="CCheckBox"/>; <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JButton</c> → <see cref="CButton"/>;
/// <c>JPanel</c> → <see cref="CPanel"/>.</item>
/// <item><c>BorderLayout</c> → docking (the centre panel fills, <see cref="ConfirmPanel"/> docks bottom);
/// <c>ALayout</c>/<c>ALayoutConstraint</c> → the ported <see cref="ALayout"/>/<see cref="ALayoutConstraint"/>, which keep the
/// same grid coordinates. Java's <c>centerPanel.add(comp, null)</c> (append to the next column of the last row) is
/// <see cref="ALayout.AddLayoutComponent(Control,object?)"/> with a <see langword="null"/> constraint, called in the same
/// order as the Java <c>add</c>s.</item>
/// <item><c>AEnv.getButton(name)</c> — the ported <see cref="AEnv"/> does not declare it, so <see cref="NewButton"/> builds the
/// same button through the ported <see cref="AppsAction"/> (which is what Java's <c>AEnv.getButton</c> used): its text and
/// icon come from the action's message, exactly as Java's helper did.</item>
/// <item><c>AEnv.showCenterWindow(owner, this)</c> — the ported <see cref="AEnv"/> only centres on the screen, so the dialog is
/// shown with <see cref="FormStartPosition.CenterParent"/> against its owner (or screen-centred when there is no owner),
/// which is the position Java's helper produced.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> taking the source and the action
/// command: Java compared <c>e.getSource()</c> with its buttons and read <c>e.getActionCommand()</c> for the
/// <see cref="ConfirmPanel.A_OK"/> test, so both are passed in. <see cref="ConfirmPanel.AddActionListener"/> supplies the
/// command.</item>
/// <item><c>setSelected(boolean)</c> of a <c>JCheckBox</c> → <see cref="CheckBox.Checked"/>; <c>isSelected()</c> →
/// <see cref="CheckBox.Checked"/>.</item>
/// <item><c>MRecordAccess.isActive()/isExclude()/isReadOnly()/isDependentEntities()</c> (the generated boolean helpers of the
/// Java model) are the <see cref="string"/> column values in the port, so they are tested with
/// <see cref="IsYes"/> against <c>"Y"</c>, and the setters write <c>"Y"</c>/<c>"N"</c> — the same values Java's helpers
/// read and wrote.</item>
/// <item><c>PreparedStatement</c> + <c>ResultSet</c> → <see cref="DB.PrepareStatement(string,string?)"/> with the positional
/// parameter list and <see cref="SqlStatement.ExecuteReader"/>; <c>DB.close(...)</c> collapses into <c>using</c>, and the Java
/// re-close attempts in the <c>catch</c>/second <c>try</c> block disappear with it.</item>
/// <item><c>DB.getKeyNamePairs(sql, false)</c> (no empty pair) → <see cref="DB.GetKeyNamePairs"/> with the port's default
/// arguments (the port reads every row when the second argument is <see langword="false"/>); the pairs are passed to
/// <see cref="CComboBox"/> as its item array.</item>
/// <item><c>ArrayList</c> → <see cref="List{T}"/>; <c>StringBuffer</c> → <see cref="System.Text.StringBuilder"/>;
/// <c>Dimension</c> → <see cref="Size"/>.</item>
/// <item><c>centerPanel.setPreferredSize(size)</c> → <see cref="Control.MinimumSize"/>: <see cref="Control.PreferredSize"/>
/// is read-only in WinForms, so the computed size (the layout's preferred size with the width raised to 600) becomes the
/// panel's minimum size, which is what the Java hint actually pinned (the same substitution as
/// <see cref="GridController"/>).</item>
/// <item><c>jbutton.addActionListener(this)</c> on the navigation buttons → <see cref="Control.Click"/> with
/// <see cref="ActionPerformed"/>, passing the empty action command and the button as the source, exactly as the other ported
/// dialogs do (Java compared <c>e.getSource()</c> and never read the command of these buttons).</item>
/// </list>
/// </remarks>
public class RecordAccessDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -5208621373205009190L;

    /// <summary>The table of the record (Java <c>m_AD_Table_ID</c>).</summary>
    private readonly int m_AD_Table_ID;

    /// <summary>The record (Java <c>m_Record_ID</c>).</summary>
    private readonly int m_Record_ID;

    /// <summary>The record accesses of all roles (Java <c>m_recordAccesss</c>).</summary>
    private readonly List<MRecordAccess> m_recordAccesss = [];

    /// <summary>Current row (Java <c>m_currentRow</c>).</summary>
    private int m_currentRow;

    /// <summary>The current record access, or <see langword="null"/> for a new line (Java <c>m_currentData</c>).</summary>
    private MRecordAccess? m_currentData;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(RecordAccessDialog));

    /// <summary>Centre panel with the <see cref="ALayout"/> grid (Java <c>centerPanel</c>).</summary>
    private readonly CPanel m_centerPanel;

    /// <summary>The layout of the centre panel (Java's <c>new ALayout()</c> given to the panel).</summary>
    private readonly ALayout m_mainLayout = new();

    /// <summary>Role label (Java <c>roleLabel</c>).</summary>
    private readonly CLabel m_roleLabel = new(Msg.Translate(Env.GetCtx(), "AD_Role_ID"));

    /// <summary>Role selector, created in <see cref="DynInit"/> (Java <c>roleField</c>).</summary>
    private CComboBox? m_roleField;

    /// <summary>"IsActive" check box (Java <c>cbActive</c>).</summary>
    private readonly CCheckBox m_cbActive = new(Msg.Translate(Env.GetCtx(), "IsActive"));

    /// <summary>"IsExclude" check box (Java <c>cbExclude</c>).</summary>
    private readonly CCheckBox m_cbExclude = new(Msg.Translate(Env.GetCtx(), "IsExclude"));

    /// <summary>"IsReadOnly" check box (Java <c>cbReadOnly</c>).</summary>
    private readonly CCheckBox m_cbReadOnly = new(Msg.Translate(Env.GetCtx(), "IsReadOnly"));

    /// <summary>"IsDependentEntities" check box (Java <c>cbDependent</c>).</summary>
    private readonly CCheckBox m_cbDependent = new(Msg.Translate(Env.GetCtx(), "IsDependentEntities"));

    /// <summary>Delete button (Java <c>bDelete</c>).</summary>
    private readonly CButton m_bDelete = NewButton("Delete");

    /// <summary>New button (Java <c>bNew</c>).</summary>
    private readonly CButton m_bNew = NewButton("New");

    /// <summary>Row number label (Java <c>rowNoLabel</c>).</summary>
    private readonly CLabel m_rowNoLabel = new();

    /// <summary>Previous button (Java <c>bUp</c>).</summary>
    private readonly CButton m_bUp = NewButton("Previous");

    /// <summary>Next button (Java <c>bDown</c>).</summary>
    private readonly CButton m_bDown = NewButton("Next");

    /// <summary>Confirm panel with OK/Cancel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel m_confirmPanel = new(true);

    /// <summary>
    /// Creates the dialog for one record (Java <c>RecordAccessDialog(JFrame, int, int)</c>): loads the access rows, builds the
    /// UI and shows the dialog.
    /// </summary>
    /// <param name="owner">the owner window, or <see langword="null"/>.</param>
    /// <param name="AD_Table_ID">the table id.</param>
    /// <param name="Record_ID">the record id.</param>
    public RecordAccessDialog(Form? owner, int AD_Table_ID, int Record_ID)
        : base(owner, Msg.Translate(Env.GetCtx(), "RecordAccessDialog"))
    {
        m_centerPanel = new CPanel(m_mainLayout);
        log.Info("AD_Table_ID=" + AD_Table_ID + ", Record_ID=" + Record_ID);
        m_AD_Table_ID = AD_Table_ID;
        m_Record_ID = Record_ID;
        try
        {
            DynInit();
            JbInit();
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        //	Java: AEnv.showCenterWindow(owner, this) — the ported AEnv only centres on the screen (see the class remarks).
        if (owner is not null)
        {
            StartPosition = FormStartPosition.CenterParent;
            Show(owner);
        }
        else
        {
            AEnv.ShowCenterScreen(this);
        }
    }

    /// <summary>
    /// Dynamic init: loads the roles and the record accesses, then shows the first line (Java <c>dynInit</c>).
    /// </summary>
    private void DynInit()
    {
        //	Load Roles.
        var sql = MRole.GetDefault().AddAccessSQL(
            "SELECT AD_Role_ID, Name FROM AD_Role ORDER BY 2",
            "AD_Role", MRole.SQL_NOTQUALIFIED, MRole.SQL_RO);
        var pairs = DB.GetKeyNamePairs(sql);
        m_roleField = new CComboBox(pairs.Cast<object?>().ToArray());

        //	Load Record Access for all roles.
        sql = "SELECT * FROM AD_Record_Access "
            + "WHERE AD_Table_ID=? AND Record_ID=? AND AD_Client_ID=?";
        try
        {
            var parameters = new List<object?>
            {
                m_AD_Table_ID,
                m_Record_ID,
                Env.GetAD_Client_ID(Env.GetCtx()),
            };
            using var pstmt = DB.PrepareStatement(sql, parameters);
            using var rs = pstmt.ExecuteReader();
            while (rs.Read())
            {
                m_recordAccesss.Add(new MRecordAccess(Env.GetCtx(), rs, null));
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, sql, e);
        }

        log.Fine("#" + m_recordAccesss.Count);
        SetLine(0, false);
    }

    /// <summary>
    /// Static init: lays the dialog out and wires the buttons (Java <c>jbInit</c>).
    /// </summary>
    /// <exception cref="Exception">propagated to the constructor, which logs it as Java did.</exception>
    private void JbInit()
    {
        //	Java: contentPane.setLayout(BorderLayout) with centerPanel CENTER and confirmPanel SOUTH. The fill child is added
        //	first so the bottom child keeps its edge space (WinForms dock layout order).
        m_centerPanel.Dock = DockStyle.Fill;
        m_confirmPanel.Dock = DockStyle.Bottom;
        Controls.Add(m_centerPanel);
        Controls.Add(m_confirmPanel);
        //
        var roleField = m_roleField ?? throw new InvalidOperationException("Role field not created");
        AddControl(m_bUp, new ALayoutConstraint(0, 0));
        AddControl(m_bNew, new ALayoutConstraint(0, 6));
        AddControl(m_roleLabel, new ALayoutConstraint(1, 0));
        AddControl(roleField, null);
        AddControl(m_cbActive, null);
        AddControl(m_cbExclude, null);
        AddControl(m_cbReadOnly, null);
        AddControl(m_cbDependent, null);
        AddControl(m_bDelete, null);
        AddControl(m_bDown, new ALayoutConstraint(2, 0));
        AddControl(m_rowNoLabel, new ALayoutConstraint(2, 6));
        //
        var size = m_centerPanel.GetPreferredSize(Size.Empty);
        size.Width = 600;
        m_centerPanel.MinimumSize = size;
        //
        m_bUp.Click += (_, _) => ActionPerformed(string.Empty, m_bUp);
        m_bDown.Click += (_, _) => ActionPerformed(string.Empty, m_bDown);
        m_bDelete.Click += (_, _) => ActionPerformed(string.Empty, m_bDelete);
        m_bNew.Click += (_, _) => ActionPerformed(string.Empty, m_bNew);
        m_confirmPanel.AddActionListener(ActionPerformed);
    }

    /// <summary>
    /// Adds a control to the centre panel with its <see cref="ALayout"/> constraint (Java's
    /// <c>centerPanel.add(comp, constraint)</c>; WinForms' <c>Controls.Add</c> takes no constraint, so it is registered on the
    /// layout — see <see cref="ALayout"/>).
    /// </summary>
    /// <param name="control">the control.</param>
    /// <param name="constraint">the constraint, or <see langword="null"/> to append it.</param>
    private void AddControl(Control control, ALayoutConstraint? constraint)
    {
        m_centerPanel.Controls.Add(control);
        m_mainLayout.AddLayoutComponent(control, constraint);
    }

    /// <summary>
    /// Sets the displayed line: moves the current row, updates the row label and the navigation buttons
    /// (Java <c>setLine(int, boolean)</c>).
    /// </summary>
    /// <param name="rowDelta">delta to the current row.</param>
    /// <param name="newRecord">whether a new record line is shown.</param>
    private void SetLine(int rowDelta, bool newRecord)
    {
        log.Fine("delta=" + rowDelta + ", new=" + newRecord
            + " - currentRow=" + m_currentRow + ", size=" + m_recordAccesss.Count);
        var maxIndex = 0;
        //	nothing defined
        if (m_recordAccesss.Count == 0)
        {
            m_currentRow = 0;
            maxIndex = 0;
            newRecord = true;
            SetLine((MRecordAccess?)null);
        }
        else if (newRecord)
        {
            m_currentRow = m_recordAccesss.Count;
            maxIndex = m_currentRow;
            SetLine((MRecordAccess?)null);
        }
        else
        {
            m_currentRow += rowDelta;
            maxIndex = m_recordAccesss.Count - 1;
            if (m_currentRow < 0)
            {
                m_currentRow = 0;
            }
            else if (m_currentRow > maxIndex)
            {
                m_currentRow = maxIndex;
            }

            //
            var ra = m_recordAccesss[m_currentRow];
            SetLine(ra);
        }

        //	Label
        var txt = new System.Text.StringBuilder();
        if (newRecord)
        {
            _ = txt.Append('+');
        }

        _ = txt.Append(m_currentRow + 1).Append('/').Append(maxIndex + 1);
        m_rowNoLabel.Text = txt.ToString();
        //	set up/down
        m_bUp.Enabled = m_currentRow > 0;
        m_bDown.Enabled = m_currentRow < maxIndex;
    }

    /// <summary>
    /// Shows a record access in the editors, or the defaults of a new line (Java <c>setLine(MRecordAccess)</c>).
    /// </summary>
    /// <param name="ra">the record access, or <see langword="null"/> for a new line.</param>
    private void SetLine(MRecordAccess? ra)
    {
        var AD_Role_ID = 0;
        var active = true;
        var exclude = true;
        var readOnly = false;
        var dependent = false;
        //
        if (ra is not null)
        {
            AD_Role_ID = ra.AD_Role_ID;
            active = IsYes(ra.IsActive);
            exclude = IsYes(ra.IsExclude);
            readOnly = IsYes(ra.IsReadOnly);
            dependent = IsYes(ra.IsDependentEntities);
        }

        m_cbActive.Checked = active;
        m_cbExclude.Checked = exclude;
        m_cbReadOnly.Checked = readOnly;
        m_cbDependent.Checked = dependent;
        m_bDelete.Enabled = ra is not null;
        //
        KeyNamePair? selection = null;
        var roleField = m_roleField;
        if (roleField is not null)
        {
            for (var i = 0; i < roleField.GetItemCount(); i++)
            {
                if (roleField.GetItemAt(i) is KeyNamePair pp && pp.Key == AD_Role_ID)
                {
                    selection = pp;
                }
            }

            if (selection is not null && ra is not null)
            {
                roleField.SetSelectedItem(selection);
                m_currentData = ra;
                log.Fine(ra.ToString() ?? string.Empty);
            }
            else
            {
                m_currentData = null;
            }
        }
        else
        {
            m_currentData = null;
        }
    }

    /// <summary>
    /// Action listener of the navigation buttons and of the confirm panel (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (Java's <c>e.getActionCommand()</c>).</param>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>), or <see langword="null"/>.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        if (ReferenceEquals(source, m_bUp))
        {
            SetLine(-1, false);
        }
        else if (ReferenceEquals(source, m_bDown))
        {
            SetLine(+1, false);
        }
        else if (ReferenceEquals(source, m_bNew))
        {
            SetLine(0, true);
        }
        else
        {
            if (ReferenceEquals(source, m_bDelete))
            {
                CmdDelete();
            }
            else if (ConfirmPanel.A_OK.Equals(actionCommand, StringComparison.Ordinal))
            {
                if (!CmdSave())
                {
                    return;
                }
            }

            Dispose();
        }
    }

    /// <summary>
    /// Save command (Java <c>cmd_save</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the record was saved.</returns>
    private bool CmdSave()
    {
        var roleField = m_roleField;
        var pp = roleField?.GetValue() as KeyNamePair;
        if (roleField is not null)
        {
            roleField.SetBackground(pp is null);
        }

        if (pp is null)
        {
            return false;
        }

        var AD_Role_ID = pp.Key;
        //
        var isActive = m_cbActive.Checked;
        var isExclude = m_cbExclude.Checked;
        var isReadOnly = m_cbReadOnly.Checked;
        var isDependentEntities = m_cbDependent.Checked;
        //
        if (m_currentData is null)
        {
            m_currentData = new MRecordAccess(Env.GetCtx(), AD_Role_ID, m_AD_Table_ID, m_Record_ID, null);
            m_recordAccesss.Add(m_currentData);
            m_currentRow = m_recordAccesss.Count - 1;
        }

        m_currentData.IsActive = YesNo(isActive);
        m_currentData.IsExclude = YesNo(isExclude);
        m_currentData.IsReadOnly = YesNo(isReadOnly);
        m_currentData.IsDependentEntities = YesNo(isDependentEntities);
        var success = m_currentData.Save();
        //
        log.Fine("Success=" + success);
        return success;
    }

    /// <summary>
    /// Delete command (Java <c>cmd_delete</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the record was deleted.</returns>
    private bool CmdDelete()
    {
        var success = false;
        if (m_currentData is null)
        {
            log.Log(LogLevel.Severe, "No data");
        }
        else
        {
            success = m_currentData.Delete(true);
            m_currentData = null;
            m_recordAccesss.RemoveAt(m_currentRow);
            log.Fine("Success=" + success);
        }

        return success;
    }

    /// <summary>Whether a Java <c>"Y"</c>/<c>"N"</c> column value is the boolean <see langword="true"/>.</summary>
    /// <param name="value">the column value.</param>
    /// <returns>the flag.</returns>
    private static bool IsYes(string? value) => string.Equals(value, "Y", StringComparison.Ordinal);

    /// <summary>The Java <c>"Y"</c>/<c>"N"</c> value of a flag.</summary>
    /// <param name="value">the flag.</param>
    /// <returns>the column value.</returns>
    private static string YesNo(bool value) => value ? "Y" : "N";

    /// <summary>
    /// Builds one of the dialog buttons the way Java's <c>AEnv.getButton(name)</c> did — through an
    /// <see cref="AppsAction"/>, which supplies the translated text and the action's icon.
    /// </summary>
    /// <param name="action">the action/AD_Message name.</param>
    /// <returns>the button.</returns>
    private static CButton NewButton(string action)
    {
        var appsAction = new AppsAction(action, null, text: null);
        return (CButton)appsAction.GetButton()!;
    }
}
