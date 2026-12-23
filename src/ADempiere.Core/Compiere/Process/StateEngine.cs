using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Workflow/process state machine (not started, running, suspended, completed, aborted, terminated).
/// Port of <c>org.compiere.process.StateEngine</c>.
/// </summary>
public class StateEngine
{
    // Same as AD_WF_Process.WFSTATE.
    /// <summary>Not started.</summary>
    public const string STATE_NotStarted = "ON";
    /// <summary>Running.</summary>
    public const string STATE_Running = "OR";
    /// <summary>Suspended.</summary>
    public const string STATE_Suspended = "OS";
    /// <summary>Completed.</summary>
    public const string STATE_Completed = "CC";
    /// <summary>Aborted.</summary>
    public const string STATE_Aborted = "CA";
    /// <summary>Terminated.</summary>
    public const string STATE_Terminated = "CT";

    /// <summary>Suspend action.</summary>
    public const string ACTION_Suspend = "Suspend";
    /// <summary>Start action.</summary>
    public const string ACTION_Start = "Start";
    /// <summary>Resume action.</summary>
    public const string ACTION_Resume = "Resume";
    /// <summary>Complete action.</summary>
    public const string ACTION_Complete = "Complete";
    /// <summary>Abort action.</summary>
    public const string ACTION_Abort = "Abort";
    /// <summary>Terminate action.</summary>
    public const string ACTION_Terminate = "Terminate";

    private string m_state = STATE_NotStarted;
    private bool m_throwException;

    /// <summary>The logger.</summary>
    protected CLogger? log;

    /// <summary>Creates an engine in the not-started state.</summary>
    public StateEngine()
        : this(STATE_NotStarted)
    {
        log = CLogger.GetCLogger(GetType());
    }

    /// <summary>Creates an engine in the given state.</summary>
    public StateEngine(string? startState)
    {
        if (startState is not null)
        {
            m_state = startState;
        }
    }

    /// <summary>Whether invalid transitions throw instead of logging.</summary>
    public bool IsThrowException() => m_throwException;

    /// <summary>Sets whether invalid transitions throw.</summary>
    public void SetThrowException(bool throwException) => m_throwException = throwException;

    /// <summary>The current state.</summary>
    public virtual string GetState() => m_state;

    /// <summary>The human-readable state name.</summary>
    public string GetStateInfo()
    {
        var state = GetState(); // Is overwritten to update

        // Keep the reference list loaded (Java also discards the result).
        MRefList.GetList(Env.GetCtx(), 305, false);

        return state switch
        {
            STATE_Running => "Running",
            STATE_NotStarted => "Not Started",
            STATE_Suspended => "Suspended",
            STATE_Completed => "Completed",
            STATE_Aborted => "Aborted",
            STATE_Terminated => "Terminated",
            _ => state
        };
    }

    /// <summary>Whether the state is open.</summary>
    public bool IsOpen()
        => STATE_Running == m_state || STATE_NotStarted == m_state || STATE_Suspended == m_state;

    /// <summary>Whether the state is not running.</summary>
    public bool IsNotRunning() => STATE_NotStarted == m_state || STATE_Suspended == m_state;

    /// <summary>Whether the state is closed.</summary>
    public bool IsClosed()
        => STATE_Completed == m_state || STATE_Aborted == m_state || STATE_Terminated == m_state;

    /// <summary>Whether the engine has not started.</summary>
    public bool IsNotStarted() => STATE_NotStarted == m_state;

    /// <summary>Whether the engine is running.</summary>
    public bool IsRunning() => STATE_Running == m_state;

    /// <summary>Whether the engine is suspended.</summary>
    public bool IsSuspended() => STATE_Suspended == m_state;

    /// <summary>Whether the engine completed.</summary>
    public bool IsCompleted() => STATE_Completed == m_state;

    /// <summary>Whether the engine aborted.</summary>
    public bool IsAborted() => STATE_Aborted == m_state;

    /// <summary>Whether the engine terminated.</summary>
    public bool IsTerminated() => STATE_Terminated == m_state;

    /// <summary>Starts the engine.</summary>
    public virtual bool Start()
    {
        log ??= CLogger.GetCLogger(GetType());
        if (IsNotStarted())
        {
            m_state = STATE_Running;
            log.Info("starting ...");
            return true;
        }

        var msg = "start failed: Not Not Started (" + GetState() + ")";
        if (m_throwException)
        {
            throw new InvalidOperationException(msg);
        }

        log.Warning(msg);
        return false;
    }

    /// <summary>Resumes a suspended engine.</summary>
    public virtual bool Resume()
    {
        log ??= CLogger.GetCLogger(GetType());
        if (IsSuspended())
        {
            m_state = STATE_Running;
            log.Info("resuming ...");
            return true;
        }

        var msg = "resume failed: Not Suspended (" + GetState() + ")";
        if (m_throwException)
        {
            throw new InvalidOperationException(msg);
        }

        log.Warning(msg);
        return false;
    }

    /// <summary>Suspends a running engine.</summary>
    public virtual bool Suspend()
    {
        log ??= CLogger.GetCLogger(GetType());
        if (IsRunning())
        {
            m_state = STATE_Suspended;
            log.Info("suspending ...");
            return true;
        }

        var msg = "suspend failed: Not Running (" + GetState() + ")";
        if (m_throwException)
        {
            throw new InvalidOperationException(msg);
        }

        log.Warning(msg);
        return false;
    }

    /// <summary>Completes a running engine.</summary>
    public virtual bool Complete()
    {
        log ??= CLogger.GetCLogger(GetType());
        if (IsRunning())
        {
            m_state = STATE_Completed;
            log.Info("completing ...");
            return true;
        }

        var msg = "complete failed: Not Running (" + GetState() + ")";
        if (m_throwException)
        {
            throw new InvalidOperationException(msg);
        }

        log.Warning(msg);
        return false;
    }

    /// <summary>Aborts an open engine.</summary>
    public virtual bool Abort()
    {
        log ??= CLogger.GetCLogger(GetType());
        if (IsOpen())
        {
            m_state = STATE_Aborted;
            log.Info("aborting ...");
            return true;
        }

        var msg = "abort failed: Not Open (" + GetState() + ")";
        if (m_throwException)
        {
            throw new InvalidOperationException(msg);
        }

        log.Warning(msg);
        return false;
    }

    /// <summary>Terminates an open engine.</summary>
    public virtual bool Terminate()
    {
        log ??= CLogger.GetCLogger(GetType());
        if (IsOpen())
        {
            m_state = STATE_Terminated;
            log.Info("terminating ...");
            return true;
        }

        var msg = "terminate failed: Not Open (" + GetState() + ")";
        if (m_throwException)
        {
            throw new InvalidOperationException(msg);
        }

        log.Warning(msg);
        return false;
    }

    /// <summary>The states reachable from the current state.</summary>
    public string[] GetNewStateOptions()
    {
        if (IsNotStarted())
        {
            return [STATE_Running, STATE_Aborted, STATE_Terminated];
        }

        if (IsRunning())
        {
            return [STATE_Suspended, STATE_Completed, STATE_Aborted, STATE_Terminated];
        }

        if (IsSuspended())
        {
            return [STATE_Running, STATE_Aborted, STATE_Terminated];
        }

        return [];
    }

    /// <summary>Whether the state is reachable from the current state.</summary>
    public bool IsValidNewState(string? newState) => GetNewStateOptions().Contains(newState);

    /// <summary>Moves to the given state.</summary>
    public bool SetState(string? newState)
    {
        if (STATE_Running == newState)
        {
            return IsNotStarted() ? Start() : Resume();
        }

        if (STATE_Suspended == newState)
        {
            return Suspend();
        }

        if (STATE_Completed == newState)
        {
            return Complete();
        }

        if (STATE_Aborted == newState)
        {
            return Abort();
        }

        if (STATE_Terminated == newState)
        {
            return Terminate();
        }

        return false;
    }

    /// <summary>The actions allowed from the current state.</summary>
    public string[] GetActionOptions()
    {
        if (IsNotStarted())
        {
            return [ACTION_Start, ACTION_Abort, ACTION_Terminate];
        }

        if (IsRunning())
        {
            return [ACTION_Suspend, ACTION_Complete, ACTION_Abort, ACTION_Terminate];
        }

        if (IsSuspended())
        {
            return [ACTION_Resume, ACTION_Abort, ACTION_Terminate];
        }

        return [];
    }

    /// <summary>Whether the action is allowed from the current state.</summary>
    public bool IsValidAction(string? action) => GetActionOptions().Contains(action);

    /// <summary>Executes an action.</summary>
    public bool Process(string? action)
    {
        if (ACTION_Start == action)
        {
            return Start();
        }

        if (ACTION_Complete == action)
        {
            return Complete();
        }

        if (ACTION_Suspend == action)
        {
            return Suspend();
        }

        if (ACTION_Resume == action)
        {
            return Resume();
        }

        if (ACTION_Abort == action)
        {
            return Abort();
        }

        if (ACTION_Terminate == action)
        {
            return Terminate();
        }

        return false;
    }

    /// <summary>The state that results from the action, or the current state.</summary>
    public string GetNewStateIfAction(string? action)
    {
        if (IsValidAction(action))
        {
            if (ACTION_Start == action)
            {
                return STATE_Running;
            }

            if (ACTION_Complete == action)
            {
                return STATE_Completed;
            }

            if (ACTION_Suspend == action)
            {
                return STATE_Suspended;
            }

            if (ACTION_Resume == action)
            {
                return STATE_Running;
            }

            if (ACTION_Abort == action)
            {
                return STATE_Aborted;
            }

            if (ACTION_Terminate == action)
            {
                return STATE_Terminated;
            }
        }

        // Unchanged.
        return GetState();
    }

    /// <inheritdoc />
    public override string ToString() => GetStateInfo();
}
