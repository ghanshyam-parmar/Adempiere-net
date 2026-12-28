using System.Text;
using Adempiere.Controller;
using Compiere.Impexp;
using Compiere.Model.Core;
using Compiere.Util;
using org.adempiere.webui.component;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;
using org.adempiere.webui.theme;
using org.adempiere.webui.util;
using org.adempiere.webui.window;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.apps.form;

/// <summary>
/// Port of <c>org.adempiere.webui.apps.form.WFileImport</c> (Java 463 lines): the fixed-length file import form. The
/// non-visual half is the shared <see cref="FileImportController"/> (format loading, line data, charset, record
/// navigation, the import process); this class builds the ZK layout (file / charset / info / format / loadData /
/// previous / record / next toolbar on North, raw data textbox + field preview panel on Center, confirm panel on South)
/// and handles the file, charset, format, next/previous, Ok, Cancel and loadData events.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Fileupload.get()</c>/<c>org.zkoss.util.media.Media</c> have no web counterpart in the port: a nested
/// <see cref="Media"/> stand-in (name, binary flag, bytes/stream) is supplied through <see cref="setMedia"/>, and
/// <see cref="Fileupload.Get"/> returns that pending media (the browser upload dialog is not available).</item>
/// <item><c>java.nio.charset.Charset</c> → <see cref="Encoding"/>: <c>Ini.getAvailableCharsets()</c> is not declared by
/// the ported <see cref="Ini"/>, so the charsets are the runtime's <see cref="Encoding.GetEncodings"/> de-duplicated by
/// <see cref="Encoding.WebName"/> (starting with UTF-8), the same substitution the WinForms <c>VFileImport</c> uses.
/// </item>
/// <item>The format rows' labels/fields are the ported <see cref="Label"/>/<see cref="Textbox"/>; the field width rule
/// (length = endNo - startNo clamped to 5..20) is Java's (the ported Textbox keeps no columns width for the preview).
/// </item>
/// <item><c>form.invalidate()</c> is the ported <see cref="ADForm"/> helper (records the request).</item>
/// </list>
/// </remarks>
public class WFileImport : FileImportController, IFormController
{
    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WFileImport));

    /// <summary>Main container (Java <c>form</c>).</summary>
    private readonly CustomForm form = new();

    /// <summary>Java <c>pickFormat</c>.</summary>
    private readonly Listbox pickFormat = new();

    /// <summary>Java <c>fCharset</c>.</summary>
    private readonly Listbox fCharset = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Java <c>bFile</c>.</summary>
    private readonly Button bFile = new();

    /// <summary>Java <c>bNext</c>.</summary>
    private readonly Button bNext = new();

    /// <summary>Java <c>bPrevious</c>.</summary>
    private readonly Button bPrevious = new();

    /// <summary>Java <c>loadData</c>.</summary>
    private readonly Button loadData = new();

    /// <summary>Java <c>rawData</c>.</summary>
    private readonly Textbox rawData = new();

    /// <summary>Java <c>m_fields</c> (the per-format field preview textboxes).</summary>
    private Textbox[]? m_fields;

    /// <summary>Java <c>info</c>.</summary>
    private readonly Label info = new();

    /// <summary>Java <c>m_labels</c> (the per-format column labels).</summary>
    private Label[]? m_labels;

    /// <summary>Java <c>record</c>.</summary>
    private readonly Label record = new();

    /// <summary>Java <c>labelFormat</c>.</summary>
    private readonly Label labelFormat = new();

    /// <summary>Java <c>previewPanel</c>.</summary>
    private readonly Div previewPanel = new();

    /// <summary>Java <c>northPanel</c>.</summary>
    private readonly Hbox northPanel = new();

    /// <summary>Java <c>centerPanel</c>.</summary>
    private readonly Div centerPanel = new();

    /// <summary>The media chosen for import (the substitute for the ZK <c>Fileupload.get()</c> dialog result).</summary>
    private Media? pendingMedia;

    /// <summary>The media chosen for import (port-only; the Java <c>Fileupload.get()</c> selection).</summary>
    public Media? selectedMedia => pendingMedia;

    /// <summary>Java rawData text (port-only convenience for callers that used the former stub field).</summary>
    public string? rawDataText
    {
        get => rawData.getValue();
        set => rawData.setValue(value);
    }

    /// <summary>Sets the media to load (port-only substitute for <c>Fileupload.get()</c>).</summary>
    public void setMedia(Media? media) => pendingMedia = media;

    /// <summary>Java ctor: <c>initForm()</c>.</summary>
    public WFileImport()
    {
        initForm();
    }

    /// <summary>Java <c>initForm()</c>: static/dynamic initialisation and the border layout (North toolbar, Center
    /// text/preview, South confirm panel).</summary>
    private void initForm()
    {
        log.Info("");
        try
        {
            jbInit();
            dynInit();
            var layout = new Borderlayout();
            form.setWidth("100%");
            form.setClosable(true);
            form.setBorder("normal");
            form.appendChild(layout);
            layout.setHeight("100%");
            layout.setWidth("100%");
            var north = new North();
            layout.appendChild(north);
            north.appendChild(northPanel);
            var center = new Center();
            center.setFlex(true);
            layout.appendChild(center);
            center.appendChild(centerPanel);
            var south = new South();
            layout.appendChild(south);
            south.appendChild(confirmPanel);
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "init", e);
        }
    }  //  init

    /// <summary>Java <c>jbInit()</c>: the toolbar buttons/lists/labels, the raw data textbox and the preview panel.
    /// </summary>
    private void jbInit()
    {
        loadData.setImage(ITheme.MENU_PROCESS_IMAGE);
        loadData.addActionListener(this);
        //
        var charsets = GetAvailableCharsets();
        for (var i = 0; i < charsets.Length; i++)
        {
            fCharset.appendItem(charsets[i].WebName, charsets[i]);
        }

        SetCharset(charsets[0]);
        //
        bFile.setLabel(Msg.GetMsg(Env.GetCtx(), "FileImportFile"));
        bFile.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "FileImportFileInfo"));
        bFile.addEventListener("onClick", this);

        fCharset.setMold("select");
        fCharset.setRows(0);
        fCharset.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Charset", false));

        info.setValue("   ");

        labelFormat.setValue(Msg.Translate(Env.GetCtx(), "AD_ImpFormat_ID"));

        pickFormat.setMold("select");
        pickFormat.setRows(0);

        bNext.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Next"));
        bNext.setLabel(">");
        bNext.addEventListener("onClick", this);

        record.setValue("------");

        bPrevious.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Previous"));
        bPrevious.setLabel("<");
        bPrevious.addEventListener("onClick", this);

        northPanel.appendChild(bFile);
        northPanel.appendChild(fCharset);
        northPanel.appendChild(info);
        northPanel.appendChild(labelFormat);
        northPanel.appendChild(pickFormat);
        northPanel.appendChild(loadData);
        northPanel.appendChild(bPrevious);
        northPanel.appendChild(record);
        northPanel.appendChild(bNext);

        rawData.setWidth("100%");
        rawData.setCols(80);
        rawData.setRows(MAX_SHOWN_LINES);
        rawData.setHeight("40%");

        previewPanel.setWidth("100%");
        previewPanel.setHeight("58%");
        previewPanel.setStyle("overflow: auto");

        centerPanel.setWidth("100%");  //  Elaine 2008/11/07 - fix text area is not expanded in IE7
        centerPanel.setHeight("100%");
        centerPanel.appendChild(rawData);
        centerPanel.appendChild(new Separator());
        centerPanel.appendChild(previewPanel);
        loadData.setVisible(false);
        confirmPanel.addActionListener("onClick", this);
    }

    /// <summary>Java <c>dynInit()</c>: loads the import formats, selects the current charset and disables OK.</summary>
    private void dynInit()
    {
        //  Load formats.
        pickFormat.appendItem(s_none, s_none);

        var sql = MRole.GetDefault().AddAccessSQL("SELECT Name FROM AD_ImpFormat", "AD_ImpFormat",
            MRole.SQL_FULLYQUALIFIED, MRole.SQL_RO);
        try
        {
            using var pstmt = DB.PrepareStatement(sql, (IReadOnlyList<object?>?)null);
            using var rs = pstmt.ExecuteReader();

            while (rs.Read())
            {
                var name = rs.IsDBNull(0) ? null : rs.GetString(0);
                pickFormat.appendItem(name, name);
            }
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, sql, e);
        }

        pickFormat.setSelectedIndex(0);
        pickFormat.addEventListener("onSelect", this);

        var charset = Encoding.UTF8;

        for (var i = 0; i < fCharset.getItemCount(); i++)
        {
            var listitem = fCharset.getItemAtIndex(i);
            var compare = listitem?.getValue() as Encoding;
            if (charset == compare)
            {
                fCharset.setSelectedIndex(i);
                break;
            }
        }

        fCharset.addEventListener("onSelect", this);

        confirmPanel.setEnabled("Ok", false);
    }  //  dynInit

    /// <summary>Java <c>onEvent(Event e)</c>: file / charset / format / next / previous / Ok / loadData / Cancel
    /// handling and the OK enable state.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as org.adempiere.webui.@event.ZkEvent;
        var target = evt?.getTarget() ?? eventArg;

        if (ReferenceEquals(target, bFile))
        {
            cmd_loadFile();
            FillView();
        }
        else if (ReferenceEquals(target, fCharset))
        {
            if (fCharset.getValue() is Encoding charset)
            {
                SetCharset(charset);
            }

            Cmd_reloadFile();
            SetRecordNo(GetRecordNo() - 1);
            cmd_applyFormat(true);
        }
        else if (ReferenceEquals(target, pickFormat))
        {
            cmd_loadFormat();
            FillView();
        }
        else if (ReferenceEquals(target, bNext))
        {
            cmd_applyFormat(true);
        }
        else if (ReferenceEquals(target, bPrevious))
        {
            cmd_applyFormat(false);
        }
        else if (ReferenceEquals(target, confirmPanel.getButton("Ok")))
        {
            SetBusy(true);
            cmd_processData();
            SetBusy(false);
        }
        else if (ReferenceEquals(target, loadData))
        {
            //  Load from Connection.
            ReadFromConnection();
        }
        else if (ReferenceEquals(target, confirmPanel.getButton("Cancel")))
        {
            if (SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
            {
                _ = desktop.closeActiveWindow();
            }

            return;
        }

        //
        confirmPanel.getButton("Ok")?.setEnabled(GetDataSize() > 0 && GetRowCount() > 0);
    }

    /// <summary>Java <c>cmd_loadFile()</c>: takes the selected media (binary stream or reader with the charset),
    /// labels the file button and reloads the file.</summary>
    private void cmd_loadFile()
    {
        Media? media;
        try
        {
            media = Fileupload.Get(this);
        }
        catch (Exception)
        {
            return;
        }

        if (media is null)
        {
            return;
        }

        Stream? file;
        if (media.isBinary())
        {
            file = media.getStreamData();
        }
        else
        {
            var listitem = fCharset.getSelectedItem();
            if (listitem is null)
            {
                file = new ReaderInputStream(media.getReaderData());
            }
            else
            {
                var charset = (Encoding)listitem.getValue()!;
                file = new ReaderInputStream(media.getReaderData(), charset.WebName);
            }
        }

        //
        log.Config(media.getName());
        bFile.setLabel(media.getName());

        Cmd_reloadFile(file);
    }

    /// <summary>Java <c>cmd_loadFormat()</c>: loads the selected format and builds the preview label/field pairs.
    /// </summary>
    private void cmd_loadFormat()
    {
        //  Clear panel.
        previewPanel.Children.Clear();

        var listitem = pickFormat.getSelectedItem();
        var formatName = listitem?.getValue() as string;

        if (formatName is null || formatName.Equals(s_none))
        {
            return;
        }

        var error = LoadFormat(formatName);
        //
        if (error is not null)
        {
            FDialog.error(GetWindowNo(), form, formatName);
            return;
        }

        //  Pointers.
        var size = GetRowCount();
        m_labels = new Label[size];
        m_fields = new Textbox[size];

        for (var i = 0; i < size; i++)
        {
            var row = GetRow(i);
            m_labels[i] = new Label(row?.GetColumnName());

            var hbox = new Hbox();
            hbox.setWidth("100%");
            hbox.setWidths("30%, 70%");
            hbox.setStyle("padding-bottom: 3px");

            hbox.appendChild(m_labels[i].rightAlign());

            var length = (row?.GetEndNo() ?? 0) - (row?.GetStartNo() ?? 0);

            if (length <= 5)
            {
                length = 5;
            }
            else if (length > 20)
            {
                length = 20;
            }

            m_fields[i] = new Textbox();
            m_fields[i].setStyle("margin-left: 2px");

            hbox.appendChild(m_fields[i]);

            previewPanel.appendChild(hbox);
        }

        SetRecordNo(-1);
        //  Visible for load data from connection.
        loadData.setVisible(IsFromConnection());
        ClearPreview();
    }  //  cmd_format

    /// <summary>Java <c>cmd_applyFormat(boolean next)</c>: moves to the next/previous record, clamps the record number
    /// and shows the record label and the parsed field values.</summary>
    private void cmd_applyFormat(bool next)
    {
        if (GetRowCount() == 0 || GetDataSize() == 0)
        {
            return;
        }

        //  Set position.
        if (next)
        {
            AddRecordNo(1);
        }
        else
        {
            AddRecordNo(-1);
        }

        if (GetRecordNo() < 0)
        {
            SetRecordNo(0);
        }
        else if (GetRecordNo() >= GetDataSize())
        {
            SetRecordNo(GetDataSize() - 1);
        }

        record.setText(" " + (GetRecordNo() + 1) + " ");
        //  Line Info.
        var lInfo = ParseLine(GetRecordNo());  //  no label, trace, no ignore
        var size = GetRowCount();
        if (lInfo.Length != size)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "FormatElements=" + size + " != Fields=" + lInfo.Length);
        }

        for (var i = 0; i < size && m_fields is not null && i < m_fields.Length && i < lInfo.Length; i++)
        {
            m_fields[i].setText(lInfo[i]);
        }
    }  //  cmd_applyFormat

    /// <summary>Java <c>cmd_processData()</c>: runs the import process and reports its message/exception.</summary>
    private void cmd_processData()
    {
        string? infoMsg = null;
        try
        {
            infoMsg = Cmd_process();
            ClearView();
        }
        catch (Exception e)
        {
            FDialog.error(GetWindowNo(), form, e.Message);
        }

        if (infoMsg is not null)
        {
            FDialog.info(GetWindowNo(), form, Msg.ParseTranslation(Env.GetCtx(), infoMsg));
        }
    }  //  cmd_processData

    /// <summary>Java <c>setBusy(boolean)</c>: disables/enables the OK button.</summary>
    public override void SetBusy(bool busy) => confirmPanel.setEnabled("Ok", !busy);

    /// <summary>Java camelCase alias of <see cref="SetBusy"/>.</summary>
    public void setBusy(bool busy) => SetBusy(busy);

    /// <summary>Java <c>clearView()</c>: clears the raw data text and the preview.</summary>
    public override void ClearView()
    {
        rawData.setText("");
        ClearPreview();
    }

    /// <summary>Java camelCase alias of <see cref="ClearView"/>.</summary>
    public void clearView() => ClearView();

    /// <summary>Java <c>clearPreview()</c>: resets the record label and invalidates the preview panel.</summary>
    public override void ClearPreview()
    {
        record.setValue("------");
        previewPanel.invalidate();
    }

    /// <summary>Java camelCase alias of <see cref="ClearPreview"/>.</summary>
    public void clearPreview() => ClearPreview();

    /// <summary>Java <c>fillView()</c>: fills the info view and invalidates the form.</summary>
    public override void FillView()
    {
        FillInfoView();
        form.invalidate();
    }

    /// <summary>Java camelCase alias of <see cref="FillView"/>.</summary>
    public void fillView() => FillView();

    /// <summary>Java <c>fillInfoView()</c>: Records=count, Length=length in the info label.</summary>
    public override void FillInfoView()
    {
        info.setText(Msg.GetMsg(Env.GetCtx(), "Records") + "=" + GetDataSize()
            + ", " + Msg.GetMsg(Env.GetCtx(), "Length") + "=" + GetRecordLength(1) + "   ");
    }

    /// <summary>Java camelCase alias of <see cref="FillInfoView"/>.</summary>
    public void fillInfoView() => FillInfoView();

    /// <summary>Java <c>addLine(String line)</c>: prefixes the line to the current raw data text.</summary>
    public override void AddLine(string line)
    {
        line += rawData.getValue();
        rawData.setValue(line);
    }

    /// <summary>Java camelCase alias of <see cref="AddLine"/>.</summary>
    public void addLine(string? line) => AddLine(line ?? string.Empty);

    /// <summary>Java <c>getForm()</c>: the custom form.</summary>
    public ADForm getForm() => form;

    /// <inheritdoc />
    ADForm? IFormController.GetForm() => form;

    /// <summary>The available charsets (substitute for the unported <c>Ini.getAvailableCharsets</c>): the runtime's
    /// encodings de-duplicated by <see cref="Encoding.WebName"/>, in a stable order starting with UTF-8.</summary>
    private static Encoding[] GetAvailableCharsets()
    {
        var result = new List<Encoding>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var encoding in Encoding.GetEncodings().OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (seen.Add(encoding.Name))
            {
                result.Add(encoding.GetEncoding());
            }
        }

        return [.. result];
    }

    /// <summary>Stand-in for <c>org.zkoss.util.media.Media</c>: the uploaded file's name, binary flag and content
    /// (bytes for binary media, text for character media).</summary>
    public sealed class Media
    {
        private readonly byte[]? bytes;
        private readonly string? text;

        /// <summary>Binary media from bytes.</summary>
        public Media(string? name, byte[] content)
        {
            Name = name ?? string.Empty;
            bytes = content;
        }

        /// <summary>Character media from text.</summary>
        public Media(string? name, string? content)
        {
            Name = name ?? string.Empty;
            text = content ?? string.Empty;
        }

        /// <summary>The file name (Java <c>getName()</c>).</summary>
        public string Name { get; }

        /// <summary>Java <c>getName()</c>.</summary>
        public string getName() => Name;

        /// <summary>Whether the media is binary (Java <c>isBinary()</c>): true when created from bytes.</summary>
        public bool isBinary() => bytes is not null;

        /// <summary>Java <c>getStreamData()</c>: the binary content as a stream.</summary>
        public Stream getStreamData() => new MemoryStream(bytes ?? [], writable: false);

        /// <summary>Java <c>getReaderData()</c>: the character content as a reader.</summary>
        public TextReader getReaderData() => new StringReader(text ?? string.Empty);
    }

    /// <summary>Stand-in for the ZK <c>Fileupload</c> dialog: returns the media supplied through
    /// <see cref="setMedia"/> (the browser upload dialog is not available in the port).</summary>
    public static class Fileupload
    {
        /// <summary>Java <c>Fileupload.get()</c>.</summary>
        public static Media? Get(WFileImport form) => form.pendingMedia;
    }
}
