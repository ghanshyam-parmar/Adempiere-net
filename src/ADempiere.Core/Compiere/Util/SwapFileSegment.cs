namespace Compiere.Util;

/// <summary>
/// A segment of a swap file: the allocated block offsets plus the size of the last block.
/// Port of <c>org.compiere.util.SwapFileSegment</c>.
/// </summary>
public class SwapFileSegment
{
    private readonly long[] offsets;
    private readonly int lastBlockSize;

    /// <summary>Creates a segment.</summary>
    public SwapFileSegment(long[] offsets, int lastSize)
    {
        this.offsets = offsets;
        lastBlockSize = lastSize;
    }

    /// <summary>The allocated block offsets.</summary>
    public long[] GetOffsets() => offsets;

    /// <summary>The size of the last block.</summary>
    public int GetLastBlockSize() => lastBlockSize;
}
