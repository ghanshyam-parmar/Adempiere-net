using System.Text;
using Compiere.Model.Support;
using Compiere.Util;
using Component = org.adempiere.webui.component;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;
using LogLevel = Compiere.Util.LogLevel;

namespace org.adempiere.webui.panel;

/// <summary>
/// Port of <c>org.adempiere.webui.panel.WAttachment</c> (587 J): the attachment window (attachment list, add/delete/export
/// actions, file upload, preview iframe, description text and the OK/Cancel/DeleteAll/Refresh confirm panel).
/// </summary>
/// <remarks>
/// <para><b>Ported (all methods and bodies of the Java class):</b> the five-argument constructor (model lookup/create,
/// <c>staticInit</c>, <c>loadAttachments</c>, show window, deferred preview + re-sync script, modal), <c>staticInit</c> (the
/// whole component tree: border layout, north panel with toolbar + list + text box, preview panel, south confirm panel,
/// images/tooltips/listeners), <c>dispose</c>, <c>loadAttachments</c>, <c>displayData</c>, <c>displaySelected</c>,
/// <c>getFileName</c>, <c>onEvent</c> (OK save/delete + close, Cancel, DeleteAll, Delete entry, list select, Load, Save,
/// Refresh, Timer), <c>loadFile</c> (update an existing entry or append a new one), <c>getMediaData</c> (in-memory bytes
/// or 1000-byte-buffered stream copy), <c>deleteAttachment</c>, <c>deleteAttachmentEntry</c> and
/// <c>saveAttachmentToFile</c>.</para>
/// <para><b>ZK stand-ins.</b> The ZK types that have no ported component - <c>Iframe</c>, <c>Div</c>,
/// <c>org.zkoss.zul.Timer</c>, <c>org.zkoss.util.media.Media</c>/<c>AMedia</c> - are the nested stand-ins
/// <see cref="Iframe"/>, <see cref="Div"/>, <see cref="Timer"/>, <see cref="Media"/> and <see cref="AMedia"/> below (the
/// same approach as <c>ZkReportViewer.ReportIframe</c>/<c>ReportMedia</c>/<c>ReportDiv</c>). The ported widgets are
/// <see cref="Component.Window"/>, <see cref="Component.Borderlayout"/>, <see cref="Component.North"/>,
/// <see cref="Component.Center"/>, <see cref="Component.South"/>, <see cref="Component.Hbox"/>,
/// <see cref="Component.Panel"/>, <see cref="Component.Textbox"/>, <see cref="Component.Listbox"/>,
/// <see cref="Component.ListItem"/> and <see cref="Component.Button"/>. The component tree is built and kept as state
/// exactly as in Java; the ZK DOM/browser rendering, the real iframe preview and a blocking modal loop are not
/// available.</para>
/// <para><b>Substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Fileupload.get(true)</c> / the upload <c>Media</c> are not ported (no ZK upload component). The web layer (or
/// a test) supplies the selected file through <see cref="FileUploadProvider"/> (file name + bytes, the same hook shape as
/// <c>ZkReportViewer.FileUploadProvider</c>) or through <see cref="MediaProvider"/> (a full <see cref="Media"/>, which
/// also allows exercising the non-in-memory stream branch of <c>getMediaData</c>). With neither hook set,
/// <c>loadFile()</c> logs a warning and returns as if the chooser had been cancelled; <see langword="null"/> from a hook
/// is a cancel exactly like <c>Fileupload.get(true)</c> returning null.</item>
/// <item><c>Filedownload.save(media)</c> is not ported (no ZK download channel): <c>saveAttachmentToFile()</c> keeps the
/// generated <see cref="AMedia"/> on <see cref="LastDownload"/> and logs it for the web layer to serve (the
/// <c>ZkReportViewer.LastDownload</c>/<c>WBrowser</c> precedent).</item>
/// <item><c>Clients.response(new AuScript(null, script))</c>: there is no ZK client channel, so the generated re-sync
/// script is added to <see cref="ClientScripts"/> and logged instead of being sent.</item>
/// <item><c>Clients.response(new AuEcho(this, "displaySelected", null))</c>: the echo round-trip is not ported; like
/// <c>InfoPanel</c>, the callback is invoked directly, so <see cref="displayData"/> displays the selected entry
/// immediately whether <c>immediate</c> is true or false.</item>
/// <item><c>doModal()</c> (ZK modal loop) is represented by the <see cref="Modal"/> / <see cref="isModal"/> flag set at
/// the end of the constructor; it does not block. <c>this.detach()</c> in <c>dispose()</c> is represented by
/// <c>base.dispose()</c> (the ported <c>Window</c> marks <see cref="Component.Window.Disposed"/>) plus the
/// <c>desktop.closeActiveWindow()</c> call the previous stub and <c>WLocationDialog.dispose</c> use, because the port
/// has no ZK page to detach from.</item>
/// <item><c>northPanel.setCollapsible(false)</c> / <c>northPanel.setSplittable(false)</c>: the ported
/// <see cref="Component.North"/> stand-in has no such members, so the flags are recorded as component attributes
/// (<c>"collapsible"</c>, <c>"splittable"</c>).</item>
/// <item><c>cbContent.removeItemAt(index)</c>: the ported <see cref="Component.Listbox"/> has no <c>removeItemAt</c>;
/// the private helper <see cref="removeItemAt"/> removes the item through <c>removeChild</c> and re-selects the item
/// that shifts into the removed position (or the new last item, or -1 when empty), matching ZK's select-mold
/// behaviour.</item>
/// <item><c>m_attachment.setBinaryData(new byte[0])</c> ("ATTENTION! HEAVY HACK HERE... Else it will not save :(") in the
/// OK handler: the generated <c>X_AD_Attachment.BinaryData</c> property is read-only and <c>MAttachment.SetBinaryData</c>
/// is private, so the port calls the public <c>PO.Set_ValueOfColumn(MAttachment.COLUMNNAME_BinaryData, ...)</c>, the
/// same unvalidated write the generated setter performs through <c>Set_ValueNoCheck</c>.</item>
/// <item><c>m_attachment.getTextMsg()</c>/<c>setTextMsg(String)</c>/<c>getEntryCount()</c>/<c>getEntryName(i)</c>/
/// <c>getEntry(i)</c>/<c>addEntry(name, data)</c>/<c>updateEntry(i, data)</c>/<c>deleteEntry(i)</c>/
/// <c>saveEx()</c>/<c>delete(true)</c> map to <see cref="MAttachment.GetTextMsg"/>,
/// <c>MAttachment.TextMsg</c>, <see cref="MAttachment.GetEntryCount"/>, <see cref="MAttachment.GetEntryName"/>,
/// <see cref="MAttachment.GetEntry"/>, <see cref="MAttachment.AddEntry(string?, byte[]?)"/>,
/// <see cref="MAttachment.UpdateEntry(int, byte[]?)"/>, <see cref="MAttachment.DeleteEntry"/>, <c>SaveEx()</c> and
/// <c>Delete(true)</c>; entry <c>getData()</c>/<c>getName()</c>/<c>getContentType()</c>/<c>toStringX()</c> map to
/// <see cref="MAttachmentEntry.GetData"/>, <see cref="MAttachmentEntry.GetName"/>,
/// <see cref="MAttachmentEntry.GetContentType"/> and <see cref="MAttachmentEntry.ToStringX"/>.</item>
/// <item><c>getMediaData</c>: Java's <c>InputStream.read(buf)</c> returns -1 at EOF; .NET's <c>Stream.Read</c> returns 0,
/// so the loop condition is <c>&gt; 0</c>. <c>ByteArrayOutputStream</c> is a <see cref="MemoryStream"/>; an
/// <c>IOException</c> logs at SEVERE and throws <see cref="InvalidOperationException"/> (the C# counterpart of Java's
/// <c>IllegalStateException</c>).</item>
/// <item>Events: <c>Events.ON_CLICK</c> is the string <c>"onClick"</c> and <c>Events.ON_SELECT</c> is <c>"onSelect"</c>
/// (the port has no <c>Events</c> class). <see cref="onEvent"/> accepts a <see cref="ZkEvent"/> (its <c>getTarget()</c> is
/// matched against the buttons/list/timer) or the target component directly, like the other ported dialogs. The
/// <c>e.getTarget() instanceof Timer</c> branch matches the nested <see cref="Timer"/> stand-in.</item>
/// <item>Null-safety: Java dereferences the upload <c>Media</c> after an <c>InterruptedException</c> (it stays null and
/// would throw NPE), the list item in <c>getFileName</c>, the entry/byte data and the preview in some paths. The port
/// keeps Java's control flow and guards those null cases (return / null) instead of throwing; behaviour is unchanged
/// whenever the values are present. The Java off-by-one test <c>getEntryCount() &lt; index</c> (rather than
/// <c>&lt;=</c>) in <c>saveAttachmentToFile</c> is preserved verbatim.</item>
/// </list>
/// <para><b>Compatibility:</b> the previous 38-line stub only had a two-argument constructor
/// <c>WAttachment(int windowNo, int adAttachmentId)</c> (still kept, delegating with table/record 0) and public
/// <c>windowNo</c>/<c>AD_Attachment_ID</c> properties (kept for existing callers). New callers should use the faithful
/// five-argument constructor; <c>AbstractADWindowPanel.onAttachment</c> still calls the two-argument stub overload and
/// therefore needs to pass <c>tab.GetAD_Table_ID()</c>/<c>tab.GetRecord_ID()</c> for the new-attachment case
/// (<c>AD_Attachment_ID == 0</c>), as the Java caller does. <c>serialVersionUID</c> becomes
/// <see cref="SerialVersionUid"/>; the Java <c>log</c> becomes a private static logger as in the other ports.</para>
/// </remarks>
public class WAttachment : Component.Window
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public const long SerialVersionUid = 2923895336573554570L;

    /// <summary>Logger (Java <c>private static CLogger log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WAttachment));

    /// <summary>ZK <c>Events.ON_CLICK</c> (the port has no <c>Events</c> class).</summary>
    private const string EVENT_ON_CLICK = "onClick";

    /// <summary>ZK <c>Events.ON_SELECT</c>.</summary>
    private const string EVENT_ON_SELECT = "onSelect";

    /// <summary>Window No (Java <c>m_WindowNo</c>).</summary>
    private int m_WindowNo;

    /// <summary>Attachment (Java <c>m_attachment</c>).</summary>
    private MAttachment m_attachment;

    /// <summary>Change (Java <c>m_change</c>).</summary>
    private bool m_change = false;

    private Iframe preview = new Iframe();

    private Component.Textbox text = new Component.Textbox();

    private Component.Listbox cbContent = new Component.Listbox();

    private Component.Button bDelete = new Component.Button();
    private Component.Button bSave = new Component.Button();
    private Component.Button bDeleteAll = new Component.Button();
    private Component.Button bLoad = new Component.Button();
    private Component.Button bCancel = new Component.Button();
    private Component.Button bOk = new Component.Button();
    private Component.Button bRefresh = new Component.Button();

    private Component.Panel previewPanel = new Component.Panel();

    private Component.Borderlayout mainPanel = new Component.Borderlayout();

    private Component.Hbox toolBar = new Component.Hbox();

    private Component.Hbox confirmPanel = new Component.Hbox();

    private int displayIndex;

    /**************************************************************************
     * Port accessors (not in Java; the Java fields above are private)
     **************************************************************************/

    /// <summary>The window number (kept from the stub; Java private <c>m_WindowNo</c>).</summary>
    public int windowNo => m_WindowNo;

    /// <summary>The AD_Attachment_ID passed to the constructor (kept from the stub).</summary>
    public int AD_Attachment_ID { get; }

    /// <summary>Port accessor: the attachment model (Java private <c>m_attachment</c>).</summary>
    public MAttachment Attachment => m_attachment;

    /// <summary>Port accessor: the change flag (Java private <c>m_change</c>).</summary>
    public bool Changed => m_change;

    /// <summary>Port accessor: alias of <see cref="Changed"/> (the <c>WLocationDialog.changed</c> naming).</summary>
    public bool changed => m_change;

    /// <summary>Port accessor: the current preview index (Java private <c>displayIndex</c>).</summary>
    public int DisplayIndex => displayIndex;

    /// <summary>Port accessor: the preview iframe stand-in (Java private <c>preview</c>; null after <see cref="dispose"/>).</summary>
    public Iframe? Preview => preview;

    /// <summary>Port accessor: the description text box (Java private <c>text</c>).</summary>
    public Component.Textbox TextBox => text;

    /// <summary>Port accessor: the attachment list box (Java private <c>cbContent</c>).</summary>
    public Component.Listbox ContentList => cbContent;

    /// <summary>Port accessor: the preview panel (Java private <c>previewPanel</c>).</summary>
    public Component.Panel PreviewPanel => previewPanel;

    /// <summary>Port accessor: the border layout (Java private <c>mainPanel</c>).</summary>
    public Component.Borderlayout MainPanel => mainPanel;

    /// <summary>Port accessor: the tool bar (Java private <c>toolBar</c>).</summary>
    public Component.Hbox ToolBar => toolBar;

    /// <summary>Port accessor: the confirm panel (Java private <c>confirmPanel</c>).</summary>
    public Component.Hbox ConfirmPanel => confirmPanel;

    /// <summary>Port accessor: the OK button (Java private <c>bOk</c>).</summary>
    public Component.Button OkButton => bOk;

    /// <summary>Port accessor: the Cancel button (Java private <c>bCancel</c>).</summary>
    public Component.Button CancelButton => bCancel;

    /// <summary>Port accessor: the delete-entry button (Java private <c>bDelete</c>).</summary>
    public Component.Button DeleteButton => bDelete;

    /// <summary>Port accessor: the delete-all button (Java private <c>bDeleteAll</c>).</summary>
    public Component.Button DeleteAllButton => bDeleteAll;

    /// <summary>Port accessor: the load/upload button (Java private <c>bLoad</c>).</summary>
    public Component.Button LoadButton => bLoad;

    /// <summary>Port accessor: the export/save button (Java private <c>bSave</c>).</summary>
    public Component.Button SaveButton => bSave;

    /// <summary>Port accessor: the refresh button (Java private <c>bRefresh</c>).</summary>
    public Component.Button RefreshButton => bRefresh;

    /// <summary>Whether <c>doModal()</c> was reached in the constructor (ZK modal loop substitute).</summary>
    public bool Modal { get; private set; }

    /// <summary>Java ZK <c>isModal()</c> substitute: the <see cref="Modal"/> flag.</summary>
    public bool isModal() => Modal;

    /// <summary>Scripts queued in place of <c>Clients.response(new AuScript(...))</c> (the constructor's iframe re-sync
    /// script).</summary>
    public List<string> ClientScripts { get; } = [];

    /// <summary>The last attachment exported by <c>saveAttachmentToFile()</c> (substitute for the unported ZK
    /// <c>Filedownload.save(media)</c>; the web layer can serve it).</summary>
    public Media? LastDownload { get; private set; }

    /// <summary>Port hook substituting the unported ZK <c>Fileupload.get(true)</c>: returns the selected file name and
    /// bytes, or <see langword="null"/> when the chooser was cancelled. Same shape as
    /// <c>ZkReportViewer.FileUploadProvider</c>.</summary>
    public Func<(string? FileName, byte[]? Data)?>? FileUploadProvider { get; set; }

    /// <summary>Port hook substituting <c>Fileupload.get(true)</c> with a complete <see cref="Media"/> (possibly
    /// stream-backed, so the non-in-memory branch of <c>getMediaData</c> can be exercised). When set it takes precedence
    /// over <see cref="FileUploadProvider"/>; <see langword="null"/> means cancelled.</summary>
    public Func<Media?>? MediaProvider { get; set; }

    /// <summary>
    /// Constructor (Java <c>WAttachment(int WindowNo, int AD_Attachment_ID, int AD_Table_ID, int Record_ID, String
    /// trxName)</c>): loads the attachment, if ID &lt;&gt; 0, or creates a new model for table/record.
    /// </summary>
    /// <param name="windowNo">window no (Java <c>WindowNo</c>).</param>
    /// <param name="adAttachmentId">AD_Attachment_ID (Java <c>AD_Attachment_ID</c>); 0 creates a new attachment.</param>
    /// <param name="adTableId">AD_Table_ID (Java <c>AD_Table_ID</c>).</param>
    /// <param name="recordId">record key (Java <c>Record_ID</c>).</param>
    /// <param name="trxName">transaction (Java <c>trxName</c>).</param>
    public WAttachment(int windowNo, int adAttachmentId, int adTableId, int recordId, string? trxName = null)
    {
        log.Config("ID=" + adAttachmentId + ", Table=" + adTableId + ", Record=" + recordId);

        m_WindowNo = windowNo;
        AD_Attachment_ID = adAttachmentId;

        try
        {
            staticInit();
        }
        catch (Exception ex)
        {
            log.Log(LogLevel.Severe, string.Empty, ex);
        }

        //	Create Model

        if (adAttachmentId == 0)
        {
            m_attachment = new MAttachment(Env.GetCtx(), adTableId, recordId, trxName);
        }
        else
        {
            m_attachment = new MAttachment(Env.GetCtx(), adAttachmentId, trxName);
        }

        loadAttachments();

        try
        {
            setAttribute(Component.Window.MODE_KEY, Component.Window.MODE_HIGHLIGHTED);
            org.adempiere.webui.apps.AEnv.showWindow(this);
            displayData(0, false);
            string script = "setTimeout(\"$e('" + preview.getUuid() + "').src = $e('" +
                preview.getUuid() + "').src\", 1000)";
            //	Java: Clients.response(new AuScript(null, script)); - no ZK client channel in the port: queue + log.
            ClientScripts.Add(script);
            log.Config(script);

            //	enter modal
            doModal();
        }
        catch (Exception)
        {
            //	Java swallows these exceptions.
        }
    } // WAttachment

    /// <summary>
    /// Two-argument stub constructor kept for the existing <c>AbstractADWindowPanel.onAttachment()</c> caller. The Java
    /// constructor takes the table and record as well; callers that may create a new attachment
    /// (<c>AD_Attachment_ID == 0</c>) must use the five-argument constructor, otherwise the model gets table/record 0.
    /// </summary>
    /// <param name="windowNo">window no.</param>
    /// <param name="adAttachmentId">AD_Attachment_ID.</param>
    public WAttachment(int windowNo, int adAttachmentId)
        : this(windowNo, adAttachmentId, 0, 0, null)
    {
    }

    /// <summary>
    /// Java ZK <c>doModal()</c> (called at the end of the constructor): enters the modal event loop. The port has no ZK
    /// modal loop / page, so the call only records <see cref="Modal"/> (and <see cref="isModal"/>) and returns.
    /// </summary>
    private void doModal()
    {
        Modal = true;
    }

    /// <summary>
    /// Static setup (Java <c>void staticInit() throws Exception</c>).
    /// <pre>
    /// - northPanel
    ///     - toolBar
    ///     - title
    /// - centerPane [split]
    ///     - previewPanel (left)
    ///     - text (right)
    /// - confirmPanel
    /// </pre>
    /// </summary>
    public void staticInit()
    {
        this.setMaximizable(true);
        this.setWidth("700px");
        this.setHeight("600px");
        this.setTitle("Attachment");
        this.setClosable(true);
        this.setSizable(true);
        this.setBorder("normal");
        this.appendChild(mainPanel);
        mainPanel.setHeight("100%");
        mainPanel.setWidth("100%");

        var northPanel = new Component.North();
        //	Java: northPanel.setCollapsible(false); northPanel.setSplittable(false); - the North stand-in has no such
        //	members; the flags are recorded as attributes.
        northPanel.setAttribute("collapsible", false);
        northPanel.setAttribute("splittable", false);

        cbContent.setMold("select");
        cbContent.setRows(0);
        cbContent.addEventListener(EVENT_ON_SELECT, this);

        toolBar.appendChild(bLoad);
        toolBar.appendChild(bDelete);
        toolBar.appendChild(bSave);
        toolBar.appendChild(cbContent);

        mainPanel.appendChild(northPanel);
        var div = new Div();
        div.appendChild(toolBar);
        text.setRows(3);
        text.setWidth("100%");
        div.appendChild(text);
        northPanel.appendChild(div);

        bSave.setEnabled(false);
        bSave.setImage("/images/Export16.png");
        bSave.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "AttachmentSave"));
        bSave.addEventListener(EVENT_ON_CLICK, this);

        bLoad.setImage("/images/Import16.png");
        bLoad.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Load"));
        bLoad.addEventListener(EVENT_ON_CLICK, this);

        bDelete.setImage("/images/Delete16.png");
        bDelete.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Delete"));
        bDelete.addEventListener(EVENT_ON_CLICK, this);

        previewPanel.appendChild(preview);
        preview.setHeight("100%");
        preview.setWidth("100%");

        var centerPane = new Component.Center();
        centerPane.setAutoscroll(true);
        centerPane.setFlex(true);
        mainPanel.appendChild(centerPane);
        centerPane.appendChild(previewPanel);

        var southPane = new Component.South();
        mainPanel.appendChild(southPane);
        southPane.appendChild(confirmPanel);
        southPane.setHeight("30px");

        bCancel.setImage("/images/Cancel16.png");
        bCancel.addEventListener(EVENT_ON_CLICK, this);

        bOk.setImage("/images/Ok16.png");
        bOk.addEventListener(EVENT_ON_CLICK, this);

        bDeleteAll.setImage("/images/Delete16.png");
        bDeleteAll.addEventListener(EVENT_ON_CLICK, this);

        bRefresh.setImage("/images/Refresh16.png");
        bRefresh.addEventListener(EVENT_ON_CLICK, this);

        confirmPanel.appendChild(bDeleteAll);
        confirmPanel.appendChild(bRefresh);
        confirmPanel.appendChild(bCancel);
        confirmPanel.appendChild(bOk);
    }

    /// <summary>
    /// Dispose (Java <c>public void dispose()</c>): drops the preview and closes the window. Java's ZK <c>detach()</c>
    /// has no counterpart in the port; <c>base.dispose()</c> marks the ported window disposed and the active window is
    /// closed on the desktop (the convention of the previous stub and <c>WLocationDialog.dispose</c>).
    /// </summary>
    public new void dispose()
    {
        preview = null!;
        base.dispose();
        if (org.adempiere.webui.session.SessionManager.getAppDesktop() is org.adempiere.webui.desktop.IDesktop desktop)
        {
            _ = desktop.closeActiveWindow();
        }
    } // dispose

    /// <summary>Load Attachments (Java <c>private void loadAttachments()</c>): description text and the entry combo.</summary>
    private void loadAttachments()
    {
        log.Config("");

        //	Set Text/Description

        string? sText = m_attachment.GetTextMsg();

        if (sText == null)
        {
            text.setText("");
        }
        else
        {
            text.setText(sText);
        }

        //	Set Combo

        int size = m_attachment.GetEntryCount();

        for (int i = 0; i < size; i++)
        {
            cbContent.appendItem(m_attachment.GetEntryName(i), m_attachment.GetEntryName(i));
        }

        if (size > 0)
        {
            cbContent.setSelectedIndex(0);
        }
    } // loadAttachment

    /// <summary>
    /// Display gif or jpg in gifPanel (Java <c>private void displayData(int index, boolean immediate)</c>). Resets the
    /// preview and the delete/save buttons and selects the entry to display. The Java non-immediate branch defers
    /// <c>displaySelected()</c> through <c>AuEcho</c>; the port calls it directly (see the class remarks).
    /// </summary>
    /// <param name="index">entry index.</param>
    /// <param name="immediate">whether to display now (Java true) or through the ZK echo (Java false).</param>
    private void displayData(int index, bool immediate)
    {
        //	Reset UI
        preview.setSrc(null);

        bDelete.setEnabled(false);
        bSave.setEnabled(false);

        displayIndex = index;

        //	Java: if (immediate) displaySelected(); else Clients.response(new AuEcho(this, "displaySelected", null));
        //	The ZK echo round-trip is not ported: the echo callback is invoked directly (InfoPanel precedent).
        if (immediate)
        {
            displaySelected();
        }
        else
        {
            displaySelected();
        }
    } // displayData

    /// <summary>
    /// Use to refresh preview frame, don't call directly (Java <c>public void displaySelected()</c>): enables the
    /// save/delete buttons and puts the selected entry's media into the preview iframe.
    /// </summary>
    public void displaySelected()
    {
        MAttachmentEntry? entry = m_attachment.GetEntry(displayIndex);
        log.Config("Index=" + displayIndex + " - " + entry);
        byte[]? data = entry?.GetData();
        if (entry != null && data != null)
        {
            bSave.setEnabled(true);
            bDelete.setEnabled(true);

            log.Config(entry.ToStringX());

            try
            {
                AMedia media = new AMedia(entry.GetName(), null, entry.GetContentType(), data);

                preview.setContent(media);
                preview.setVisible(true);
                preview.invalidate();
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "attachment", e);
            }
        }
    }

    /// <summary>
    /// Get File Name with index (Java <c>private String getFileName(int index)</c>).
    /// </summary>
    /// <param name="index">index.</param>
    /// <returns>file name or null.</returns>
    private string? getFileName(int index)
    {
        string? fileName = null;

        if (cbContent.getItemCount() > index)
        {
            Component.ListItem? listitem = cbContent.getItemAtIndex(index);
            fileName = listitem?.Value as string;
        }

        return fileName;
    } // getFileName

    /// <summary>
    /// Action Listener (Java <c>public void onEvent(Event e)</c>). The event may be a <see cref="ZkEvent"/> (its target is
    /// matched) or the target component itself.
    /// </summary>
    /// <param name="e">the event or event target.</param>
    public void onEvent(object? e)
    {
        var target = e is ZkEvent zkEvent ? zkEvent.getTarget() : e;

        //	Save and Close

        if (target == bOk)
        {
            string newText = text.getText() ?? string.Empty;

            string oldText = m_attachment.GetTextMsg() ?? string.Empty;

            if (!m_change)
            {
                m_change = !string.Equals(newText, oldText, StringComparison.Ordinal);
            }

            if (newText.Length > 0 || m_attachment.GetEntryCount() > 0)
            {
                if (m_change)
                {
                    //	Java: m_attachment.setBinaryData(new byte[0]); // ATTENTION! HEAVY HACK HERE... Else it will not save :(
                    //	The generated C# BinaryData property is read-only and MAttachment.SetBinaryData is private; the
                    //	public PO.Set_ValueOfColumn is the same unvalidated write the generated Java setter performs.
                    m_attachment.Set_ValueOfColumn(MAttachment.COLUMNNAME_BinaryData, Array.Empty<byte>());
                    m_attachment.TextMsg = text.getText();
                    m_attachment.SaveEx();
                }
            }
            else
            {
                _ = m_attachment.Delete(true);
            }

            dispose();
        }

        //	Cancel

        else if (target == bCancel)
        {
            dispose();
        }

        //	Delete Attachment

        else if (target == bDeleteAll)
        {
            deleteAttachment();
            dispose();
        }

        //	Delete individual entry and Return

        else if (target == bDelete)
        {
            deleteAttachmentEntry();
        }

        //	Show Data

        else if (target == cbContent)
        {
            displayData(cbContent.getSelectedIndex(), false);
        }

        //	Load Attachment

        else if (target == bLoad)
        {
            loadFile();
        }

        //	Open Attachment

        else if (target == bSave)
        {
            saveAttachmentToFile();
        }

        else if (target == bRefresh)
        {
            displayData(displayIndex, true);
        }
        else if (target is Timer)
        {
            displayData(displayIndex, true);
        }
    } // onEvent

    /**************************************************************************
     *	Load file for attachment
     **************************************************************************/

    /// <summary>
    /// Load file for attachment (Java <c>private void loadFile()</c>): asks for a file (substituted by
    /// <see cref="FileUploadProvider"/>/<see cref="MediaProvider"/>), updates an existing entry with the same name or
    /// appends a new one, selects and displays it and sets the change flag.
    /// </summary>
    private void loadFile()
    {
        log.Info("");

        preview.setVisible(false);

        Media? media = null;

        try
        {
            if (MediaProvider == null && FileUploadProvider == null)
            {
                log.Warning("Fileupload.get(true) is not ported and no upload provider is set - load cancelled");
                preview.setVisible(true);
                preview.invalidate();
                return;
            }

            //	Java: media = Fileupload.get(true);
            media = getUploadedMedia();

            if (media != null)
            {
                //	pdfViewer.setContent(media);
            }
            else
            {
                preview.setVisible(true);
                preview.invalidate();
                return;
            }
        }
        catch (OperationCanceledException e)
        {
            //	Java catches InterruptedException here and logs it.
            log.Log(LogLevel.Warning, e.Message, e);
        }

        //	Java falls through to media.getName() after InterruptedException (media stays null -> NPE); the port returns.
        if (media == null)
        {
            return;
        }

        string? fileName = media.getName();
        log.Config(fileName ?? string.Empty);
        int cnt = m_attachment.GetEntryCount();

        //	update
        for (int i = 0; i < cnt; i++)
        {
            if (string.Equals(m_attachment.GetEntryName(i), fileName, StringComparison.Ordinal))
            {
                _ = m_attachment.UpdateEntry(i, getMediaData(media));
                cbContent.setSelectedIndex(i);
                displayData(cbContent.getSelectedIndex(), false);
                m_change = true;
                return;
            }
        }

        //	new
        if (m_attachment.AddEntry(fileName, getMediaData(media)))
        {
            cbContent.appendItem(media.getName(), media.getName());
            cbContent.setSelectedIndex(cbContent.getItemCount() - 1);
            displayData(cbContent.getSelectedIndex(), false);
            m_change = true;
        }
    } // getFileName

    /// <summary>
    /// Substitute for <c>Fileupload.get(true)</c>: consumes <see cref="MediaProvider"/> or
    /// <see cref="FileUploadProvider"/> and returns the selected upload media, or null on cancel.
    /// </summary>
    private Media? getUploadedMedia()
    {
        if (MediaProvider != null)
        {
            return MediaProvider();
        }

        if (FileUploadProvider != null && FileUploadProvider() is { } upload)
        {
            return new Media(upload.FileName, null, null, upload.Data);
        }

        return null;
    }

    /// <summary>
    /// Reads the uploaded media bytes (Java <c>private byte[] getMediaData(Media media)</c>): in-memory media return
    /// <c>getByteData()</c>; stream media are copied in 1000-byte chunks.
    /// </summary>
    /// <param name="media">the uploaded media.</param>
    /// <returns>the bytes.</returns>
    private byte[]? getMediaData(Media media)
    {
        byte[]? bytes = null;

        if (media.inMemory())
        {
            bytes = media.getByteData();
        }
        else
        {
            Stream? is_ = media.getStreamData();
            if (is_ == null)
            {
                //	Java would throw NullPointerException on is.read(buf); guarded.
                return null;
            }

            var baos = new MemoryStream();
            byte[] buf = new byte[1000];
            int byteread;
            try
            {
                //	Java: while ((byteread = is.read(buf)) != -1); .NET Stream.Read returns 0 at EOF.
                while ((byteread = is_.Read(buf, 0, buf.Length)) > 0)
                {
                    baos.Write(buf, 0, byteread);
                }
            }
            catch (IOException e)
            {
                log.Log(LogLevel.Severe, e.Message, e);
                throw new InvalidOperationException(e.Message);
            }

            bytes = baos.ToArray();
        }

        return bytes;
    }

    /// <summary>
    /// Delete entire Attachment (Java <c>private void deleteAttachment()</c>): asks for confirmation and deletes the
    /// model. The confirmation goes through <see cref="org.adempiere.webui.window.FDialog.ask(int, object?, string?)"/>.
    /// </summary>
    private void deleteAttachment()
    {
        log.Info("");

        if (org.adempiere.webui.window.FDialog.ask(m_WindowNo, this, "AttachmentDelete?"))
        {
            _ = m_attachment.Delete(true);
        }
    } // deleteAttachment

    /// <summary>
    /// Delete Attachment Entry (Java <c>private void deleteAttachmentEntry()</c>): asks for confirmation, deletes the
    /// selected entry from the model and the list and marks the attachment changed.
    /// </summary>
    private void deleteAttachmentEntry()
    {
        log.Info("");

        int index = cbContent.getSelectedIndex();
        string? fileName = getFileName(index);

        if (fileName == null)
        {
            return;
        }

        if (org.adempiere.webui.window.FDialog.ask(m_WindowNo, this, "AttachmentDeleteEntry?"))
        {
            if (m_attachment.DeleteEntry(index))
            {
                removeItemAt(index);
            }

            m_change = true;
        }
    } // deleteAttachment

    /// <summary>
    /// Substitute for ZK <c>Listbox.removeItemAt(index)</c> (the ported <see cref="Component.Listbox"/> has no such
    /// method): removes the item through <c>removeChild</c> and, when it was the selected one, selects the item that
    /// shifts into the freed position (or the new last item, or -1 when the list is empty).
    /// </summary>
    /// <param name="index">the item index to remove.</param>
    private void removeItemAt(int index)
    {
        var item = cbContent.getItemAtIndex(index);
        if (item == null)
        {
            return;
        }

        bool wasSelected = cbContent.getSelectedIndex() == index;
        _ = cbContent.removeChild(item);
        if (wasSelected)
        {
            cbContent.setSelectedIndex(Math.Min(index, cbContent.getItemCount() - 1));
        }
    }

    /// <summary>
    /// Save Attachment to File (Java <c>private void saveAttachmentToFile()</c>): builds an <see cref="AMedia"/> for the
    /// selected entry. ZK <c>Filedownload.save(media)</c> is not ported; the media is kept on <see cref="LastDownload"/>
    /// and logged for the web layer to serve.
    /// </summary>
    private void saveAttachmentToFile()
    {
        int index = cbContent.getSelectedIndex();
        log.Info("index=" + index);

        //	Java off-by-one quirk preserved: "< index" (not "<=").
        if (m_attachment.GetEntryCount() < index)
        {
            return;
        }

        MAttachmentEntry? entry = m_attachment.GetEntry(index);
        byte[]? data = entry?.GetData();
        if (entry != null && data != null)
        {
            try
            {
                AMedia media = new AMedia(entry.GetName(), null, entry.GetContentType(), data);
                //	Java: Filedownload.save(media); - no ZK download channel: record + log (ZkReportViewer precedent).
                LastDownload = media;
                log.Info("Download " + media.getName() + " (" + media.getContentType() + ")");
            }
            catch (Exception e)
            {
                log.Log(LogLevel.Severe, "attachment", e);
            }
        }
    } // saveAttachmentToFile

    /**************************************************************************
     * 	ZK stand-ins without a ported component (documented on the class)
     **************************************************************************/

    /// <summary>
    /// Stand-in for <c>org.zkoss.zul.Iframe</c>: the preview frame state (generated uuid, src, content, size,
    /// visibility and invalidation count). The ZK DOM/iframe itself is not ported.
    /// </summary>
    public sealed class Iframe
    {
        /// <summary>Creates the frame with a generated ZK-like uuid.</summary>
        public Iframe()
        {
            Uuid = Guid.NewGuid().ToString("N");
        }

        /// <summary>The component uuid (Java ZK <c>getUuid()</c>).</summary>
        public string Uuid { get; }

        /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>).</summary>
        public string? Id { get; set; }

        /// <summary>The src URL (Java ZK <c>getSrc()</c>/<c>setSrc(String)</c>).</summary>
        public string? Src { get; private set; }

        /// <summary>The content shown in the frame (Java ZK <c>getContent()</c>): the preview media.</summary>
        public Media? Content { get; private set; }

        /// <summary>Width (Java ZK <c>getWidth()</c>/<c>setWidth(String)</c>).</summary>
        public string? Width { get; private set; }

        /// <summary>Height (Java ZK <c>getHeight()</c>/<c>setHeight(String)</c>).</summary>
        public string? Height { get; private set; }

        /// <summary>Visibility (Java ZK <c>isVisible()</c>/<c>setVisible(boolean)</c>).</summary>
        public bool Visible { get; private set; } = true;

        /// <summary>Number of <c>invalidate()</c> calls (Java ZK <c>invalidate()</c>; ZK re-renders, the port counts).</summary>
        public int InvalidateCount { get; private set; }

        /// <summary>Java ZK <c>getUuid()</c>.</summary>
        public string getUuid() => Uuid;

        /// <summary>Java ZK <c>getId()</c>.</summary>
        public string? getId() => Id;

        /// <summary>Java ZK <c>setId(String)</c>.</summary>
        public void setId(string? id) => Id = id;

        /// <summary>Java ZK <c>getSrc()</c>.</summary>
        public string? getSrc() => Src;

        /// <summary>Java ZK <c>setSrc(String)</c>: setting a src (or null to reset) clears the displayed content.</summary>
        public void setSrc(string? src)
        {
            Src = src;
            Content = null;
        }

        /// <summary>Java ZK <c>setContent(Media)</c>: setting content clears the src URL.</summary>
        public void setContent(Media? media)
        {
            Content = media;
            Src = null;
        }

        /// <summary>Java ZK <c>getContent()</c>.</summary>
        public Media? getContent() => Content;

        /// <summary>Java ZK <c>getWidth()</c>.</summary>
        public string? getWidth() => Width;

        /// <summary>Java ZK <c>setWidth(String)</c>.</summary>
        public void setWidth(string? width) => Width = width;

        /// <summary>Java ZK <c>getHeight()</c>.</summary>
        public string? getHeight() => Height;

        /// <summary>Java ZK <c>setHeight(String)</c>.</summary>
        public void setHeight(string? height) => Height = height;

        /// <summary>Java ZK <c>isVisible()</c>.</summary>
        public bool isVisible() => Visible;

        /// <summary>Java ZK <c>setVisible(boolean)</c>.</summary>
        public void setVisible(bool visible) => Visible = visible;

        /// <summary>Java ZK <c>invalidate()</c>: ZK re-renders the frame; the port counts the request.</summary>
        public void invalidate() => InvalidateCount++;
    }

    /// <summary>
    /// Stand-in for <c>org.zkoss.zul.Div</c>: a container for the tool bar and the description text box in the north
    /// panel.
    /// </summary>
    private sealed class Div
    {
        /// <summary>The children (Java ZK <c>getChildren()</c>).</summary>
        public List<object?> Children { get; } = [];

        /// <summary>Java ZK <c>appendChild(Component)</c>.</summary>
        public void appendChild(object? child)
        {
            if (child is not null)
            {
                Children.Add(child);
            }
        }

        /// <summary>Java ZK <c>getChildren()</c>.</summary>
        public List<object?> getChildren() => Children;
    }

    /// <summary>
    /// Stand-in for <c>org.zkoss.zul.Timer</c>: the only use in Java is <c>e.getTarget() instanceof Timer</c>, which
    /// triggers <c>displayData(displayIndex, true)</c>; a web layer can create one and pass it (directly or as a
    /// <see cref="ZkEvent"/> target) to <see cref="onEvent"/>.
    /// </summary>
    public sealed class Timer
    {
        /// <summary>The component id (Java ZK <c>getId()</c>/<c>setId(String)</c>).</summary>
        public string? Id { get; set; }

        /// <summary>The delay in milliseconds (Java ZK <c>getDelay()</c>/<c>setDelay(int)</c>).</summary>
        public int Delay { get; private set; }

        /// <summary>Whether the timer repeats (Java ZK <c>isRepeats()</c>/<c>setRepeats(boolean)</c>; ZK default true).</summary>
        public bool Repeats { get; private set; } = true;

        /// <summary>Whether the timer is running (Java ZK <c>isRunning()</c>).</summary>
        public bool Running { get; private set; }

        /// <summary>The component uuid (Java ZK <c>getUuid()</c>).</summary>
        public string Uuid { get; } = Guid.NewGuid().ToString("N");

        /// <summary>Java ZK <c>getId()</c>.</summary>
        public string? getId() => Id;

        /// <summary>Java ZK <c>setId(String)</c>.</summary>
        public void setId(string? id) => Id = id;

        /// <summary>Java ZK <c>getUuid()</c>.</summary>
        public string getUuid() => Uuid;

        /// <summary>Java ZK <c>getDelay()</c>.</summary>
        public int getDelay() => Delay;

        /// <summary>Java ZK <c>setDelay(int)</c>.</summary>
        public void setDelay(int delay) => Delay = delay;

        /// <summary>Java ZK <c>isRepeats()</c>.</summary>
        public bool isRepeats() => Repeats;

        /// <summary>Java ZK <c>setRepeats(boolean)</c>.</summary>
        public void setRepeats(bool repeats) => Repeats = repeats;

        /// <summary>Java ZK <c>start()</c>: marks the stand-in running.</summary>
        public void start() => Running = true;

        /// <summary>Java ZK <c>stop()</c>: marks the stand-in stopped.</summary>
        public void stop() => Running = false;

        /// <summary>Java ZK <c>isRunning()</c>.</summary>
        public bool isRunning() => Running;
    }

    /// <summary>
    /// Stand-in for <c>org.zkoss.util.media.Media</c> (and the base of <see cref="AMedia"/>): name, format, content type
    /// and either in-memory bytes or a stream.
    /// </summary>
    public class Media
    {
        private readonly bool inMemoryFlag;
        private readonly byte[]? data;
        private readonly Stream? stream;

        /// <summary>Creates an in-memory media (Java <c>AMedia(name, format, contentType, byte[])</c> / byte media).</summary>
        /// <param name="name">the name.</param>
        /// <param name="format">the format (may be null).</param>
        /// <param name="contentType">the content type.</param>
        /// <param name="data">the bytes.</param>
        public Media(string? name, string? format, string? contentType, byte[]? data)
        {
            Name = name;
            Format = format;
            ContentType = contentType;
            this.data = data;
            inMemoryFlag = true;
        }

        /// <summary>Creates a stream-backed media (Java non-in-memory <c>Media</c>; <c>inMemory()</c> is false).</summary>
        /// <param name="name">the name.</param>
        /// <param name="contentType">the content type.</param>
        /// <param name="stream">the data stream.</param>
        public Media(string? name, string? contentType, Stream stream)
        {
            Name = name;
            Format = null;
            ContentType = contentType;
            this.stream = stream;
            inMemoryFlag = false;
        }

        /// <summary>The media name (Java <c>getName()</c>).</summary>
        public string? Name { get; }

        /// <summary>The format (Java <c>getFormat()</c>).</summary>
        public string? Format { get; }

        /// <summary>The content type (Java <c>getContentType()</c>).</summary>
        public string? ContentType { get; }

        /// <summary>Java <c>getName()</c>.</summary>
        public string? getName() => Name;

        /// <summary>Java <c>getFormat()</c>.</summary>
        public string? getFormat() => Format;

        /// <summary>Java <c>getContentType()</c>.</summary>
        public string? getContentType() => ContentType;

        /// <summary>Java <c>inMemory()</c>.</summary>
        public bool inMemory() => inMemoryFlag;

        /// <summary>Java <c>isInMemory()</c> (AMedia spelling).</summary>
        public bool isInMemory() => inMemoryFlag;

        /// <summary>Java <c>getByteData()</c>: the in-memory bytes (null for a stream-backed media).</summary>
        public byte[]? getByteData() => data;

        /// <summary>Java <c>getStreamData()</c>: a stream over the in-memory bytes, or the original stream.</summary>
        public Stream? getStreamData() => inMemoryFlag
            ? new MemoryStream(data ?? Array.Empty<byte>(), writable: false)
            : stream;

        /// <summary>Java <c>getStringData()</c>: the bytes decoded as UTF-8 (null when there are none).</summary>
        public string? getStringData() => data is null ? null : Encoding.UTF8.GetString(data);

        /// <summary>Java <c>isBinary()</c>.</summary>
        public bool isBinary() => data != null || stream != null;

        /// <inheritdoc />
        public override string ToString() => Name ?? string.Empty;
    }

    /// <summary>Stand-in for <c>org.zkoss.util.media.AMedia</c>: in-memory media (name, format, content type, bytes)</summary>
    public sealed class AMedia : Media
    {
        /// <summary>Creates the in-memory media (Java <c>AMedia(String name, String format, String contentType, byte[] data)</c>).</summary>
        /// <param name="name">the name.</param>
        /// <param name="format">the format (may be null).</param>
        /// <param name="contentType">the content type.</param>
        /// <param name="data">the bytes.</param>
        public AMedia(string? name, string? format, string? contentType, byte[]? data)
            : base(name, format, contentType, data)
        {
        }
    }
}
