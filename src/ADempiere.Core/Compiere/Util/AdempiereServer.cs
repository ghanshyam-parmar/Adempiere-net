using Compiere.Model;

namespace Compiere.Util;

/// <summary>
/// Base class for background Adempiere servers (poll loops over a processor).
/// Port of <c>org.compiere.util.AdempiereServer</c>.
/// </summary>
/// <remarks>
/// Java extends <c>Thread</c>; C# has no thread base class, so the port exposes <see cref="Start"/>,
/// <see cref="IsAlive"/>, <see cref="Interrupt"/> and <see cref="Join"/> over an internal thread with the same poll-loop
/// semantics.
/// </remarks>
public abstract class AdempiereServer
{
    /// <summary>The logger.</summary>
    protected CLogger Log = CLogger.GetCLogger(typeof(AdempiereServer));

    /// <summary>The processor this server works for.</summary>
    protected PO? p_processor;

    private volatile bool m_working;
    private int m_count;
    private int m_pollCount;
    private volatile int m_time;
    private long m_start;
    private long m_lastStart;
    private int m_sleepSeconds = 10;
    protected volatile bool m_canContinue = true;
    private string? m_name;
    private Thread? m_thread;
    protected volatile bool m_interrupted;

    /// <summary>Creates a server with a name.</summary>
    protected AdempiereServer(string? name) => m_name = name;

    /// <summary>The server name.</summary>
    public string? GetName() => m_name;

    /// <summary>Whether the server is currently working.</summary>
    public bool IsWorking() => m_working;

    /// <summary>The poll count.</summary>
    public int GetPollCount() => m_pollCount;

    /// <summary>The work count.</summary>
    public int GetWorkCount() => m_count;

    /// <summary>Accumulated work time in ms.</summary>
    public int GetWorkTime() => m_time;

    /// <summary>The start timestamp, or <see langword="null"/>.</summary>
    public DateTime? GetStart()
        => m_start == 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(m_start).LocalDateTime;

    /// <summary>The last work start timestamp, or <see langword="null"/>.</summary>
    public DateTime? GetLastStart()
        => m_lastStart == 0 ? null : DateTimeOffset.FromUnixTimeMilliseconds(m_lastStart).LocalDateTime;

    /// <summary>The sleep interval in seconds.</summary>
    public int GetSleepSeconds() => m_sleepSeconds;

    /// <summary>Sets the sleep interval in seconds.</summary>
    public void SetSleepSeconds(int sleepSeconds) => m_sleepSeconds = sleepSeconds;

    /// <summary>Sets the processor and names the server after it.</summary>
    public void SetProcessor(PO? processor)
    {
        p_processor = processor;
        m_name = GetProcessorName();
    }

    /// <summary>Starts the poll loop on a background thread.</summary>
    public void Start()
    {
        m_thread ??= new Thread(Run) { IsBackground = true };
        m_thread.Start();
    }

    /// <summary>Whether the poll loop is alive.</summary>
    public bool IsAlive() => m_thread?.IsAlive ?? false;

    /// <summary>Interrupts the poll loop.</summary>
    public void Interrupt()
    {
        m_interrupted = true;
        m_canContinue = false;
        m_thread?.Interrupt();
    }

    /// <summary>Waits for the poll loop to finish.</summary>
    public void Join() => m_thread?.Join();

    /// <summary>Statistics line.</summary>
    public string GetStatistics()
        => "Alive=" + IsAlive()
           + ", Start=" + GetStart()
           + ", WorkCount=" + GetWorkCount()
           + ", WorkTime=" + GetWorkTime()
           + ", PollCount=" + GetPollCount()
           + ", Working=" + IsWorking()
           + ", Last=" + GetLastStart();

    /// <inheritdoc />
    public override string ToString() => "AdempiereServer[" + GetStatistics() + "]";

    /// <summary>The poll loop (Java's final <c>run</c>).</summary>
    public virtual void Run()
    {
        if (m_start == 0)
        {
            m_start = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }

        m_canContinue = true;
        while (m_canContinue)
        {
            if (m_interrupted || (m_thread?.IsAlive == false && m_interrupted))
            {
                return;
            }

            m_lastStart = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            m_working = true;
            try
            {
                m_pollCount++;
                if (CanDoWork())
                {
                    m_canContinue = DoWork();
                    m_count++;
                }
            }
            catch (Exception ex)
            {
                Log.Log(LogLevel.Severe, "run", ex);
            }

            m_working = false;
            var end = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            m_time += (int)(end - m_lastStart);

            if (m_interrupted)
            {
                return;
            }

            try
            {
                Log.Fine("sleeping ... " + m_sleepSeconds);
                Thread.Sleep(m_sleepSeconds * 1000);
            }
            catch (ThreadInterruptedException ex)
            {
                Log.Warning("run - " + ex.Message);
                return;
            }
        }
    }

    /// <summary>The processor name.</summary>
    public abstract string? GetProcessorName();

    /// <summary>Whether work can be done now.</summary>
    public abstract bool CanDoWork();

    /// <summary>Does the work, returning whether the server should continue.</summary>
    public abstract bool DoWork();
}