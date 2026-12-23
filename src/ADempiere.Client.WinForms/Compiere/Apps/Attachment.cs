using System.Diagnostics;
using Adempiere.Pdf.Viewer;
using Adempiere.Plaf;
using Compiere.Model.Support;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Apps;

/// <summary>
/// Attachment viewer: shows and edits the attachments of a record — the free-text note, the entry list, the file
/// load/save/open/delete actions and an inline preview of images and PDFs. Port of
/// <c>org.compiere.apps.Attachment</c>.
/// </summary>
/// <remarks>
/// <para>The dialog is modal in Java (<c>super(frame, title, true)</c>, because <c>APanel</c> must notice a change) and its
/// constructor shows it. The ported <see cref="CDialog"/> only records the modality and
/// <see cref="AEnv.ShowCenterScreen"/> shows the form modeless, so — like <c>CConnectionDialog</c> — the caller decides how to
/// wait: <see cref="Form.ShowDialog"/> when the result must block, or the constructor's own modeless show when it need
/// not.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JDialog</c>/<c>CDialog</c> → <see cref="CDialog"/> (a <see cref="Form"/>); <c>this.getContentPane()</c> work
/// disappears because a WinForms form is its own content pane. Java's two owner families (<c>Frame</c>) collapse into the one
/// <see cref="Form"/>-owner constructor.</item>
/// <item><c>BorderLayout</c>/<c>FlowLayout</c> and the <c>mainLayout</c>/<c>northLayout</c> fields have no WinForms
/// counterpart and are omitted: the main panel composes by docking (the split pane fills, the toolbar panel docks top, the
/// confirm panel docks bottom) and the toolbar is a <see cref="FlowLayoutPanel"/> whose component gaps are the controls'
/// <see cref="Control.Margin"/>s (the Java <c>FlowLayout(LEADING, 5, 5)</c>).</item>
/// <item><c>JSplitPane</c> → <see cref="SplitContainer"/> with <see cref="SplitContainer.Orientation"/> =
/// <see cref="Orientation.Vertical"/> (Java <c>HORIZONTAL_SPLIT</c>, left/right); <c>setResizeWeight(.75)</c> has no property
/// counterpart, so <see cref="SplitContainer.FixedPanel"/> = <see cref="FixedPanel.Panel2"/> makes the right (text) pane keep
/// its width while the left (graph) pane takes the extra space, and the initial distance is set in the
/// <see cref="Form.Load"/> handler to 75 % of the pane width.</item>
/// <item><c>JButton</c> → <see cref="CButton"/>; <c>JLabel</c> → <see cref="CLabel"/>; <c>JTextArea</c> →
/// <see cref="CTextArea"/>; <c>JComboBox</c> → <see cref="CComboBox"/>; <c>JPanel</c> → <see cref="CPanel"/>;
/// <c>JScrollPane</c> → <see cref="CScrollPane"/>; <c>Icon</c> → <see cref="Image"/>.</item>
/// <item><c>setMargin(new Insets(0, 2, 0, 2))</c> → <see cref="Control.Padding"/> = <c>new Padding(2, 0, 2, 0)</c> — the
/// argument order differs (<c>Insets(top,left,bottom,right)</c> versus <c>Padding(left,top,right,bottom)</c>).</item>
/// <item><c>implements ActionListener</c> → <see cref="ActionPerformed"/> with the port's handler signature
/// (<c>actionCommand</c> + <c>source</c>): <see cref="ConfirmPanel.AddActionListener"/> raises the OK/Cancel commands and the
/// buttons'/combo box's own .NET events raise the rest, because Java compares <c>e.getSource()</c> for those.</item>
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/>/<see cref="SaveFileDialog"/> (title, multi-selection and the
/// selected file carry over; the Java <c>OPEN_DIALOG</c>/<c>SAVE_DIALOG</c> type is the dialog class itself).</item>
/// <item><c>Env.getImageIcon(name)</c> has no ported counterpart (the port ships no GIF set): <see cref="GetImageIcon"/>
/// resolves the four Java names to Font Awesome glyphs, the client's icon language (see <see cref="AIcon"/>).</item>
/// <item><c>Env.isWindows()/isMac()</c> are not on the ported <see cref="Env"/>: <see cref="OperatingSystem.IsWindows"/>/
/// <see cref="OperatingSystem.IsMacOS"/> are the runtime checks, and the third branch (any other OS) uses
/// <see cref="Process.Start(ProcessStartInfo)"/> with <c>UseShellExecute</c> for the Java <c>Desktop.open</c> call.</item>
/// <item><c>Toolkit.getDefaultToolkit().createImage(byte[])</c> → <see cref="Image.FromStream(Stream)"/> over the entry data;
/// an unreadable image takes the Java "Could not create image" path.</item>
/// <item><c>MediaTracker.waitForID</c> has no counterpart (GDI+ images are already decoded): <see cref="GImage.SetImage"/>
/// just stores the image and sizes the panel.</item>
/// <item><c>ADialog.ask(windowNo, component, message, parameter)</c> — the ported <see cref="ADialog"/> only has the
/// parameterless overload, so the parameter is formatted onto the message with <c>Msg.GetMsg(ctx, message, args)</c> (a
/// local helper, <see cref="Ask(int, string, string?)"/>).</item>
/// <item><c>ADialog.ask(...)</c> for the whole-attachment delete → <see cref="ADialog.Ask(int, IWin32Window?, string?)"/>.</item>
/// <item><c>m_attachment.setBinaryData(new byte[0])</c> before the text save ("HEAVY HACK"): the ported
/// <see cref="MAttachment"/> keeps that setter private, and the hack is unnecessary here because assigning its
/// <c>TextMsg</c> property already marks the record changed, which was the purpose of the Java call. The binary data is
/// produced by <see cref="MAttachment"/>'s own LOB save.</item>
/// <item><c>validate()</c>/<c>repaint()</c> → no explicit calls needed (WinForms lays out and paints on invalidation).</item>
/// <item><c>cbContent.setLightWeightPopupEnabled(false)</c> (the Acrobat panel is heavy) has no counterpart: a WinForms combo
/// box drop-down is a native window, not a lightweight Swing popup.</item>
/// <item><c>AEnv.showCenterWindow(Frame, Window)</c> → the ported <see cref="AEnv.ShowCenterWindow"/> exists, but this dialog
/// still uses its local <see cref="ShowCenterWindow"/> copy (same Java body, kept from before that method landed; reported
/// gap).</item>
/// <item><c>dispose()</c> → the override of <see cref="Form.Dispose(bool)"/> (a WinForms form's <c>Dispose()</c> is not
/// virtual); it drops the PDF viewer reference first, as Java does.</item>
/// <item>Java's empty <c>main(String[])</c> test entry point is not ported: the WinForms project already owns the process
/// entry point (a second <c>Main</c> would be a second entry point), and the Java body is empty.</item>
/// <item><c>staticInit() throws Exception</c> → a plain method: C# has no checked exceptions, and the constructor keeps the
/// Java try/catch around it.</item>
/// </list>
/// </remarks>
public sealed class Attachment : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = 2497487523050526742L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(Attachment));

    /// <summary>Window number (Java <c>m_WindowNo</c>).</summary>
    private readonly int m_WindowNo;

    /// <summary>The attachment model (Java <c>m_attachment</c>).</summary>
    private readonly MAttachment m_attachment;

    /// <summary>Whether something changed (Java <c>m_change</c>).</summary>
    private bool m_change;

    //	Layout objects of the Java panels (BorderLayout) have no counterpart and are omitted; the panels dock instead.

    /// <summary>Main panel (Java <c>mainPanel</c>).</summary>
    private readonly CPanel mainPanel = new();

    /// <summary>Note text (Java <c>text</c>).</summary>
    private readonly CTextArea text = new();

    /// <summary>Open button (Java <c>bOpen</c>).</summary>
    private readonly CButton bOpen = new();

    /// <summary>Save button (Java <c>bSave</c>).</summary>
    private readonly CButton bSave = new();

    /// <summary>North panel holding the toolbar (Java <c>northPanel</c>).</summary>
    private readonly CPanel northPanel = new();

    /// <summary>Load button (Java <c>bLoad</c>).</summary>
    private readonly CButton bLoad = new();

    /// <summary>Confirm panel (Java <c>confirmPanel</c>).</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Toolbar (Java <c>toolBar</c>, a <c>CPanel</c> with a leading <c>FlowLayout</c>).</summary>
    private readonly FlowLayoutPanel toolBar = new();

    /// <summary>Delete entry button (Java <c>bDelete</c>).</summary>
    private readonly CButton bDelete = new();

    /// <summary>Delete-all button (Java <c>bDeleteAll</c>; created in the layout method, unlike the other fields).</summary>
    private readonly CButton bDeleteAll;

    /// <summary>Entry selector (Java <c>cbContent</c>).</summary>
    private readonly CComboBox cbContent = new();

    /// <summary>The split pane holding the preview and the note (Java <c>centerPane</c>).</summary>
    private readonly SplitContainer centerPane = new();

    /// <summary>Preview container (Java <c>graphPanel</c>).</summary>
    private readonly CPanel graphPanel = new();

    /// <summary>Image panel (Java <c>gifPanel</c>).</summary>
    private readonly GImage gifPanel = new();

    /// <summary>Image scroll pane (Java <c>gifScroll</c>).</summary>
    private readonly CScrollPane gifScroll;

    /// <summary>PDF viewer (Java <c>pdfViewer</c>; nulled on dispose).</summary>
    private PDFViewerBean? pdfViewer = new();

    /// <summary>Entry information text (Java <c>info</c>).</summary>
    private readonly CTextArea info = new();

    /// <summary>
    /// Constructor: loads the attachment, if the ID is not 0 (Java
    /// <c>Attachment(Frame, int, int, int, int, String)</c>).
    /// </summary>
    /// <param name="frame">owner frame, or <see langword="null"/>.</param>
    /// <param name="windowNo">window number.</param>
    /// <param name="AD_Attachment_ID">attachment id, or 0 for the record's attachment.</param>
    /// <param name="AD_Table_ID">table id.</param>
    /// <param name="Record_ID">record key.</param>
    /// <param name="trxName">transaction name, or <see langword="null"/>.</param>
    public Attachment(Form? frame, int windowNo, int AD_Attachment_ID,
        int AD_Table_ID, int Record_ID, string? trxName)
        : base(frame, Msg.GetMsg(Env.GetCtx(), "Attachment"), true)
    {
        //	Needs to be modal otherwise APanel does not recognize the change.
        log.Config("ID=" + AD_Attachment_ID
            + ", Table=" + AD_Table_ID + ", Record=" + Record_ID);
        //
        m_WindowNo = windowNo;
        //
        //	Java initialises these two fields at their declarations, i.e. before the constructor body runs; assigning them
        //	here keeps that order, because StaticInit appends bDeleteAll to the confirm panel.
        gifScroll = new CScrollPane(gifPanel);
        bDeleteAll = ConfirmPanel.CreateDeleteButton(true);
        try
        {
            StaticInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, "", ex);
        }

        //	Create Model.
        if (AD_Attachment_ID == 0)
        {
            m_attachment = new MAttachment(Env.GetCtx(), AD_Table_ID, Record_ID, trxName);
        }
        else
        {
            m_attachment = new MAttachment(Env.GetCtx(), AD_Attachment_ID, trxName);
        }

        WireActions();
        LoadAttachments();
        //
        try
        {
            ShowCenterWindow(frame, this);
        }
        catch (Exception)
        {
            //	Java swallows the positioning failure.
        }

        text.Focus();
    }

    /// <summary>
    /// Static setup (Java <c>staticInit</c>):
    /// <pre>
    /// - northPanel: toolbar
    /// - centerPane [split]: graphPanel (left) with gifScroll/pdfViewer, text (right)
    /// - confirmPanel
    /// </pre>
    /// </summary>
    private void StaticInit()
    {
        Controls.Add(mainPanel);
        mainPanel.Dock = DockStyle.Fill;

        northPanel.Dock = DockStyle.Top;
        northPanel.Height = 44;
        toolBar.Dock = DockStyle.Fill;
        toolBar.FlowDirection = FlowDirection.LeftToRight;
        toolBar.WrapContents = false;
        northPanel.Controls.Add(toolBar);

        AddToolBarItem(bLoad);
        AddToolBarItem(bDelete);
        AddToolBarItem(bSave);
        AddToolBarItem(bOpen);
        AddToolBarItem(cbContent);

        //
        bOpen.Enabled = false;
        bOpen.Image = GetImageIcon("Editor24.gif");
        bOpen.Padding = new Padding(2, 0, 2, 0);
        bOpen.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Open");
        //
        bSave.Enabled = false;
        bSave.Image = GetImageIcon("Export24.gif");
        bSave.Padding = new Padding(2, 0, 2, 0);
        bSave.ToolTipText = Msg.GetMsg(Env.GetCtx(), "AttachmentSave");
        //
        bLoad.Image = GetImageIcon("Import24.gif");
        bLoad.Padding = new Padding(2, 0, 2, 0);
        bLoad.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Load");
        //
        bDelete.Image = GetImageIcon("Delete24.gif");
        bDelete.Padding = new Padding(2, 0, 2, 0);
        bDelete.ToolTipText = Msg.GetMsg(Env.GetCtx(), "Delete");
        //
        cbContent.MinimumSize = new Size(200, cbContent.PreferredSize.Height);
        //	Java: cbContent.setLightWeightPopupEnabled(false) — no counterpart (see the type remarks).
        //
        text.BackColor = AdempierePLAF.GetInfoBackground();
        text.MinimumSize = new Size(200, 200);
        //
        confirmPanel.Dock = DockStyle.Bottom;
        //
        info.SetText("-");
        info.SetReadWrite(false);
        graphPanel.Controls.Add(info);
        info.Dock = DockStyle.Fill;
        //
        //	The Fill child is added first so the top/bottom children keep their edge space (WinForms dock layout order).
        mainPanel.Controls.Add(centerPane);
        centerPane.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(northPanel);
        mainPanel.Controls.Add(confirmPanel);

        //	Java: centerPane.add(graphPanel, LEFT); centerPane.add(text, RIGHT); setResizeWeight(.75).
        centerPane.Orientation = Orientation.Vertical;
        centerPane.FixedPanel = FixedPanel.Panel2;	//	more to graph
        centerPane.Panel1.Controls.Add(graphPanel);
        graphPanel.Dock = DockStyle.Fill;
        centerPane.Panel2.Controls.Add(text);
        text.Dock = DockStyle.Fill;
        Load += (_, _) => SetSplitterDistance();

        confirmPanel.AddComponent(bDeleteAll);
    }

    /// <summary>Wires the controls' events to <see cref="ActionPerformed"/> (the Java <c>addActionListener</c> calls).</summary>
    private void WireActions()
    {
        bOpen.Click += (_, _) => ActionPerformed("buttonPressed", bOpen);
        bSave.Click += (_, _) => ActionPerformed("buttonPressed", bSave);
        bLoad.Click += (_, _) => ActionPerformed("buttonPressed", bLoad);
        bDelete.Click += (_, _) => ActionPerformed("buttonPressed", bDelete);
        bDeleteAll.Click += (_, _) => ActionPerformed("buttonPressed", bDeleteAll);
        cbContent.SelectedIndexChanged += (_, _) => ActionPerformed("comboBoxChanged", cbContent);
        //	Java: confirmPanel.addActionListener(this). The port registers the handler and also wires the two buttons, whose
        //	Java clicks reached the same listener (see ConfirmPanel.AddActionListener/WireButton).
        confirmPanel.AddActionListener(ActionPerformed);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);
    }

    /// <summary>Adds one control to the toolbar with the Java <c>FlowLayout</c> gap as its margin.</summary>
    /// <param name="control">the control.</param>
    private void AddToolBarItem(Control control)
    {
        control.Margin = new Padding(5);
        toolBar.Controls.Add(control);
    }

    /// <summary>Places the split at 75 % of the pane width (the Java <c>setResizeWeight(.75)</c> intent).</summary>
    private void SetSplitterDistance()
    {
        var width = centerPane.Width;
        if (width <= 0)
        {
            return;
        }

        var distance = (int)(width * 0.75);
        distance = Math.Max(centerPane.Panel1MinSize, distance);
        distance = Math.Min(distance, width - centerPane.Panel2MinSize);
        if (distance > 0)
        {
            centerPane.SplitterDistance = distance;
        }
    }

    /// <summary>Disposes the dialog, dropping the PDF viewer first (Java <c>dispose</c>).</summary>
    /// <param name="disposing">whether managed resources are being disposed.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            pdfViewer = null;
        }

        base.Dispose(disposing);
    }

    /// <summary>Loads the text and fills the entry selector (Java <c>loadAttachments</c>).</summary>
    private void LoadAttachments()
    {
        log.Config("");
        //	Set Text/Description.
        var sText = m_attachment.GetTextMsg();
        if (sText is null)
        {
            text.SetText("");
        }
        else
        {
            text.SetText(sText);
        }

        //	Set Combo.
        var size = m_attachment.GetEntryCount();
        for (var i = 0; i < size; i++)
        {
            cbContent.AddElement(m_attachment.GetEntryName(i));
        }

        if (size > 0)
        {
            cbContent.SelectedIndex = 0;
        }
        else
        {
            DisplayData(0);
        }
    }

    /// <summary>
    /// Displays the selected entry — PDF in the viewer, graphic in the image panel, otherwise just the information text
    /// (Java <c>displayData(int)</c>).
    /// </summary>
    /// <param name="index">the entry index.</param>
    private void DisplayData(int index)
    {
        var entry = m_attachment.GetEntry(index);
        log.Config("Index=" + index + " - " + entry);

        //	Reset UI.
        gifPanel.SetImage(null);
        graphPanel.Controls.Clear();
        //
        bDelete.Enabled = false;
        bOpen.Enabled = false;
        bSave.Enabled = false;

        Size? size = null;
        //	No attachment.
        if (entry is null || entry.GetData() is null)
        {
            info.SetText("-");
        }
        else
        {
            bOpen.Enabled = true;
            bSave.Enabled = true;
            bDelete.Enabled = true;
            log.Config(entry.ToStringX());
            //
            info.SetText(entry.ToStringX());
            var viewer = pdfViewer;
            if (entry.IsPDF() && viewer is not null)
            {
                try
                {
                    var stream = entry.GetInputStream();
                    if (stream is not null)
                    {
                        viewer.LoadPDF(stream);
                        //	SetScale is obsolete: the zoom belongs to the absent PDF viewer, so the port keeps the value only.
#pragma warning disable CS0618
                        viewer.SetScale(50);
#pragma warning restore CS0618
                        size = viewer.PreferredSize;
                        //
                        graphPanel.Controls.Add(viewer);
                        viewer.Dock = DockStyle.Fill;
                    }
                }
                catch (Exception e)
                {
                    log.Log(LogLevel.Severe, "(pdf)", e);
                }
            }
            else if (entry.IsGraphic())
            {
                //	Can we display it?
                var data = entry.GetData();
                Image? image = null;
                try
                {
                    //	GDI+ keeps the stream alive for the lifetime of the image, so it must not be disposed here (Java's
                    //	Toolkit.createImage also kept the byte array alive).
                    image = Image.FromStream(new MemoryStream(data!));
                }
                catch (Exception e)
                {
                    //	Java: Toolkit.createImage returns null for unreadable data.
                    log.Log(LogLevel.Severe, "Could not create image", e);
                }

                if (image is not null)
                {
                    gifPanel.SetImage(image);
                    size = gifPanel.PreferredSize;
                    if (size.Value.Width == -1 && size.Value.Height == -1)
                    {
                        log.Severe("Invalid Image");
                    }
                    else
                    {
                        graphPanel.Controls.Add(gifScroll);
                        gifScroll.Dock = DockStyle.Fill;
                    }
                }
            }
        }

        if (graphPanel.Controls.Count == 0)
        {
            graphPanel.Controls.Add(info);
            info.Dock = DockStyle.Fill;
        }

        log.Config("Size=" + size);
    }

    /// <summary>Gets the file name of the selected entry (Java <c>getFileName(int)</c>).</summary>
    /// <param name="index">the entry index.</param>
    /// <returns>the file name, or <see langword="null"/>.</returns>
    private string? GetFileName(int index)
    {
        string? fileName = null;
        if (cbContent.GetItemCount() > index)
        {
            fileName = cbContent.GetItemAt(index) as string;
        }

        return fileName;
    }

    /// <summary>
    /// Handles a control action: OK/Cancel, the entry selector, the load/save/open/delete buttons (Java
    /// <c>actionPerformed</c>).
    /// </summary>
    /// <param name="actionCommand">the action command (compared for OK/Cancel, as in Java).</param>
    /// <param name="source">the control that raised the event.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        //	Save and Close.
        if (actionCommand == ConfirmPanel.A_OK)
        {
            var newText = text.GetText();
            if (newText is null)
            {
                newText = "";
            }

            var oldText = m_attachment.GetTextMsg();
            if (oldText is null)
            {
                oldText = "";
            }

            if (!m_change)
            {
                m_change = !newText.Equals(oldText, StringComparison.Ordinal);
            }

            if (newText.Length > 0 || m_attachment.GetEntryCount() > 0)
            {
                if (m_change)
                {
                    //	Java: m_attachment.setBinaryData(new byte[0]) — "ATTENTION! HEAVY HACK HERE... Else it will not save"
                    //	— the ported setter is private and assigning TextMsg already marks the record changed (see remarks).
                    m_attachment.TextMsg = text.GetText();
                    m_attachment.SaveEx();
                }
            }
            else
            {
                m_attachment.Delete(true);
            }

            Dispose();
        }
        //	Cancel.
        else if (actionCommand == ConfirmPanel.A_CANCEL)
        {
            Dispose();
        }
        //	Delete Attachment.
        else if (ReferenceEquals(source, bDeleteAll))
        {
            DeleteAttachment();
            Dispose();
        }
        //	Delete individual entry and Return.
        else if (ReferenceEquals(source, bDelete))
        {
            DeleteAttachmentEntry();
        }
        //	Show Data.
        else if (ReferenceEquals(source, cbContent))
        {
            DisplayData(cbContent.SelectedIndex);
        }
        //	Load Attachment.
        else if (ReferenceEquals(source, bLoad))
        {
            LoadFile();
        }
        //	Open Attachment.
        else if (ReferenceEquals(source, bSave))
        {
            SaveAttachmentToFile();
        }
        //	Open Attachment.
        else if (ReferenceEquals(source, bOpen))
        {
            if (!OpenAttachment())
            {
                SaveAttachmentToFile();
            }
        }
    }

    /// <summary>Loads files into the attachment (Java <c>loadFile</c>).</summary>
    private void LoadFile()
    {
        log.Info("");
        using var chooser = new OpenFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "AttachmentNew"),
            Multiselect = true,
        };
        if (chooser.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        //
        foreach (var fileName in chooser.FileNames)
        {
            var file = new FileInfo(fileName);
            var cnt = m_attachment.GetEntryCount();

            //	Update.
            var add = true;
            for (var i = 0; i < cnt; i++)
            {
                if (m_attachment.GetEntryName(i) == file.Name)
                {
                    if (m_attachment.UpdateEntry(i, file))
                    {
                        cbContent.SetSelectedItem(file.Name);
                        m_change = true;
                    }

                    add = false;
                    break;
                }
            }

            if (add)
            {
                //	New.
                if (m_attachment.AddEntry(file))
                {
                    cbContent.AddElement(file.Name);
                    cbContent.SelectedIndex = cbContent.GetItemCount() - 1;
                    m_change = true;
                }
            }
        }
    }

    /// <summary>Deletes the whole attachment after confirmation (Java <c>deleteAttachment</c>).</summary>
    private void DeleteAttachment()
    {
        log.Info("");
        if (ADialog.Ask(m_WindowNo, this, "AttachmentDelete?"))
        {
            m_attachment.Delete(true);
        }
    }

    /// <summary>Deletes the selected entry after confirmation (Java <c>deleteAttachmentEntry</c>).</summary>
    private void DeleteAttachmentEntry()
    {
        log.Info("");
        var index = cbContent.SelectedIndex;
        var fileName = GetFileName(index);
        if (fileName is null)
        {
            return;
        }

        //
        if (Ask(m_WindowNo, "AttachmentDeleteEntry?", fileName))
        {
            if (m_attachment.DeleteEntry(index))
            {
                cbContent.RemoveElementAt(index);
            }

            m_change = true;
        }
    }

    /// <summary>Saves the selected entry to a file (Java <c>saveAttachmentToFile</c>).</summary>
    private void SaveAttachmentToFile()
    {
        var index = cbContent.SelectedIndex;
        log.Info("index=" + index);
        if (m_attachment.GetEntryCount() < index)
        {
            return;
        }

        var fileName = GetFileName(index);
        //	Java would throw on a null file name here; the port returns instead (same user-visible outcome: no save dialog).
        if (fileName is null)
        {
            return;
        }

        var ext = fileName.Substring(fileName.LastIndexOf('.'));
        log.Config("Ext=" + ext);

        using var chooser = new SaveFileDialog
        {
            Title = Msg.GetMsg(Env.GetCtx(), "AttachmentSave"),
            FileName = fileName,
        };
        if (chooser.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var saveFile = chooser.FileName;
        if (string.IsNullOrEmpty(saveFile))
        {
            return;
        }

        log.Config("Save to " + Path.GetFullPath(saveFile));
        m_attachment.GetEntryFile(index, new FileInfo(saveFile));
    }

    /// <summary>
    /// Opens the selected entry with the application associated with its file type (Java <c>openAttachment</c>).
    /// </summary>
    /// <returns><see langword="true"/> when the file was opened by a third-party application.</returns>
    private bool OpenAttachment()
    {
        var index = cbContent.SelectedIndex;
        var data = m_attachment.GetEntryData(index);
        if (data is null)
        {
            return false;
        }

        try
        {
            var fileName = Path.Combine(Path.GetTempPath(), m_attachment.GetEntryName(index) ?? "");
            var tempFile = new FileInfo(fileName);
            //	Validate File Type.
            if (!MimeType.IsValidMimeType(tempFile.FullName))
            {
                log.Severe("Invalid Mime Type for " + tempFile.Name + " only is allowed "
                           + MimeType.GetAllowedFileTypes());
                log.Severe("Restricted files " + MimeType.GetRestrictedFileTypes());
                return false;
            }

            m_attachment.GetEntryFile(index, tempFile);

            if (OperatingSystem.IsWindows())
            {
                //	Runtime.getRuntime().exec("rundll32 SHELL32.DLL,ShellExec_RunDLL \"file\"").
                using var process = System.Diagnostics.Process.Start(new ProcessStartInfo
                {
                    FileName = "rundll32",
                    Arguments = "SHELL32.DLL,ShellExec_RunDLL \"" + tempFile.FullName + "\"",
                });
                return true;
            }

            if (OperatingSystem.IsMacOS())
            {
                using var process = System.Diagnostics.Process.Start(new ProcessStartInfo
                {
                    FileName = "open",
                    Arguments = tempFile.FullName,
                });
                return true;
            }

            //	Other OS: the Java branch used Desktop.getDesktop().open(file).
            System.Diagnostics.Process.Start(new ProcessStartInfo(tempFile.FullName) { UseShellExecute = true });
            return true;
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        return false;
    }

    /// <summary>
    /// Asks a yes/no question whose message is parameterised (the Java
    /// <c>ADialog.ask(windowNo, component, message, parameter)</c> overload the ported dialog does not have).
    /// </summary>
    /// <param name="windowNo">window number.</param>
    /// <param name="adMessage">the message key.</param>
    /// <param name="parameter">the value substituted into the message.</param>
    /// <returns><see langword="true"/> when the user answered Yes.</returns>
    private bool Ask(int windowNo, string adMessage, string? parameter)
    {
        var message = Msg.GetMsg(Env.GetCtx(), adMessage, [parameter]);
        return MessageBox.Show(this, message, Env.GetHeader(Env.GetCtx(), windowNo),
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    /// <summary>
    /// Resolves a Java image name to a client glyph (substitute for the unported <c>Env.getImageIcon</c>).
    /// </summary>
    /// <param name="name">the Java image name.</param>
    /// <returns>the image, or <see langword="null"/> when the name has no glyph.</returns>
    private static Image? GetImageIcon(string name) => name switch
    {
        "Editor24.gif" => AIcon.GetIcon('\uf044', AIcon.LargeIconSize),	//	fa-pen-to-square
        "Export24.gif" => AIcon.GetIcon('\uf56e', AIcon.LargeIconSize),	//	fa-file-export
        "Import24.gif" => AIcon.GetIcon('\uf56f', AIcon.LargeIconSize),	//	fa-file-import
        "Delete24.gif" => AIcon.GetIcon(AIcon.Delete, AIcon.LargeIconSize),
        _ => null,
    };

    /// <summary>
    /// Shows the window centred over its parent (Java <c>AEnv.showCenterWindow(Window, Window)</c>; the ported
    /// <see cref="AEnv"/> has no owner-relative centring, so it is implemented here, as in <c>Waiting</c>).
    /// </summary>
    /// <param name="parent">the parent window, or <see langword="null"/>.</param>
    /// <param name="window">the window to show.</param>
    private static void ShowCenterWindow(Form? parent, Form window)
    {
        if (parent is null)
        {
            AEnv.ShowCenterScreen(window);
            return;
        }

        PositionCenterWindow(parent, window);
        AEnv.ShowWindow(window);
    }

    /// <summary>
    /// Centres a window over the parent bounds, clamped to the working area (Java
    /// <c>AEnv.positionCenterWindow(Window, Window)</c>).
    /// </summary>
    /// <param name="parent">the parent window.</param>
    /// <param name="window">the window to position.</param>
    private static void PositionCenterWindow(Form parent, Form window)
    {
        //	Java: screen size less the screen insets (task bar and other adornments) — the working area.
        var screen = Screen.FromControl(window).WorkingArea;

        var size = window.Size;
        //	Fit on screen.
        if (size.Height > screen.Height)
        {
            size.Height = screen.Height;
        }

        if (size.Width > screen.Width)
        {
            size.Width = screen.Width;
        }

        window.Size = size;

        //	Centre in parent.
        var parentBounds = parent.Bounds;
        //	Parent is in the upper left corner.
        if (parentBounds.X == parentBounds.Y && parentBounds.X == 0)
        {
            AEnv.PositionCenterScreen(window);
            return;
        }

        //	Find middle.
        var x = parentBounds.X + ((parentBounds.Width - size.Width) / 2);
        if (x < 0)
        {
            x = 0;
        }

        var y = parentBounds.Y + ((parentBounds.Height - size.Height) / 2);
        if (y < 0)
        {
            y = 0;
        }

        //	Is it on Screen?
        if (x + size.Width > screen.Width)
        {
            x = screen.Width - size.Width;
        }

        if (y + size.Height > screen.Height)
        {
            y = screen.Height - size.Height;
        }

        window.StartPosition = FormStartPosition.Manual;
        window.Location = new Point(screen.X + x, screen.Y + y);
    }

    /// <summary>
    /// Graphic image panel: shows one image, sized to it (port of the Java inner class <c>GImage</c>, a <c>JPanel</c>).
    /// </summary>
    /// <remarks>
    /// <para><b>Documented substitutions:</b></para>
    /// <list type="bullet">
    /// <item><c>JPanel.paint</c>/<c>update</c> → <see cref="OnPaint"/>: the image is drawn at the panel's insets. Java's
    /// <c>update</c> only called <c>paint</c> (no background clear); a WinForms paint has no separate update path, so the
    /// override is omitted.</item>
    /// <item><c>MediaTracker</c> has no counterpart: GDI+ images are decoded by <see cref="Image.FromStream(Stream)"/>, so
    /// <see cref="SetImage"/> only stores the image and sizes the panel to it.</item>
    /// <item><c>setPreferredSize(Dimension)</c> → <see cref="Control.Size"/> plus <see cref="Control.MinimumSize"/> (a
    /// WinForms control's preferred size is read-only): the size makes the surrounding <see cref="CScrollPane"/> scroll, which
    /// is what the Java preferred size achieved in the scroll-pane viewport.</item>
    /// <item><c>Insets</c> → <see cref="Control.Padding"/>.</item>
    /// </list>
    /// </remarks>
    public sealed class GImage : CPanel
    {
        /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
        public const long SerialVersionUid = 4991225210651641722L;

        /// <summary>The image, or <see langword="null"/> (Java <c>m_image</c>).</summary>
        private Image? m_image;

        /// <summary>Creates the image panel (Java <c>GImage()</c>).</summary>
        public GImage()
        {
        }

        /// <summary>
        /// Sets the image and sizes the panel to it (Java <c>setImage(Image)</c>).
        /// </summary>
        /// <param name="image">the image, or <see langword="null"/> to clear.</param>
        public void SetImage(Image? image)
        {
            m_image = image;
            if (m_image is null)
            {
                return;
            }

            //	Java: MediaTracker.waitForID(0) — GDI+ decodes on load, so there is nothing to wait for.
            var dim = new Size(m_image.Width, m_image.Height);
            //	Java's setPreferredSize drove the scroll pane; the port sets the size and the minimum size, because a WinForms
            //	control's preferred size is read-only and the scroll pane scrolls on the child's actual size.
            Size = dim;
            MinimumSize = dim;
        }

        /// <summary>The painted image, or <see langword="null"/> (port-only accessor for the Java field <c>m_image</c>).</summary>
        /// <returns>the image.</returns>
        public Image? GetImageValue() => m_image;

        /// <summary>Paints the image at the panel's insets (Java <c>paint(Graphics)</c>).</summary>
        /// <param name="e">the paint event arguments.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (m_image is null)
            {
                return;
            }

            e.Graphics.DrawImage(m_image, Padding.Left, Padding.Top);
        }
    }
}
