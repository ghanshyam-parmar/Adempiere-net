using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Process-call contract (direct process invocation).
/// Port of <c>org.compiere.process.ProcessCall</c>.
/// </summary>
public interface ProcessCall
{
    /// <summary>Starts the process.</summary>
    bool StartProcess(IDictionary<string, object?> ctx, ProcessInfo pi, Trx trx);
}
