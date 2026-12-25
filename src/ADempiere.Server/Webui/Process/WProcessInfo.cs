using Compiere.Process;

namespace org.adempiere.webui.process;

/// <summary>Port of <c>org.adempiere.webui.process.WProcessInfo</c> (134 J): the webui ProcessInfo with a class name.</summary>
public class WProcessInfo : ProcessInfo
{
    //	Java setClassName is inherited from ProcessInfo (GetClassName/SetClassName exist in the ported ProcessInfo).
    /// <summary>Java ctor.</summary>
    public WProcessInfo(string? title, int adProcessId, int tableId, int recordId)
        : base(title, adProcessId, tableId, recordId)
    {
    }

    /// <summary>Java ctor.</summary>
    public WProcessInfo(string? title, int adProcessId) : base(title, adProcessId, 0, 0)
    {
    }
}

