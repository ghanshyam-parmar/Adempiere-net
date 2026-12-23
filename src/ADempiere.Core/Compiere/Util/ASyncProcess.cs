using Compiere.Process;

namespace Compiere.Util;

/// <summary>
/// Asynchronous process UI contract (locks the UI while a process runs).
/// Port of <c>org.compiere.util.ASyncProcess</c>.
/// </summary>
public interface ASyncProcess
{
    /// <summary>Locks the user interface for a running process.</summary>
    void LockUI(ProcessInfo pi);

    /// <summary>Unlocks the user interface after a process finished.</summary>
    void UnlockUI(ProcessInfo pi);

    /// <summary>Whether the UI is currently locked.</summary>
    bool IsUILocked();

    /// <summary>Called from the worker thread to execute the process asynchronously.</summary>
    /// <param name="pi">process instance.</param>
    void ExecuteASync(ProcessInfo pi);
}
