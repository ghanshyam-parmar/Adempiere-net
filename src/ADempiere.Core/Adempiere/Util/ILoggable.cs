namespace Adempiere.Util;

/// <summary>
/// Receives high-level log messages from business logic.
/// Port of <c>org.adempiere.util.ILoggable</c>.
/// </summary>
/// <remarks>
/// The single-method shape is intentional: every <c>SvrProcess</c> subclass can implement it without further
/// changes, exactly as in Java.
/// </remarks>
public interface ILoggable
{
    /// <summary>Adds a log message.</summary>
    void AddLog(string? msg);
}
