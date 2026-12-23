using Compiere.Model;
using Compiere.Swing;
using Compiere.Util;
using Task = Compiere.Util.Task;

namespace Compiere.Apps;

/// <summary>
/// Window of an application task: runs <see cref="MTask.Execute"/> on a background thread and shows its output in a text
/// area with a confirm panel. Port of <c>org.compiere.apps.ATask</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>JTextArea</c> → a read-only <see cref="TextBox"/> (WinForms <c>TextBox</c> with
/// <see cref="TextBoxBase.Multiline"/>); <c>JScrollPane</c> → a <see cref="Panel"/> host, <c>setPreferredSize</c> →
/// <see cref="Control.Size"/>.</item>
/// <item><c>Adempiere.getImage16()</c> (an <c>Image</c>) → <see cref="Compiere.Adempiere.GetImage16"/> returns the logo PNG
/// bytes in the port, converted to an <see cref="Icon"/> the same way the ported windows do.</item>
/// <item><c>AdempierePLAF.getFieldBackground_Inactive()</c> → <see cref="global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive"/>.</item>
/// <item><c>task.isServerProcess()</c> → the generated <see cref="MTask"/> string column compared to <c>"Y"</c> (what Java's
/// <c>"Y".equals(...)</c> does); <c>task.execute()</c> → <see cref="MTask.Execute"/>.</item>
/// <item><c>ConfirmPanel.addActionListener(this)</c> → <see cref="ConfirmPanel.AddActionListener"/> with the same
/// handler; <c>getOKButton()/getCancelButton().setEnabled</c> → <see cref="Control.Enabled"/>.</item>
/// <item><c>Thread</c>/<c>Runnable</c> in <c>start</c> → <see cref="Thread"/> with a lambda of the same body
/// (<c>new ATask(title, task)</c>), started immediately.</item>
/// <item><c>m_task</c> is declared and never assigned in Java either (the field stays <see langword="null"/>), so the
/// interrupt in <see cref="ActionPerformed"/> never fires — the port keeps the field and the same behaviour, and documents
/// it instead of removing the branch.</item>
/// </list>
/// <para>All Java members are ported: <see cref="SerialVersionUid"/>, <c>start</c>, the constructor, <c>m_task</c>,
/// <c>confirmPanel</c>, <c>infoScrollPane</c>, <c>info</c>, <c>jbInit</c> and <c>actionPerformed</c>.</para>
/// </remarks>
public class ATask : CFrame
{
    /// <summary>Serial version UID (Java <c>serialVersionUID</c>).</summary>
    public new const long SerialVersionUid = -8998998120736876682L;

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(ATask));

    /// <summary>The task (Java <c>m_task</c>; never assigned, as in Java — the class remark keeps that gap).</summary>
    private Task? m_task = null;

    private readonly ConfirmPanel m_confirmPanel = new(true);
    private readonly Panel m_infoScrollPane = new();
    private readonly TextBox m_info = new();

    /// <summary>Starts an application task on its own thread (Java static <c>start</c>).</summary>
    /// <param name="title">the window title.</param>
    /// <param name="task">the task model.</param>
    public static void Start(string? title, MTask task)
    {
        var thread = new Thread(() =>
        {
            var aTask = new ATask(title, task);
            _ = aTask;
        });
        thread.Start();
    }

    /// <summary>Creates and runs the task window (Java <c>ATask(String, MTask)</c>).</summary>
    /// <param name="title">the window title.</param>
    /// <param name="task">the task model.</param>
    public ATask(string? title, MTask task)
        : base(title)
    {
        var imageBytes = global::Compiere.Adempiere.GetImage16();
        if (imageBytes is not null)
        {
            using var stream = new MemoryStream(imageBytes);
            using var bitmap = new Bitmap(stream);
            using var handle = Icon.FromHandle(bitmap.GetHicon());
            Icon = (Icon)handle.Clone();
        }

        try
        {
            InitComponents();
            AEnv.ShowCenterScreen(this);

            m_info.Text = task.IsServerProcess == "Y" ? "Executing on Server ..." : "Executing locally ...";
            var result = task.Execute();
            m_info.Text = result;
            m_confirmPanel.GetCancelButton().Enabled = false;
            m_confirmPanel.GetOKButton().Enabled = true;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, task.ToString() ?? string.Empty, e);
        }
    }

    /// <summary>Builds the window (Java <c>jbInit</c>).</summary>
    private void InitComponents()
    {
        m_info.Multiline = true;
        m_info.ReadOnly = true;
        m_info.ScrollBars = ScrollBars.Both;
        m_info.BackColor = global::Adempiere.Plaf.AdempierePLAF.GetFieldBackground_Inactive();
        m_info.Dock = DockStyle.Fill;

        m_infoScrollPane.Dock = DockStyle.Fill;
        m_infoScrollPane.Size = new Size(500, 300);
        m_infoScrollPane.Controls.Add(m_info);
        Controls.Add(m_infoScrollPane);

        m_confirmPanel.Dock = DockStyle.Bottom;
        Controls.Add(m_confirmPanel);

        m_confirmPanel.AddActionListener(ActionPerformed);
        m_confirmPanel.GetOKButton().Enabled = false;
    }

    /// <summary>Interrupts the task and closes the window (Java <c>actionPerformed</c>).</summary>
    /// <param name="actionCommand">the action command.</param>
    /// <param name="source">the control that raised it.</param>
    public void ActionPerformed(string actionCommand, Control? source)
    {
        _ = actionCommand;
        _ = source;
        if (m_task is not null && m_task.IsAlive())
        {
            m_task.Interrupt();
        }

        Dispose();
    }
}
