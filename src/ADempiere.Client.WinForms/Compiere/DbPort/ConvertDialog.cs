using Compiere.Db;
using Compiere.Db.Core;
using Compiere.Swing;

namespace Compiere.DbPort;

/// <summary>
/// Conversion dialog: reads an Oracle DDL script, converts it with the ported <see cref="Convert"/> of a target database
/// (or executes it directly against a connection) and shows the progress in its info pane. Port of
/// <c>org.compiere.dbPort.ConvertDialog</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>CFrame</c> and implements <c>ActionListener</c>; the constructor builds the frame, pre-fills the file
/// selector with the four Adempiere create scripts, sets up a PostgreSQL connection, runs <c>cmd_execute()</c> to set the
/// enabled states and shows the frame. The port keeps every field, <see cref="JbInit"/>, the action handling,
/// <see cref="CmdExecute"/>, <see cref="CmdSelectFile"/> and <see cref="CmdStart"/> with the same logic.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>CFrame</c> → the ported <see cref="CFrame"/> (a <see cref="Form"/>); <c>JPanel</c> → <see cref="CPanel"/>;
/// <c>JLabel</c> → <see cref="CLabel"/>; <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JCheckBox"/> →
/// <see cref="CCheckBox"/>; <c>JButton</c> → <see cref="CButton"/>; <c>JTextArea</c> → <see cref="CTextArea"/>;
/// <c>JScrollPane</c> → <see cref="CScrollPane"/> (the ported pane is its own viewport).</item>
/// <item><c>BorderLayout</c> has no layout-manager counterpart; the parameter panel is docked at the top and the scroll pane
/// fills the rest (the same docking substitution the other ported frames use). <c>GridBagLayout</c> becomes a
/// <see cref="TableLayoutPanel"/> with the very same row/column coordinates; the Java <c>Box.createHorizontalStrut</c>/
/// <c>createVerticalStrut</c> spacer components have no WinForms counterpart and are expressed as the grid's row/column
/// sizes, with the Java <c>Insets</c> kept as control margins.</item>
/// <item><c>setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE)</c> → a <see cref="Form.FormClosing"/> handler that exits the
/// application, which is what that Swing constant does.</item>
/// <item><c>ActionListener.actionPerformed(ActionEvent)</c> → <see cref="ActionPerformed"/> taking the source; Java compares
/// <c>e.getSource()</c> with its fields and the port compares the same references. A <c>JCheckBox</c> fires an action on
/// change and a <c>JComboBox</c> on selection change/Enter; the port subscribes <see cref="CheckBox.CheckedChanged"/> and
/// <see cref="ListControl.SelectedIndexChanged"/>.</item>
/// <item><c>setCursor(Cursor.getPredefinedCursor(WAIT_CURSOR))</c> → <see cref="Control.Cursor"/> with
/// <see cref="Cursors.WaitCursor"/>; the default cursor is <see cref="Cursors.Default"/>.</item>
/// <item><c>scrollPane.setPreferredSize(new Dimension(200, 200))</c> → <see cref="Control.MinimumSize"/>: a WinForms
/// preferred size is read-only, and the minimum is the substitution the ported <c>VBOMDrop</c>/<c>PAPanel</c> document.</item>
/// <item><c>JFileChooser</c> (single file, open dialog) → <see cref="OpenFileDialog"/>; <c>File.isFile()</c> →
/// <see cref="File.Exists(string)"/>.</item>
/// <item><c>FileReader</c>/<c>BufferedReader.readLine()</c> → <see cref="File.ReadAllLines(string)"/>: every line is appended
/// with <c>'\n'</c>, so the converted script is byte-for-byte the Java one (Java's <c>readLine</c> drops the terminator and
/// the loop re-adds it).</item>
/// <item><c>FileWriter</c>/<c>BufferedWriter</c> → <see cref="StreamWriter"/> with <see cref="TextWriter.NewLine"/> set to
/// <see cref="Environment.NewLine"/>, which is Java's <c>newLine()</c>.</item>
/// <item><c>CConnection.getDatabase()</c> returns the ported <see cref="AdempiereDatabase"/>, whose <c>getConvert()</c> is
/// <see cref="AdempiereDatabase.GetConvert"/> (the port's <see cref="Convert"/>); <c>Connection.TRANSACTION_READ_COMMITTED</c>
/// is the ported <see cref="CConnection.TransactionIsolationReadCommitted"/> and <c>getConnection(...)</c> returns the port's
/// <see cref="System.Data.Common.DbConnection"/>? (see <see cref="Convert.Execute"/>).</item>
/// <item><c>Adempiere.getSummary()</c> → <see cref="global::Compiere.Adempiere.GetSummary"/>.</item>
/// <item><b>Null guards (port-only):</b> Java cast the combo values and the connection without checks and wrapped the target
/// database lookup in <c>try/catch (Exception)</c>; the port keeps the try/catch and adds explicit
/// <see langword="null"/> tests, because a <see langword="null"/> dereference is a crash Java's catch would not have hidden
/// either.</item>
/// <item><c>main(String[])</c> is the Java test harness (<c>new ConvertDialog()</c>); it is omitted because the port's entry
    /// point is <c>Adempiere.Main</c> (the same omission as the other ported classes).</item>
/// </list>
/// </remarks>
public class ConvertDialog : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 4748833703849693696L;

    /// <summary>Parameter panel (Java <c>parameterPanel</c>).</summary>
    private readonly CPanel m_parameterPanel = new();

    /// <summary>Grid of the parameter panel (Java <c>gridBagLayout1</c>).</summary>
    private readonly TableLayoutPanel m_gridBagLayout1 = new();

    /// <summary>"Select File" label (Java <c>lSelectFile</c>).</summary>
    private readonly CLabel m_lSelectFile = new();

    /// <summary>File selector (Java <c>fSelectFile</c>).</summary>
    private readonly CComboBox m_fSelectFile = new();

    /// <summary>"add file" button (Java <c>bSelectFile</c>).</summary>
    private readonly CButton m_bSelectFile = new();

    /// <summary>"Execute Directly" check box (Java <c>fExecute</c>).</summary>
    private readonly CCheckBox m_fExecute = new();

    /// <summary>"Connection" label (Java <c>lConnect</c>).</summary>
    private readonly CLabel m_lConnect = new();

    /// <summary>Connection editor (Java <c>fConnect</c>).</summary>
    private readonly CConnectionEditor m_fConnect = new();

    /// <summary>"Start" button (Java <c>bStart</c>).</summary>
    private readonly CButton m_bStart = new();

    /// <summary>Scroll pane of the info pane (Java <c>scrollPane</c>).</summary>
    private readonly CScrollPane m_scrollPane = new();

    /// <summary>Info pane (Java <c>infoPane</c>).</summary>
    private readonly CTextArea m_infoPane = new();

    /// <summary>"Target" label (Java <c>lTarget</c>).</summary>
    private readonly CLabel m_lTarget = new();

    /// <summary>Target database selector (Java <c>fTarget</c>).</summary>
    private readonly CComboBox m_fTarget = new(Database.DB_NAMES.Cast<object?>().ToArray());

    /// <summary>"Verbose" check box (Java <c>fVerbose</c>).</summary>
    private readonly CCheckBox m_fVerbose = new();

    /// <summary>
    /// Creates and shows the dialog (Java <c>ConvertDialog()</c>): builds the UI, pre-fills the file list and the default
    /// PostgreSQL connection, toggles the execute mode and shows the frame.
    /// </summary>
    public ConvertDialog()
    {
        try
        {
            JbInit();
            //
            m_fSelectFile.AddElement("D:\\adempiere\\db\\database\\create\\views.sql");
            m_fSelectFile.AddElement("D:\\adempiere\\db\\database\\create\\temporary.sql");
            m_fSelectFile.AddElement("D:\\adempiere\\db\\database\\create\\sequences.sql");
            m_fSelectFile.AddElement("D:\\adempiere\\db\\database\\create\\adempiere.sql");
            //  Set up environment.
            m_fConnect.SetValue(CConnection.Get(Database.DB_POSTGRESQL,
                "linux", DB_PostgreSQL.DEFAULT_PORT, "adempiere"));
            m_fTarget.SetSelectedItem(Database.DB_POSTGRESQL);
            m_fExecute.Checked = true;

            CmdExecute();  //  set UI
            //
            PerformLayout();
            Show();
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
        }
    }

    /// <summary>
    /// Static layout (Java <c>jbInit</c>): builds the parameter grid and the info pane.
    /// </summary>
    /// <exception cref="Exception">propagated to the constructor, which logs it as Java did.</exception>
    private void JbInit()
    {
        //  Java: setDefaultCloseOperation(JFrame.EXIT_ON_CLOSE).
        FormClosing += (_, _) => Application.Exit();
        Text = "DB Convert Dialog";
        //
        //  Java: parameterPanel.setLayout(gridBagLayout1) — a GridBagLayout becomes a TableLayoutPanel with the same grid
        //  coordinates; the Box struts of the Java grid become the leading row/column sizes.
        m_gridBagLayout1.ColumnCount = 4;
        m_gridBagLayout1.RowCount = 7;
        m_gridBagLayout1.AutoSize = true;
        m_gridBagLayout1.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_gridBagLayout1.Dock = DockStyle.Top;
        m_gridBagLayout1.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));	//	Java strut column 0
        m_gridBagLayout1.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_gridBagLayout1.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        m_gridBagLayout1.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var row = 0; row < m_gridBagLayout1.RowCount; row++)
        {
            m_gridBagLayout1.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        m_parameterPanel.Dock = DockStyle.Top;
        m_parameterPanel.AutoSize = true;
        m_parameterPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        m_parameterPanel.Controls.Add(m_gridBagLayout1);
        m_lSelectFile.Text = "Select File";
        m_lSelectFile.Anchor = AnchorStyles.Right;
        m_lSelectFile.Margin = new Padding(5, 5, 5, 5);
        m_fSelectFile.SetEditable(true);
        m_fSelectFile.Dock = DockStyle.Fill;
        m_fSelectFile.Margin = new Padding(5, 5, 5, 5);
        m_bSelectFile.Text = "add file";
        m_bSelectFile.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
        m_bSelectFile.Margin = new Padding(5, 5, 5, 5);
        m_bSelectFile.Click += (_, _) => ActionPerformed(m_bSelectFile);
        m_fExecute.Text = "Execute Directly";
        m_fExecute.Margin = new Padding(5, 5, 5, 5);
        m_fExecute.CheckedChanged += (_, _) => ActionPerformed(m_fExecute);
        m_lConnect.Text = "Connection";
        m_lConnect.Anchor = AnchorStyles.Right;
        m_lConnect.Margin = new Padding(5, 5, 5, 5);
        m_fConnect.Margin = new Padding(5, 5, 5, 5);
        m_bStart.Text = "Start";
        m_bStart.Anchor = AnchorStyles.Right;
        m_bStart.Margin = new Padding(5, 5, 5, 5);
        m_bStart.Click += (_, _) => ActionPerformed(m_bStart);
        //
        m_infoPane.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetSecondary3();
        m_infoPane.SetEditable(false);
        //	Java: scrollPane.setPreferredSize(new Dimension(200, 200)) — a WinForms preferred size is read-only, so the
        //	requested extent is carried as the minimum size (the substitution the ported VBOMDrop/PAPanel use).
        m_scrollPane.MinimumSize = new Size(200, 200);
        m_lTarget.Text = "Target";
        m_lTarget.Anchor = AnchorStyles.Right;
        m_lTarget.Margin = new Padding(5, 5, 5, 5);
        m_fTarget.Dock = DockStyle.Fill;
        m_fTarget.Margin = new Padding(5, 5, 5, 5);
        m_fVerbose.Text = "Verbose";
        m_fVerbose.Margin = new Padding(5, 5, 5, 5);
        //
        //	Java: (1,1) lSelectFile EAST, (2,1) fSelectFile WEST, (3,1) bSelectFile SOUTHWEST.
        m_gridBagLayout1.Controls.Add(m_lSelectFile, 1, 1);
        m_gridBagLayout1.Controls.Add(m_fSelectFile, 2, 1);
        m_gridBagLayout1.Controls.Add(m_bSelectFile, 3, 1);
        //	(2,2) fExecute WEST, (3,2) fVerbose WEST.
        m_gridBagLayout1.Controls.Add(m_fExecute, 2, 2);
        m_gridBagLayout1.Controls.Add(m_fVerbose, 3, 2);
        //	(1,3) lTarget EAST, (2,3) fTarget WEST.
        m_gridBagLayout1.Controls.Add(m_lTarget, 1, 3);
        m_gridBagLayout1.Controls.Add(m_fTarget, 2, 3);
        //	(1,4) lConnect EAST, (2,4) fConnect WEST, (3,4) bStart EAST.
        m_gridBagLayout1.Controls.Add(m_lConnect, 1, 4);
        m_gridBagLayout1.Controls.Add(m_fConnect, 2, 4);
        m_gridBagLayout1.Controls.Add(m_bStart, 3, 4);
        //
        m_scrollPane.Dock = DockStyle.Fill;
        m_infoPane.Dock = DockStyle.Fill;
        m_scrollPane.GetViewport().Controls.Add(m_infoPane);
        //	Java: contentPane.add(scrollPane, CENTER) then contentPane.add(parameterPanel, NORTH). The fill child is added
        //	first so the top child keeps its edge space (WinForms dock layout order).
        Controls.Add(m_scrollPane);
        Controls.Add(m_parameterPanel);
    }

    /// <summary>
    /// Action listener of the buttons and check boxes (Java <c>actionPerformed</c>).
    /// </summary>
    /// <param name="source">the control that raised the action (Java's <c>e.getSource()</c>).</param>
    public void ActionPerformed(Control? source)
    {
        Cursor = Cursors.WaitCursor;
        //
        if (ReferenceEquals(source, m_bStart))
        {
            m_bStart.Enabled = false;
            CmdStart();
            m_bStart.Enabled = true;
        }
        else if (ReferenceEquals(source, m_bSelectFile))
        {
            CmdSelectFile();
        }
        else if (ReferenceEquals(source, m_fExecute))
        {
            CmdExecute();
        }

        //
        Cursor = Cursors.Default;
    }

    /// <summary>
    /// Execute toggle: enables the connection editor only when the script is executed directly, and the target selector only
    /// when it is converted (Java <c>cmd_execute</c>).
    /// </summary>
    private void CmdExecute()
    {
        m_lConnect.Enabled = m_fExecute.Checked;
        m_fConnect.SetReadWrite(m_fExecute.Checked);
        m_lTarget.Enabled = !m_fExecute.Checked;
        m_fTarget.Enabled = !m_fExecute.Checked;
    }

    /// <summary>
    /// Select a file and add it to the selection (Java <c>cmd_selectFile</c>).
    /// </summary>
    private void CmdSelectFile()
    {
        using var fc = new OpenFileDialog
        {
            Multiselect = false,
            CheckFileExists = true,
        };
        if (fc.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var fileName = fc.FileName;
        if (string.IsNullOrEmpty(fileName) || !File.Exists(fileName))
        {
            return;
        }

        //
        m_fSelectFile.AddElement(fileName);
        m_fSelectFile.SetSelectedItem(fileName);
    }

    /// <summary>
    /// Start pressed: reads the script and converts or executes it (Java <c>cmd_start</c>).
    /// </summary>
    private void CmdStart()
    {
        //  Open and read File.
        var selected = m_fSelectFile.GetValue() as string;
        if (string.IsNullOrEmpty(selected))
        {
            m_infoPane.Append("No file selected\n");
            return;
        }

        var file = new FileInfo(selected);
        if (!file.Exists || Directory.Exists(selected))
        {
            m_infoPane.Append("File does not exist or a directory: " + file + "\n");
            return;
        }

        m_infoPane.Append("Opening file: " + file + "\n");
        var sb = new System.Text.StringBuilder(1000);
        //
        try
        {
            var lines = File.ReadAllLines(file.FullName);
            var count = 0;
            foreach (var line in lines)
            {
                count++;
                _ = sb.Append(line).Append('\n');
            }

            m_infoPane.Append("- Read lines: " + count + ", size: " + sb.Length + "\n");
        }
        catch (FileNotFoundException fnf)
        {
            m_infoPane.Append("Error: " + fnf + "\n");
            return;
        }
        catch (IOException ioe)
        {
            m_infoPane.Append("Error: " + ioe + "\n");
            return;
        }

        //  Target system.
        if (m_fExecute.Checked)
        {
            var cc = m_fConnect.GetValue() as CConnection;
            var convert = cc?.GetDatabase()?.GetConvert();
            if (convert is null)
            {
                m_infoPane.Append("Error: no database conversion for the connection\n");
                return;
            }

            convert.SetVerbose(m_fVerbose.Checked);
            //
            var conn = cc!.GetConnection(true, CConnection.TransactionIsolationReadCommitted);
            _ = convert.Execute(sb.ToString(), conn);
            if (convert.HasError())
            {
                var sbb = new System.Text.StringBuilder("- Error: ");
                if (convert.GetConversionError() is not null)
                {
                    _ = sbb.Append(convert.GetConversionError()).Append(' ');
                }

                if (convert.GetException() is not null)
                {
                    _ = sbb.Append(convert.GetException());
                }

                _ = sbb.Append('\n');
                m_infoPane.Append(sbb.ToString());
            }
            else
            {
                m_infoPane.Append("- OK\n");
            }
        }
        else
        {
            var target = m_fTarget.GetValue() as string;
            if (Database.DB_ORACLE.Equals(target))
            {
                m_infoPane.Append("No conversion needed.\n");
                return;
            }

            Convert? convert = null;
            try
            {
                convert = Database.GetDatabase(target)?.GetConvert();
            }
            catch (Exception e)
            {
                m_infoPane.Append("Error: " + e + "\n");
                return;
            }

            if (convert is null)
            {
                m_infoPane.Append("Error: no database conversion for " + target + "\n");
                return;
            }

            //
            var cc = convert.ConvertAll(sb.ToString());

            //  Output file name.
            var fileName = file.FullName;
            var pos = fileName.LastIndexOf('.');
            if (pos == -1)
            {
                fileName += target;
            }
            else
            {
                fileName = fileName[..pos] + target + fileName[pos..];
            }

            m_infoPane.Append("Writing to: " + fileName + "\n");
            //  Write to file.
            try
            {
                using var outWriter = new StreamWriter(fileName, false)
                {
                    NewLine = Environment.NewLine,
                };
                outWriter.Write("-- Adempiere dbPort - Convert Oracle to " + target);
                outWriter.WriteLine();
                outWriter.Write("-- " + global::Compiere.Adempiere.GetSummary());
                outWriter.WriteLine();
                //
                outWriter.Write(cc);
            }
            catch (IOException ioe)
            {
                m_infoPane.Append("Error: " + ioe + "\n");
            }

            m_infoPane.Append("- Written: " + cc.Length + "\n");
        }
    }
}
