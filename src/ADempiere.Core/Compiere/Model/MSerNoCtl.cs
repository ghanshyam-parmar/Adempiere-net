using System.Text;
using Adempiere.Core.Domains.Models;

namespace Compiere.Model;

/// <summary>
/// Serial-number control.
/// Port of <c>org.compiere.model.MSerNoCtl</c>.
/// </summary>
public class MSerNoCtl : X_M_SerNoCtl
{
    /// <summary>Loads a serial-number control by ID.</summary>
    public MSerNoCtl(IDictionary<string, object?> ctx, int mSerNoCtlId, string? trxName = null)
        : base(ctx, mSerNoCtlId, trxName)
    {
        if (mSerNoCtlId == 0)
        {
            StartNo = 1;
            CurrentNext = 1;
            IncrementNo = 1;
        }
    }

    /// <summary>Creates a serial-number control from the current reader row.</summary>
    public MSerNoCtl(IDictionary<string, object?> ctx, System.Data.Common.DbDataReader reader, string? trxName = null)
        : base(ctx, reader, trxName)
    {
    }

    /// <summary>Creates the next serial number and advances the counter.</summary>
    public string CreateSerNo()
    {
        var name = new StringBuilder();
        if (Prefix is not null)
        {
            name.Append(Prefix);
        }

        var no = CurrentNext;
        name.Append(no);
        if (Suffix is not null)
        {
            name.Append(Suffix);
        }

        no += IncrementNo;
        CurrentNext = no;
        Save();
        return name.ToString();
    }
}
