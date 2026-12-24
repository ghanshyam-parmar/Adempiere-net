using System.Diagnostics;
using System.Text;
using Compiere.Util;

namespace Adempiere.Server.Webui.Util;

/// <summary>
/// Port of <c>org.adempiere.webui.util.OSTask</c> (209 J): runs an OS command and captures its stdout/stderr.
/// </summary>
/// <remarks>
/// Java extends <c>java.lang.Thread</c> (run() starts <c>Runtime.exec(cmd)</c>, two reader threads append the output to StringBuffers,
/// then it polls exitValue). .NET's Thread has no interrupting readers, so the port keeps the same state (m_cmd, m_child, m_out,
/// m_err, m_outStream/m_errStream/m_inStream) and API (Run / Start / GetOut / GetErr / GetInStream), with:
/// <list type="bullet">
/// <item><description>Run() starts <see cref="Process"/> via <c>cmd /c</c> on Windows (the Java string command), then two reader threads
/// read the streams character by character like the Java outReader/errReader;</description></item>
/// <item><description><see cref="Interrupt"/> sets an interrupted flag (Java <c>isInterrupted()</c> via <c>Thread.interrupt()</c>) and
/// CheckInterrupted kills the child and closes the streams like Java's checkInterrupted;</description></item>
/// <item><description>StringBuffer -&gt; the thread-safe <see cref="StringBuilder"/> (all appends lock on it, the caller reads GetOut().ToString()).</description></item>
/// </list>
/// </remarks>
public class OSTask
{
    private readonly string m_cmd;
    private System.Diagnostics.Process? m_child;
    private readonly StringBuilder m_out = new();
    private readonly StringBuilder m_err = new();
    private Stream? m_outStream;
    private Stream? m_errStream;
    private Stream? m_inStream;
    private Thread? m_thread;
    private volatile bool m_interrupted;

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(OSTask));

    /// <summary>Creates the task for a command (Java <c>OSTask(String cmd)</c>).</summary>
    public OSTask(string cmd)
    {
        m_cmd = cmd;
    }

    /// <summary>Starts the task on a background thread (Java <c>Thread.start()</c>).</summary>
    public void Start()
    {
        if (m_thread is not null)
        {
            return;
        }

        m_thread = new Thread(Run) { IsBackground = true, Name = "OSTask" };
        m_thread.Start();
    }

    /// <summary>Runs the command (Java <c>run()</c>).</summary>
    public void Run()
    {
        Log.Info(m_cmd);
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                CreateNoWindow = true,
            };
            if (OperatingSystem.IsWindows())
            {
                startInfo.Arguments = "/c " + m_cmd;
            }
            else
            {
                startInfo.Arguments = "-c \"" + m_cmd.Replace("\"", "\\\"") + "\"";
            }

            m_child = System.Diagnostics.Process.Start(startInfo);
            if (m_child is null)
            {
                return;
            }

            m_outStream = m_child.StandardOutput.BaseStream;
            m_errStream = m_child.StandardError.BaseStream;
            m_inStream = m_child.StandardInput.BaseStream;

            if (CheckInterrupted())
            {
                return;
            }

            var outReader = new Thread(() => ReadStream(m_outStream, m_out, "outReader")) { IsBackground = true };
            var errReader = new Thread(() => ReadStream(m_errStream, m_err, "errReader")) { IsBackground = true };
            outReader.Start();
            errReader.Start();

            while (true)
            {
                Thread.Sleep(500);
                if (CheckInterrupted())
                {
                    return;
                }

                try
                {
                    if (m_child.HasExited)
                    {
                        break;
                    }
                }
                catch (Exception exception)
                {
                    Log.Log(Compiere.Util.LogLevel.Info, "(ie) - " + exception.Message, exception);
                }
            }
        }
        catch (Exception exception)
        {
            Log.Log(Compiere.Util.LogLevel.Severe, "(ioe)", exception);
            m_err.Append(exception.Message);
        }
    }

    private static void ReadStream(Stream? stream, StringBuilder buffer, string name)
    {
        Log.Fine(name);
        try
        {
            if (stream is null)
            {
                return;
            }

            int c;
            while ((c = stream.ReadByte()) != -1)
            {
                buffer.Append((char)c);
            }

            stream.Dispose();
        }
        catch (Exception exception)
        {
            Log.Log(Compiere.Util.LogLevel.Severe, name, exception);
        }

        Log.Fine(name + " - done");
    }

    /// <summary>Interrupts the task (Java <c>Thread.interrupt()</c>).</summary>
    public void Interrupt()
    {
        m_interrupted = true;
        CheckInterrupted();
    }

    private bool CheckInterrupted()
    {
        if (!m_interrupted)
        {
            return false;
        }

        Log.Config("interrupted");
        if (m_child is not null)
        {
            try
            {
                m_child.Kill();
            }
            catch (Exception)
            {
                //	ignore - process already gone.
            }
        }

        m_child = null;
        m_inStream?.Dispose();
        m_inStream = null;
        m_outStream?.Dispose();
        m_outStream = null;
        m_errStream?.Dispose();
        m_errStream = null;
        return true;
    }

    /// <summary>Standard output captured so far (Java <c>getOut()</c>).</summary>
    public StringBuilder GetOut() => m_out;

    /// <summary>Standard error captured so far (Java <c>getErr()</c>).</summary>
    public StringBuilder GetErr() => m_err;

    /// <summary>Standard input stream (Java <c>getInStream()</c>).</summary>
    public Stream? GetInStream() => m_inStream;
}

