namespace Compiere.Util;

/// <summary>Callback executed in the scope of a named ADempiere transaction.</summary>
public interface TrxRunnable
{
    /// <summary>Executes work using <paramref name="trxName"/>.</summary>
    void Run(string trxName);
}
