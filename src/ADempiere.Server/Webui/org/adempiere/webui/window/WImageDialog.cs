using Compiere.Model;
using Compiere.Util;
using org.adempiere.webui.apps;
using org.zkoss.image;
using org.zkoss.zk.ui.@event;
using Component = org.adempiere.webui.component;
using ZkEvent = org.adempiere.webui.@event.ZkEvent;

namespace org.adempiere.webui.window;

/// <summary>
/// Port of <c>org.adempiere.webui.window.WImageDialog</c> (Java 253 lines): the image dialog (450x550, sizable). The
/// constructor sets the title (translated AD_Image_ID), logs the MImage, runs <see cref="init"/> (border layout with
/// the SelectFile label + "-" file button + separator in the north, the image in the centre, the ConfirmPanel
/// (OK/Cancel/Reset — Java new ConfirmPanel(true,false,true,false,false,false)) in the south; file button click and
/// confirm-panel clicks registered), loads the MImage data into the image content as an AImage (with the MImage name)
/// or creates a new empty MImage (MImage.Get(ctx, 0)), labels the file button with the image name and shows the dialog
/// centred via AEnv.showCenterScreen. onEvent dispatches: file button -> cmd_file (Fileupload.get() media -> AImage
/// content, name/URL/binary data set on the image, label + invalidate); OK saves the image when there is content, or
/// deletes the stored image and clears the model when the content was removed, then detaches; Cancel sets cancel and
/// detaches; Reset clears the image content. cmd_file fills the MImage name, image URL and binary data from the loaded
/// media. getAD_Image_ID returns the model's id (0 when none); isCancel reports a user cancel.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>Fileupload.get()</c>/<c>org.zkoss.util.media.Media</c> have no browser counterpart in the port; the nested
/// <see cref="Fileupload"/> stand-in returns the media set in <see cref="Fileupload.Pending"/> (cleared on read) and
/// the nested <see cref="Media"/> stand-in carries the file name and bytes, as in the sibling WFileImport port.</item>
/// <item><c>org.zkoss.image.AImage</c> is the port stand-in <see cref="AImage"/> (name + bytes; the stream constructor
/// reads the stream); the ZK client image rendering is not ported.</item>
/// <item><c>mainLayout.setParent(this)</c> only records the parent on the stand-in Borderlayout, so the port also
/// appends it to the window's children; <c>detach()</c> sets the Window's detached flag (Java removes it from the
/// browser page).</item>
/// <item><c>MImage.get(ctx, 0)</c> → <see cref="MImage.Get(IDictionary{string, object?}, int)"/>;
/// <c>m_mImage.getName()</c> is the X_AD_Image <see cref="MImage.Name"/> property; <c>saveEx()</c> is
/// <see cref="PO.SaveEx()"/>; <c>deleteEx(true)</c> is <see cref="PO.DeleteEx(bool, string?)"/> with force true and
/// no transaction name; <c>getData()/setBinaryData/setImageURL</c> are <see cref="MImage.GetData"/>/
/// <see cref="MImage.SetBinaryData"/>/<see cref="MImage.SetImageURL"/>.</item>
/// <item><c>log.log(Level.SEVERE/WARNING, ...)</c> → <see cref="CLogger.Severe(string)"/>/
/// <see cref="CLogger.Warning(string)"/>.</item>
/// <item><c>e.getTarget().getId().equals(...)</c>: the target is read from the ported ZK <see cref="Event"/> or
/// <see cref="ZkEvent"/> (or the target itself); the confirm-panel buttons carry their Java ids (Ok/Cancel/Reset).</item>
/// </list>
/// </remarks>
public class WImageDialog : Component.Window
{
    /// <summary>The image model (Java <c>m_mImage</c>).</summary>
    private MImage? m_mImage;

    /// <summary>Logger (Java static logger).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(WImageDialog));

    private readonly Component.Borderlayout mainLayout = new();
    private readonly Component.Panel parameterPanel = new();
    private readonly Component.Label fileLabel = new();
    private readonly Component.Button fileButton = new();
    private readonly Component.Image image = new();
    private readonly Component.ConfirmPanel confirmPanel = new(true, false, true, false, false, false);
    private bool cancel;

    /// <summary>Java ctor <c>WImageDialog(MImage mImage)</c>.</summary>
    public WImageDialog(MImage? mImage)
    {
        setTitle(Msg.Translate(Env.GetCtx(), "AD_Image_ID"));
        log.Info("MImage=" + mImage);
        m_mImage = mImage;
        try
        {
            init();
        }
        catch (Exception ex)
        {
            log.Severe(" - " + ex.Message);
        }

        //	load data
        if (m_mImage == null)
        {
            m_mImage = MImage.Get(Env.GetCtx(), 0);
        }
        else
        {
            try
            {
                var aImage = new AImage(m_mImage.Name, m_mImage.GetData());
                image.setContent(aImage);
            }
            catch (Exception e)
            {
                log.Warning("load image - " + e.Message);
            }
        }

        fileButton.setLabel(m_mImage.Name);
        AEnv.showCenterScreen(this);
    }

    /// <summary>Java <c>init()</c>: the dialog size, the border layout with the file row, image and confirm panel and
    /// the event listener registrations.</summary>
    private void init()
    {
        setWidth("450px");
        setHeight("550px");
        setSizable(true);

        mainLayout.setParent(this);
        appendChild(mainLayout);
        mainLayout.setWidth("100%");
        mainLayout.setHeight("100%");
        mainLayout.setStyle("background-color: transparent");

        fileLabel.setValue(Msg.GetMsg(Env.GetCtx(), "SelectFile"));
        fileButton.setLabel("-");

        var north = new Component.North();
        north.setParent(mainLayout);
        north.setStyle("background-color: transparent");
        north.appendChild(parameterPanel);

        parameterPanel.appendChild(fileLabel);
        parameterPanel.appendChild(new Component.Separator());
        parameterPanel.appendChild(fileButton);

        var center = new Component.Center();
        center.setFlex(true);
        center.setParent(mainLayout);
        center.appendChild(image);
        center.setStyle("background-color: transparent");

        var south = new Component.South();
        south.setStyle("background-color: transparent; border: none;");
        south.setParent(mainLayout);
        south.appendChild(confirmPanel);

        //
        fileButton.addEventListener(Events.ON_CLICK, this);
        confirmPanel.addActionListener(Events.ON_CLICK, this);
    }

    /// <summary>Java <c>onEvent(Event e)</c>: file button -> cmd_file; OK (save/delete + detach), Cancel (set cancel +
    /// detach), Reset (clear image content) for the confirm-panel buttons.</summary>
    public void onEvent(object? e)
    {
        object? target = e switch
        {
            Event zkEvent => zkEvent.getTarget(),
            ZkEvent adempiereEvent => adempiereEvent.getTarget(),
            _ => e,
        };

        if (ReferenceEquals(target, fileButton))
        {
            cmd_file();
            return;
        }

        string? targetId = target switch
        {
            Component.Button button => button.getId(),
            Component.HtmlBasedComponent component => component.getId(),
            string id => id,
            _ => null,
        };

        if (Component.ConfirmPanel.A_OK.Equals(targetId))
        {
            if (image.getContent() != null)
            {
                m_mImage?.SaveEx();
            }
            else if (m_mImage != null && m_mImage.AD_Image_ID > 0)
            {
                m_mImage.DeleteEx(true, null);
                m_mImage = null;
            }

            detach();
        }
        else if (Component.ConfirmPanel.A_CANCEL.Equals(targetId))
        {
            cancel = true;
            detach();
        }
        else if (Component.ConfirmPanel.A_RESET.Equals(targetId))
        {
            AImage? img = null;
            image.setContent(img);
        }
    }

    /// <summary>Java <c>isCancel()</c>: true when the dialog was cancelled by the user.</summary>
    public bool isCancel() => cancel;

    /// <summary>Java <c>cmd_file()</c>: shows the file dialog (the stand-in media), loads the image into the image
    /// content, and sets the file name/URL/binary data on the image model.</summary>
    private void cmd_file()
    {
        //	Show File Open Dialog
        Media? imageFile;
        try
        {
            imageFile = Fileupload.get();
            if (imageFile == null)
            {
                return;
            }
        }
        catch (Exception e)
        {
            log.Warning(e.Message);
            return;
        }

        string fileName = imageFile.getName();

        //	See if we can load & display it
        try
        {
            using var isData = imageFile.getStreamData();
            var aImage = new AImage(fileName, isData);
            image.setContent(aImage);
        }
        catch (Exception e)
        {
            log.Warning("load image - " + e.Message);
            return;
        }

        //	OK
        fileButton.setLabel(imageFile.getName());
        invalidate();

        //	Save info
        if (m_mImage == null)
        {
            m_mImage = MImage.Get(Env.GetCtx(), 0);
        }

        m_mImage.Name = fileName;
        m_mImage.SetImageURL(fileName);
        if (image.getContent() is AImage content)
        {
            m_mImage.SetBinaryData(content.getByteData());
        }
        else
        {
            m_mImage.SetBinaryData(null);
        }
    }

    /// <summary>Java <c>getAD_Image_ID()</c>: the model's id, or 0.</summary>
    public int getAD_Image_ID()
    {
        if (m_mImage != null)
        {
            return m_mImage.AD_Image_ID;
        }

        return 0;
    }

    /// <summary>Stand-in for <c>org.zkoss.util.media.Media</c>: the uploaded file's name and content bytes.</summary>
    public sealed class Media
    {
        private readonly byte[]? bytes;

        /// <summary>Binary media from bytes.</summary>
        public Media(string? name, byte[] content)
        {
            Name = name ?? string.Empty;
            bytes = content;
        }

        /// <summary>The file name (Java <c>getName()</c>).</summary>
        public string Name { get; }

        /// <summary>Java <c>getName()</c>.</summary>
        public string getName() => Name;

        /// <summary>Java <c>getStreamData()</c>: the binary content as a stream.</summary>
        public Stream getStreamData() => new MemoryStream(bytes ?? [], writable: false);
    }

    /// <summary>Stand-in for the ZK <c>Fileupload</c> dialog: returns the media supplied through
    /// <see cref="Pending"/> (the browser upload dialog is not available in the port).</summary>
    public static class Fileupload
    {
        /// <summary>The pending media the next <see cref="get"/> call returns (port-only substitute for the upload
        /// dialog); cleared by <see cref="get"/>.</summary>
        public static Media? Pending { get; set; }

        /// <summary>Java <c>Fileupload.get()</c>: the pending media, consumed.</summary>
        public static Media? get()
        {
            var media = Pending;
            Pending = null;
            return media;
        }
    }
}
