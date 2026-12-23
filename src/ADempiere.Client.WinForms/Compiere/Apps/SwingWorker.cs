namespace Compiere.Apps;

/// <summary>
/// Background worker (based on SwingWorker 3): a subclass implements <see cref="Construct"/> with the lengthy operation,
/// <see cref="Start"/> runs it on a worker thread and <see cref="Get"/> blocks until the value is available.
/// Port of <c>org.compiere.apps.SwingWorker</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.lang.Thread</c> → <see cref="Thread"/>; <c>m_threadVar</c> (<c>ThreadVar</c>) → the nested
/// <see cref="ThreadVar"/> class with the same synchronised get/clear pair.</item>
/// <item><c>SwingUtilities.invokeLater(Runnable)</c> → the <see cref="SynchronizationContext"/> captured when the worker
/// is constructed (the UI context, when construction happens on the UI thread), so <see cref="Finished"/> runs on that
/// thread exactly as Java runs it on the event-dispatching thread; without a context it is invoked inline.</item>
/// <item><c>synchronized</c> methods → a private lock object (locking on <c>this</c> is not idiomatic C#); the Java
/// monitor semantics are unchanged.</item>
/// <item><c>Thread.interrupt()</c>/<c>interrupt()</c> → <see cref="Thread.Interrupt"/>/<see cref="Interrupt"/>; catching
/// <c>InterruptedException</c> → <see cref="ThreadInterruptedException"/>, which re-asserts the interrupt exactly as
/// Java does.</item>
/// <item>Deviation (documented, not hidden): Java's <see cref="Get"/> on a worker that was never started loops forever
/// because <c>Thread.join()</c> returns immediately for an unstarted thread. .NET's <see cref="Thread.Join"/> throws
/// <see cref="ThreadStateException"/> there, so the port returns the current (null) value instead of hanging.</item>
/// </list>
/// </remarks>
public abstract class SwingWorker
{
    /// <summary>The worker thread holder (Java <c>m_threadVar</c>).</summary>
    private readonly ThreadVar m_threadVar;

    /// <summary>The return value (Java <c>m_value</c>).</summary>
    private object? m_value;

    /// <summary>Lock guarding <see cref="m_value"/> (Java's <c>synchronized</c> methods).</summary>
    private readonly object m_valueLock = new();

    /// <summary>The UI synchronization context captured at construction, or <see langword="null"/>.</summary>
    private readonly SynchronizationContext? m_context;

    /// <summary>
    /// Creates the worker and its thread. The thread is not started (Java <c>SwingWorker()</c>; call
    /// <see cref="Start"/>).
    /// </summary>
    protected SwingWorker()
    {
        m_context = SynchronizationContext.Current;
        var thread = new Thread(DoConstruct);
        m_threadVar = new ThreadVar(thread);
    }

    /// <summary>Computes the value to be returned by <see cref="Get"/> (Java <c>construct()</c>).</summary>
    /// <returns>the value.</returns>
    public abstract object? Construct();

    /// <summary>
    /// Called on the event-dispatching thread (not on the worker thread) after <see cref="Construct"/> has returned
    /// (Java <c>finished()</c>).
    /// </summary>
    public virtual void Finished()
    {
    }

    /// <summary>
    /// Gets the value produced by the worker thread, or <see langword="null"/> if it has not been constructed yet
    /// (Java <c>getValue()</c>).
    /// </summary>
    /// <returns>the value.</returns>
    protected object? GetValue()
    {
        lock (m_valueLock)
        {
            return m_value;
        }
    }

    /// <summary>Sets the value produced by the worker thread (Java <c>setValue(Object)</c>).</summary>
    /// <param name="value">the value.</param>
    private void SetValue(object? value)
    {
        lock (m_valueLock)
        {
            m_value = value;
        }
    }

    /// <summary>
    /// Starts the worker thread (Java <c>start()</c>). A second call on a started thread re-starts it, as Java's
    /// <c>Thread.start()</c> would throw; the port only starts a thread that has not run yet.
    /// </summary>
    public void Start()
    {
        var thread = m_threadVar.Get();
        if (thread is null)
        {
            return;
        }

        if (thread.ThreadState == ThreadState.Unstarted)
        {
            thread.Start();
        }
    }

    /// <summary>
    /// Returns the value created by <see cref="Construct"/>. Returns <see langword="null"/> if either the constructing
    /// thread or the current thread was interrupted before a value was produced (blocks the UI) (Java <c>get()</c>).
    /// </summary>
    /// <returns>the value created by <see cref="Construct"/>.</returns>
    public object? Get()
    {
        while (true)
        {
            var thread = m_threadVar.Get();
            if (thread is null)
            {
                return GetValue();
            }

            try
            {
                thread.Join();
            }
            catch (ThreadInterruptedException)
            {
                Thread.CurrentThread.Interrupt(); //	propagate
                return null;
            }
            catch (ThreadStateException)
            {
                //	Java's Thread.join() returns immediately for an unstarted thread and the loop spins forever. The port
                //	returns the current value instead of hanging.
                return GetValue();
            }
        }
    }

    /// <summary>
    /// Interrupts the worker thread and drops the reference to it (Java <c>interrupt()</c>).
    /// </summary>
    public void Interrupt()
    {
        var thread = m_threadVar.Get();
        thread?.Interrupt();
        m_threadVar.Clear();
    }

    /// <summary>Whether the worker thread is alive (Java <c>isAlive()</c>).</summary>
    /// <returns><see langword="true"/> when the thread has been started and has not finished.</returns>
    public bool IsAlive()
    {
        var thread = m_threadVar.Get();
        return thread is not null && thread.IsAlive;
    }

    /// <summary>
    /// Runs <see cref="Construct"/>, stores the value, clears the thread reference and posts <see cref="Finished"/>
    /// (Java's <c>doConstruct</c> runnable plus <c>SwingUtilities.invokeLater(doFinished)</c>).
    /// </summary>
    private void DoConstruct()
    {
        try
        {
            SetValue(Construct());
        }
        finally
        {
            m_threadVar.Clear();
        }

        if (m_context is null)
        {
            Finished();
        }
        else
        {
            m_context.Post(_ => Finished(), null);
        }
    }

    /// <summary>
    /// Maintains the reference to the current worker thread under separate synchronization control
    /// (port of the Java nested class <c>SwingWorker.ThreadVar</c>).
    /// </summary>
    private sealed class ThreadVar
    {
        /// <summary>The sync thread (Java <c>thread</c>).</summary>
        private Thread? m_thread;

        /// <summary>Creates the holder (Java <c>ThreadVar(Thread)</c>).</summary>
        /// <param name="thread">the sync thread.</param>
        internal ThreadVar(Thread thread)
        {
            m_thread = thread;
        }

        /// <summary>Gets the sync thread (Java <c>get()</c>).</summary>
        /// <returns>the thread, or <see langword="null"/>.</returns>
        internal Thread? Get()
        {
            lock (this)
            {
                return m_thread;
            }
        }

        /// <summary>Clears the sync thread (Java <c>clear()</c>).</summary>
        internal void Clear()
        {
            lock (this)
            {
                m_thread = null;
            }
        }
    }
}
