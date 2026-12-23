using Compiere.Apps;
using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;

namespace Compiere.Grid.Ed;

/// <summary>
/// Image dialog: shows the image stored in an <see cref="MImage"/> and lets the user replace it from a file, saving it back
/// to the model on OK. Port of <c>org.compiere.grid.ed.VImageDialog</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JFileChooser</c> → <see cref="OpenFileDialog"/>; the Java byte-by-byte copy
/// (<c>FileInputStream</c> + <c>ByteArrayOutputStream</c>) → <see cref="File.ReadAllBytes(string)"/>.</item>
/// <item><c>ImageIcon(byte[], String)</c> → a <see cref="Bitmap"/> over a <see cref="MemoryStream"/>. Java reaches the
/// model through <c>MImage.getIcon()</c>/<c>MImage.getImage()</c>; the ported <see cref="MImage"/> exposes the bytes
/// (<see cref="MImage.GetData"/>) but no icon accessor, so the dialog decodes the image itself — a documented local
/// substitution rather than a change to the model class.</item>
/// <item>The <c>ComponentListener.componentResized</c> scaling logic is kept as-is, including Java's own quirk of reading
/// the image <i>width</i> into both <c>imageheight</c> and <c>imagewidth</c>; only the API changes
/// (<see cref="Image.GetThumbnailImage"/> and the label's <see cref="Control.Resize"/> event).</item>
/// <item><c>pack()</c> → <see cref="Form.PerformLayout"/>/<see cref="Form.AutoSize"/>; the wait cursor →
/// <see cref="Cursors.WaitCursor"/>; <c>AEnv.positionCenterWindow</c> → the ported
/// <see cref="AEnv.PositionCenterScreen"/>.</item>
/// </list>
/// </remarks>
public class VImageDialog : CDialog
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -2630060904081520523L;

    /// <summary>The image model (Java <c>m_mImage</c>).</summary>
    private MImage? m_mImage;

    private static readonly CLogger log = CLogger.GetCLogger(typeof(VImageDialog));

    private readonly CPanel mainPanel = new();
    private readonly CPanel parameterPanel = new();
    private readonly CLabel fileLabel = new();
    private readonly CButton fileButton = new();
    private readonly CLabel imageLabel = new();
    private readonly ConfirmPanel confirmPanel = new(true);

    /// <summary>Creates the dialog (Java <c>VImageDialog(Frame, MImage)</c>).</summary>
    /// <param name="owner">the owner form.</param>
    /// <param name="mImage">the image model, or <see langword="null"/> for a new one.</param>
    public VImageDialog(Form? owner, MImage? mImage)
        : base(owner, Msg.Translate(Env.GetCtx(), "AD_Image_ID"), true)
    {
        log.Info("MImage=" + mImage);
        m_mImage = mImage;
        try
        {
            JbInit();
        }
        catch (Exception exception)
        {
            log.Severe(exception.ToString());
        }

        //	Load data.
        m_mImage ??= MImage.Get(Env.GetCtx(), 0);
        fileButton.Text = m_mImage.Name ?? string.Empty;
        SetImageLabelIcon(m_mImage);

        //	Scale the image with the label (Java's ComponentListener).
        imageLabel.Resize += (_, _) => ScaleImage(imageLabel);

        AEnv.PositionCenterScreen(this);
    }

    /// <summary>Static layout (Java <c>jbInit</c>).</summary>
    private void JbInit()
    {
        //	Top: file label and the button that opens the file chooser.
        fileLabel.Text = Msg.GetMsg(Env.GetCtx(), "SelectFile");
        fileButton.Text = "-";
        fileButton.Click += (_, _) => CmdFile();

        var north = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            Dock = DockStyle.Top,
            BackColor = Color.Transparent,
        };
        north.Controls.Add(fileLabel);
        north.Controls.Add(fileButton);

        //	Center: the image, white with a raised bevel (Java's BorderFactory.createRaisedBevelBorder()).
        imageLabel.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Normal();
        imageLabel.TextAlign = ContentAlignment.MiddleCenter;
        imageLabel.SetBorder(BorderFactory.CreateRaisedBevelBorder());
        imageLabel.Dock = DockStyle.Fill;

        //	Bottom: the confirm panel.
        confirmPanel.Dock = DockStyle.Bottom;
        confirmPanel.AddActionListener(OnConfirmAction);
        confirmPanel.WireButton(confirmPanel.GetOKButton(), ConfirmPanel.A_OK);
        confirmPanel.WireButton(confirmPanel.GetCancelButton(), ConfirmPanel.A_CANCEL);

        _ = parameterPanel;
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Controls.Add(imageLabel);
        mainPanel.Controls.Add(north);
        mainPanel.Controls.Add(confirmPanel);

        Controls.Add(mainPanel);
        ClientSize = new Size(400, 400);
    }

    /// <summary>Handles the confirm-panel action commands (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the source control.</param>
    private void OnConfirmAction(string actionCommand, Control? source)
    {
        _ = source;
        if (actionCommand.Equals(ConfirmPanel.A_OK, StringComparison.Ordinal))
        {
            Cursor = Cursors.WaitCursor;
            if (m_mImage is not null && m_mImage.Save())
            {
                Dispose();
            }
            else
            {
                Cursor = Cursors.Default;
            }
        }
        else if (actionCommand.Equals(ConfirmPanel.A_CANCEL, StringComparison.Ordinal))
        {
            m_mImage = null;	//	reset
            Dispose();
        }
    }

    /// <summary>Loads a file and displays it (Java <c>cmd_file</c>).</summary>
    private void CmdFile()
    {
        using var chooser = new OpenFileDialog
        {
            Multiselect = false,
            CheckFileExists = true,
            Title = Msg.GetMsg(Env.GetCtx(), "SelectFile"),
        };

        if (chooser.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var imageFile = new FileInfo(chooser.FileName);
        if (!imageFile.Exists || Directory.Exists(imageFile.FullName))
        {
            return;
        }

        var fileName = imageFile.FullName;
        byte[]? data;

        //	See if we can load and display it.
        try
        {
            data = File.ReadAllBytes(fileName);
            imageLabel.Image = new Bitmap(new MemoryStream(data));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                              or ArgumentException or OutOfMemoryException)
        {
            log.Warning("load image: " + exception.Message);
            return;
        }

        //	OK.
        fileButton.Text = imageFile.FullName;
        PerformLayout();

        //	Save info.
        if (m_mImage is not null)
        {
            m_mImage.Name = fileName;
            m_mImage.SetImageURL(fileName);
            m_mImage.SetBinaryData(data);
        }
    }

    /// <summary>Sets the label icon from the model's bytes (Java <c>imageLabel.setIcon(m_mImage.getIcon())</c>).</summary>
    /// <param name="image">the model.</param>
    private void SetImageLabelIcon(MImage image)
    {
        var data = image.GetData();
        if (data is null || data.Length == 0)
        {
            return;
        }

        try
        {
            imageLabel.Image = new Bitmap(new MemoryStream(data));
        }
        catch (Exception exception) when (exception is ArgumentException or OutOfMemoryException)
        {
            log.Warning("decode image: " + exception.Message);
        }
    }

    /// <summary>
    /// Scales the label image to the label when the label is resized (Java <c>componentResized</c>). Java's own quirk of
    /// reading the image width into both <c>imageheight</c> and <c>imagewidth</c> is reproduced unchanged.
    /// </summary>
    /// <param name="label">the label.</param>
    private void ScaleImage(Label label)
    {
        var image = m_mImage?.GetData();
        if (image is null || image.Length == 0)
        {
            return;
        }

        var current = label.Image;
        if (current is null)
        {
            return;
        }

        var imageheight = current.Width;
        var imagewidth = current.Width;
        var labelheight = label.Height;
        var labelwidth = label.Width;

        if (labelheight == 0 || imageheight == 0)
        {
            return;
        }

        //	Check which dimension has to be scaled; never upscale.
        if ((double)labelwidth / labelheight < (double)imagewidth / imageheight)
        {
            if (imagewidth > labelwidth)
            {
                label.Image = current.GetThumbnailImage(label.Width, Math.Max(1, current.Height * label.Width / imagewidth),
                    () => false, IntPtr.Zero);
            }
        }
        else if (imageheight > labelheight)
        {
            label.Image = current.GetThumbnailImage(Math.Max(1, current.Width * label.Height / imageheight), label.Height,
                () => false, IntPtr.Zero);
        }
    }

    /// <summary>The image ID (Java <c>getAD_Image_ID</c>).</summary>
    /// <returns>the ID, or 0.</returns>
    public int GetAD_Image_ID() => m_mImage?.AD_Image_ID ?? 0;
}
