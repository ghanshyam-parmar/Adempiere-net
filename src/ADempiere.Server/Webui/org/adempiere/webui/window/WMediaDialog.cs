using Compiere.Util;
using org.adempiere.webui.component;
using Component = org.adempiere.webui.component;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WMediaDialog</c> (Java 375 lines): the media dialog. It previews binary or text
/// content (an iframe), offers Load (import a file), Delete (clear the data), Save (download the content) and
/// OK/Cancel, and exposes whether the data changed or the dialog was cancelled.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item>ZK's <c>Iframe</c>/<c>AMedia</c>/<c>Media</c> are private nested stand-ins: the iframe keeps its content and
/// visibility; <see cref="AMedia"/> keeps the media name, content type and bytes/text.</item>
/// <item><c>org.zkoss.util.media.AMedia</c> constructors for <c>Blob</c>/<c>Clob</c>: the ported data is
/// <see cref="byte"/>[] for binary content, <see cref="string"/> for character content (or any other object via its
/// <c>toString()</c>); the Clob's first-100-characters <c>&lt;html&gt;</c> probe selects <c>text/html</c> vs
/// <c>text/plain</c>.</item>
/// <item><c>Fileupload.get()</c> → the nested <see cref="Fileupload"/>/<see cref="Media"/> stand-ins (media supplied via
/// <see cref="setMedia"/>); <c>Filedownload.save(media)</c> → the request is recorded in
/// <see cref="LastDownload"/> (the download layer consumes it).</item>
/// </list>
/// </remarks>
public class WMediaDialog : Component.Window
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = -329919930778203892L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WMediaDialog));

    /// <summary>Java <c>m_data</c>.</summary>
    private object? m_data;

    /// <summary>Java <c>m_change</c>.</summary>
    private bool m_change;

    /// <summary>Java <c>preview</c>.</summary>
    private Iframe? preview = new();

    /// <summary>Java <c>bDelete</c>.</summary>
    private readonly Button bDelete = new();

    /// <summary>Java <c>bSave</c>.</summary>
    private readonly Button bSave = new();

    /// <summary>Java <c>bLoad</c>.</summary>
    private readonly Button bLoad = new();

    /// <summary>Java <c>bCancel</c>.</summary>
    private readonly Button bCancel = new();

    /// <summary>Java <c>bOk</c>.</summary>
    private readonly Button bOk = new();

    /// <summary>Java <c>previewPanel</c>.</summary>
    private readonly Panel previewPanel = new();

    /// <summary>Java <c>mainPanel</c>.</summary>
    private readonly Borderlayout mainPanel = new();

    /// <summary>Java <c>toolBar</c>.</summary>
    private readonly Hbox toolBar = new();

    /// <summary>Java <c>confirmPanel</c>.</summary>
    private readonly Hbox confirmPanel = new();

    /// <summary>Java <c>m_cancel</c>.</summary>
    private bool m_cancel;

    /// <summary>The media chosen for import (substitute for the ZK <c>Fileupload.get()</c> dialog result).</summary>
    private Media? pendingMedia;

    /// <summary>The last content handed to <c>Filedownload.save</c> (port-only, for the download layer).</summary>
    public AMedia? LastDownload { get; private set; }

    /// <summary>The media chosen for import (port-only).</summary>
    public Media? selectedMedia => pendingMedia;

    /// <summary>Sets the media to load (port-only substitute for <c>Fileupload.get()</c>).</summary>
    public void setMedia(Media? media) => pendingMedia = media;

    /// <summary>Java ctor <c>WMediaDialog(String title, Object data)</c>.</summary>
    public WMediaDialog(string? title, object? data)
    {
        Title = title;

        try
        {
            staticInit();
            m_data = data;
            displayData();
        }
        catch (Exception ex)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "", ex);
        }

        try
        {
            org.adempiere.webui.apps.AEnv.showWindow(this);
        }
        catch (Exception)
        {
            //  Java ignores the show failure.
        }
    }  //  WAttachment

    /// <summary>Java <c>staticInit()</c>: the 500x600 closable window, the North toolbar (Load/Delete/Save), the Center
    /// preview iframe panel and the South Cancel/OK confirm panel.</summary>
    private void staticInit()
    {
        setWidth("500px");
        setHeight("600px");
        setClosable(true);
        setBorder("normal");
        appendChild(mainPanel);
        mainPanel.setHeight("100%");
        mainPanel.setWidth("100%");

        var northPanel = new North();
        northPanel.setCollapsible(false);
        northPanel.setSplittable(false);

        toolBar.appendChild(bLoad);
        toolBar.appendChild(bDelete);
        toolBar.appendChild(bSave);

        mainPanel.appendChild(northPanel);
        northPanel.appendChild(toolBar);

        bSave.setEnabled(false);
        bSave.setImage("/images/Export24.png");
        bSave.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "AttachmentSave"));
        bSave.addEventListener("onClick", this);

        bLoad.setImage("/images/Import24.png");
        bLoad.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Load"));
        bLoad.addEventListener("onClick", this);

        bDelete.setImage("/images/Delete24.png");
        bDelete.setTooltiptext(Msg.GetMsg(Env.GetCtx(), "Delete"));
        bDelete.addEventListener("onClick", this);

        if (preview is not null)
        {
            previewPanel.appendChild(preview);
            preview.setHeight("100%");
            preview.setWidth("100%");
        }

        var centerPane = new Center();
        centerPane.setAutoscroll(true);
        centerPane.setFlex(true);
        mainPanel.appendChild(centerPane);
        centerPane.appendChild(previewPanel);

        var southPane = new South();
        mainPanel.appendChild(southPane);
        southPane.appendChild(confirmPanel);
        southPane.setHeight("30px");

        bCancel.setImage("/images/Cancel16.png");
        bCancel.addEventListener("onClick", this);

        bOk.setImage("/images/Ok16.png");
        bOk.addEventListener("onClick", this);

        confirmPanel.appendChild(bCancel);
        confirmPanel.appendChild(bOk);
    }  //  staticInit

    /// <summary>Java <c>dispose()</c>: drops the preview and detaches the window.</summary>
    public new void dispose()
    {
        preview = null;
        detach();
    }  //  dispose

    /// <summary>Java <c>displayData()</c>: resets the UI (preview hidden, Delete/Save disabled); with data it enables
    /// them, creates the media and shows the preview iframe.</summary>
    private void displayData()
    {
        //  Reset UI.
        preview?.setVisible(false);

        bDelete.setEnabled(false);
        bSave.setEnabled(false);

        if (m_data is not null)
        {
            bSave.setEnabled(true);
            bDelete.setEnabled(true);

            try
            {
                var media = createMedia();
                preview?.setContent(media);
                preview?.setVisible(true);
            }
            catch (Exception e)
            {
                log.Log(Compiere.Util.LogLevel.Severe, "Failed to preview content", e);
            }
        }
    }  //  displayData

    /// <summary>Java <c>createMedia()</c>: builds the media from the data (byte[] binary, string/Clob text with the
    /// html probe, anything else via toString as text/plain).</summary>
    private AMedia createMedia()
    {
        AMedia media;
        string? contentType = null;
        if (m_data is byte[] bytes)
        {
            media = new AMedia(Title, null, contentType, bytes);
        }
        else if (m_data is string || m_data is System.IO.TextReader || m_data is char[])
        {
            var data = m_data is System.IO.TextReader reader
                ? ReadReaderHead(reader, 100)
                : m_data is char[] chars
                    ? new string(chars, 0, Math.Min(100, chars.Length))
                    : ((string)m_data)[..Math.Min(100, ((string)m_data).Length)];

            if (data.ToUpperInvariant().Contains("<html>", StringComparison.Ordinal))
            {
                contentType = "text/html";
            }
            else
            {
                contentType = "text/plain";
            }

            media = new AMedia(Title, null, contentType, m_data);
        }
        else
        {
            contentType = "text/plain";
            media = new AMedia(Title, null, contentType, m_data?.ToString());
        }

        return media;
    }

    /// <summary>Reads up to <paramref name="max"/> characters from a text reader without consuming any more of it
    /// (the ported Clob head probe).</summary>
    private static string ReadReaderHead(System.IO.TextReader reader, int max)
    {
        var buffer = new char[max];
        var read = reader.Read(buffer, 0, max);
        return new string(buffer, 0, read);
    }

    /// <summary>Java <c>onEvent(Event e)</c>: OK closes, Cancel sets the cancel flag and closes, Delete clears the data,
    /// Load imports a file and Save downloads the content.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as org.adempiere.webui.@event.ZkEvent;
        var target = evt?.getTarget() ?? eventArg;

        //  Save and Close.
        if (ReferenceEquals(target, bOk))
        {
            dispose();
        }
        //  Cancel.
        else if (ReferenceEquals(target, bCancel))
        {
            m_cancel = true;
            dispose();
        }
        //  Clear data.
        else if (ReferenceEquals(target, bDelete))
        {
            m_data = null;
            m_change = true;
            displayData();
        }
        //  Load Attachment.
        else if (ReferenceEquals(target, bLoad))
        {
            loadFile();
        }
        //  Open Attachment.
        else if (ReferenceEquals(target, bSave))
        {
            save();
        }
    }  //  onEvent

    /// <summary>Java <c>loadFile()</c>: takes the selected media, marks the data changed and stores its bytes.</summary>
    private void loadFile()
    {
        log.Info("");

        Media? media;
        try
        {
            media = Fileupload.Get(this);

            if (media is null)
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        var fileName = media.getName();
        log.Config(fileName);
        //  Update.
        m_change = true;
        m_data = media.getByteData();
        displayData();
    }  //  getFileName

    /// <summary>Java <c>save()</c>: hands the media to the download layer (Java <c>Filedownload.save(media)</c>).</summary>
    private void save()
    {
        if (m_data is null)
        {
            return;
        }

        try
        {
            var media = createMedia();
            LastDownload = media;
        }
        catch (Exception e)
        {
            log.Log(Compiere.Util.LogLevel.Severe, "Failed to export content.", e);
        }
    }  //  saveAttachmentToFile

    /// <summary>Java <c>isCancel()</c>.</summary>
    public bool isCancel() => m_cancel;

    /// <summary>Java <c>isChange()</c>.</summary>
    public bool isChange() => m_change;

    /// <summary>Java <c>getData()</c>.</summary>
    public object? getData() => m_data;

    /// <summary>Stand-in for <c>org.zkoss.zul.Iframe</c>: keeps the media content and visibility.</summary>
    public sealed class Iframe : Component.HtmlBasedComponent
    {
        /// <summary>The previewed content (Java <c>getContent()</c>): usually an <see cref="AMedia"/>.</summary>
        public object? Content { get; private set; }

        /// <summary>Java ZK <c>setContent(Object content)</c>.</summary>
        public void setContent(object? content) => Content = content;

        /// <summary>Java ZK <c>getContent()</c>.</summary>
        public object? getContent() => Content;
    }

    /// <summary>Stand-in for <c>org.zkoss.util.media.Media</c>: the uploaded file name and raw bytes.</summary>
    public class Media
    {
        private readonly byte[] bytes;

        /// <summary>Java <c>Media(String name, byte[] data)</c> (the port's file choice).</summary>
        public Media(string? name, byte[] data)
        {
            Name = name ?? string.Empty;
            bytes = data;
        }

        /// <summary>The file name (Java <c>getName()</c>).</summary>
        public string Name { get; }

        /// <summary>Java <c>getName()</c>.</summary>
        public string getName() => Name;

        /// <summary>Java <c>getByteData()</c>.</summary>
        public byte[] getByteData() => bytes;
    }

    /// <summary>Stand-in for <c>org.zkoss.util.media.AMedia</c>: the preview/download medium - name, content type and
    /// either the bytes (binary) or the text (character).</summary>
    public sealed class AMedia : Media
    {
        /// <summary>Java <c>AMedia(String name, String format, String contentType, byte[] data)</c>.</summary>
        public AMedia(string? name, string? format, string? contentType, byte[] data)
            : base(name, data)
        {
            Format = format;
            ContentType = contentType;
            IsBinary = true;
        }

        /// <summary>The character-content form: Java <c>AMedia(String, String, String, Reader|String)</c>.</summary>
        public AMedia(string? name, string? format, string? contentType, object? textOrReader)
            : base(name, [])
        {
            Format = format;
            ContentType = contentType;
            IsBinary = false;
            if (textOrReader is System.IO.TextReader reader)
            {
                Text = reader.ReadToEnd();
            }
            else
            {
                Text = textOrReader?.ToString();
            }
        }

        /// <summary>Format (Java <c>getFormat()</c>).</summary>
        public string? Format { get; }

        /// <summary>Content type (Java <c>getContentType()</c>).</summary>
        public string? ContentType { get; }

        /// <summary>Whether the medium is binary (Java <c>isBinary()</c>).</summary>
        public bool IsBinary { get; }

        /// <summary>The text of a character medium (Java <c>getStringData()</c>).</summary>
        public string? Text { get; }
    }

    /// <summary>Stand-in for the ZK <c>Fileupload</c> dialog: returns the media supplied through
    /// <see cref="setMedia"/>.</summary>
    public static class Fileupload
    {
        /// <summary>Java <c>Fileupload.get()</c>.</summary>
        public static Media? Get(WMediaDialog dialog) => dialog.pendingMedia;
    }
}
