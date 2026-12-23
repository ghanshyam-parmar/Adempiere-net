using System.Diagnostics;
using System.Text;
using Compiere.Util;

namespace Compiere.Util;

/// <summary>
/// Runs an OS command and captures its output and error streams.
/// Port of <c>org.compiere.util.Task</c>.
/// </summary>
/// <remarks>
/// Java extends <c>Thread</c> and uses <c>Runtime.exec(cmd)</c>, splitting the command on whitespace. The port exposes
/// <see cref="Start"/>/<see cref="Join"/>/<see cref="Interrupt"/> instead of a thread base class, and splits the command
/// at the first space into file name and arguments (the same effect as <c>Runtime.exec</c>'s tokenisation).
/// </remarks>
public class Task
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(Task));

    private readonly string m_cmd;
    private System.Diagnostics.Process? m_child;
    private readonly StringBuilder m_out = new();
    private readonly StringBuilder m_err;
    private Thread? m_runner;
    private volatile bool m_interrupted;

    /// <summary>Creates a task for a command line.</summary>
    public Task(string cmd)
    {
        m_cmd = cmd;
        m_err = new StringBuilder();
    }

    /// <summary>Starts the command and its stream readers.</summary>
    public void Start()
    {
        m_runner = new Thread(Run) { IsBackground = true };
        m_runner.Start();
    }

    /// <summary>Waits for the command to finish.</summary>
    public void Join() => m_runner?.Join();

    /// <summary>Whether the task was interrupted.</summary>
    public bool IsInterrupted() => m_interrupted;

    /// <summary>Interrupts the task, killing the child process.</summary>
    public void Interrupt()
    {
        m_interrupted = true;
        try
        {
            m_child?.Kill(true);
        }
        catch
        {
            // Ignore - Java also swallows destroy failures.
        }
    }

    /// <summary>Whether the task is still running.</summary>
    public bool IsAlive() => m_runner?.IsAlive ?? false;

    private void Run()
    {
        Log.Info(m_cmd);
        try
        {
            var startInfo = new ProcessStartInfo
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            var space = m_cmd.IndexOf(' ');
            if (space <= 0)
            {
                startInfo.FileName = m_cmd;
            }
            else
            {
                startInfo.FileName = m_cmd[..space];
                startInfo.Arguments = m_cmd[(space + 1)..];
            }

            m_child = System.Diagnostics.Process.Start(startInfo);
            if (m_child is null)
            {
                Log.Log(LogLevel.Severe, "(ioe) - could not start process");
                return;
            }

            var outReader = new Thread(() =>
            {
                Log.Fine("outReader");
                try
                {
                    int c;
                    while ((c = m_child.StandardOutput.Read()) != -1 && !m_interrupted)
                    {
                        m_out.Append((char)c);
                    }
                }
                catch (Exception ex)
                {
                    Log.Log(LogLevel.Severe, "outReader", ex);
                }

                Log.Fine("outReader - done");
            }) { IsBackground = true };

            var errReader = new Thread(() =>
            {
                Log.Fine("errReader");
                try
                {
                    int c;
                    while ((c = m_child.StandardError.Read()) != -1 && !m_interrupted)
                    {
                        m_err.Append((char)c);
                    }
                }
                catch (Exception ex)
                {
                    Log.Log(LogLevel.Severe, "errReader", ex);
                }

                Log.Fine("errReader - done");
            }) { IsBackground = true };

            if (CheckInterrupted())
            {
                return;
            }

            outReader.Start();
            errReader.Start();

            errReader.Join();
            if (CheckInterrupted())
            {
                return;
            }

            outReader.Join();
            if (CheckInterrupted())
            {
                return;
            }

            m_child.WaitForExit();

            // Exit value.
            try
            {
                Log.Fine("run - ExitValue=" + m_child.ExitCode);
            }
            catch
            {
                // Ignore.
            }

            Log.Config("done");
        }
        catch (Exception ex)
        {
            Log.Log(LogLevel.Severe, "(ioe)", ex);
        }
    }

    /// <summary>Checks for interruption and tears down the child process when interrupted.</summary>
    private bool CheckInterrupted()
    {
        if (!m_interrupted)
        {
            return false;
        }

        Log.Config("interrupted");

        // Interrupt child processes.
        try
        {
            m_child?.Kill(true);
        }
        catch
        {
            // Ignore.
        }

        m_child = null;
        return true;
    }

    /// <summary>The captured standard output.</summary>
    public StringBuilder GetOut() => m_out;

    /// <summary>The captured standard error.</summary>
    public StringBuilder GetErr() => m_err;

    /// <summary>The standard input stream of the child process, or <see langword="null"/>.</summary>
    public Stream? GetInStream() => m_child?.StandardInput.BaseStream;
}
