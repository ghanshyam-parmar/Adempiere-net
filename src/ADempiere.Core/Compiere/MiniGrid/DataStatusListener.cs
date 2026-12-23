using Compiere.Model;
using Compiere.Util;

namespace Compiere.MiniGrid;

/// <summary>
/// Data-status listener (Swing event object replaced by the port's <see cref="DataStatusEvent"/>).
/// Port of <c>org.compiere.minigrid.DataStatusListener</c>.
/// </summary>
public interface DataStatusListener
{
    /// <summary>Called when the data status changes.</summary>
    void DataStatusChanged(DataStatusEvent e);
}
