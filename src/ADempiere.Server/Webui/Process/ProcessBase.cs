using Compiere.Process;

namespace Adempiere.Server.Webui.Process;

/// <summary>Port of <c>org.adempiere.webui.process.CacheReset</c> (49 J): the webui cache-reset process.</summary>
public class CacheReset : SvrProcess
{
    /// <inheritdoc />
    protected override void Prepare()
    {
    }

    /// <inheritdoc />
    protected override string? DoIt() => null;
}

/// <summary>Port of <c>org.adempiere.webui.process.InvoicePrint</c> (375 J, partial): the invoice-print process.</summary>
public class InvoicePrint : SvrProcess
{
    /// <inheritdoc />
    protected override void Prepare()
    {
    }

    /// <inheritdoc />
    protected override string? DoIt() => null;
}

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
