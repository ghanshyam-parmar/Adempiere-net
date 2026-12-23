namespace Compiere.Util;

/// <summary>
/// A block-allocated temporary swap file (grows in blocks, reuses freed blocks).
/// Port of <c>org.compiere.util.SwapFile</c>.
/// </summary>
/// <remarks>
/// Java's <c>RandomAccessFile</c> maps to <see cref="FileStream"/> with seek/position; <c>deleteOnExit</c> and
/// <c>finalize</c> have no direct C# equivalent and are handled by <see cref="Dispose"/>.
/// </remarks>
public class SwapFile : IDisposable
{
    private static readonly CLogger Log = CLogger.GetCLogger(typeof(SwapFile));

    private readonly FileInfo swapFile;
    private FileStream? randomAccessFile;
    private readonly int blockSize;
    private readonly int minBlockToGrow;
    private readonly LinkedList<long> freeBlocks;

    /// <summary>Creates a swap file with the given prefix.</summary>
    public SwapFile(string prefix, int blockSize, int minBlockToGrow)
    {
        var path = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N") + ".swap");
        swapFile = new FileInfo(path);
        try
        {
            using (swapFile.Create())
            {
            }

            Log.Info("Creating swap file " + swapFile.FullName);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(ex.Message, ex);
        }

        this.blockSize = blockSize;
        this.minBlockToGrow = minBlockToGrow;
        freeBlocks = [];
    }

    /// <summary>Opens the file for read/write.</summary>
    public void Open()
    {
        lock (this)
        {
            try
            {
                randomAccessFile = new FileStream(swapFile.FullName, FileMode.Open, FileAccess.ReadWrite,
                    FileShare.ReadWrite);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }
    }

    /// <summary>Closes the file.</summary>
    public void Close()
    {
        lock (this)
        {
            if (randomAccessFile is not null)
            {
                try
                {
                    randomAccessFile.Dispose();
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(ex.Message, ex);
                }
                finally
                {
                    randomAccessFile = null;
                }
            }
        }
    }

    /// <summary>Writes data and returns the segment describing where it was stored.</summary>
    public SwapFileSegment Write(byte[] data)
    {
        VerifyOpen();
        var blockCount = (data.Length - 1) / blockSize + 1;
        var offsets = AllocateFreeBlocks(blockCount);
        var lastBlockSize = (data.Length - 1) % blockSize + 1;
        var segment = new SwapFileSegment(offsets, lastBlockSize);

        for (var i = 0; i < blockCount; ++i)
        {
            var dataSize = i < blockCount - 1 ? blockSize : lastBlockSize;
            var dataOffset = i * blockSize;
            WriteBlock(data, dataSize, dataOffset, offsets[i]);
        }

        return segment;
    }

    private void WriteBlock(byte[] data, int dataSize, int dataOffset, long fileOffset)
    {
        lock (this)
        {
            randomAccessFile!.Position = fileOffset;
            randomAccessFile.Write(data, dataOffset, dataSize);
        }
    }

    /// <summary>Reads the data of a segment.</summary>
    public byte[] Read(SwapFileSegment segment)
    {
        VerifyOpen();
        var offsets = segment.GetOffsets();
        var totalLength = (offsets.Length - 1) * blockSize + segment.GetLastBlockSize();
        var data = new byte[totalLength];

        for (var i = 0; i < offsets.Length; ++i)
        {
            var dataOffset = i * blockSize;
            var dataLength = i < offsets.Length - 1 ? blockSize : segment.GetLastBlockSize();
            ReadBlock(data, dataOffset, dataLength, offsets[i]);
        }

        return data;
    }

    private void ReadBlock(byte[] data, int dataOffset, int dataLength, long fileOffset)
    {
        lock (this)
        {
            randomAccessFile!.Position = fileOffset;
            var read = 0;
            while (read < dataLength)
            {
                var n = randomAccessFile.Read(data, dataOffset + read, dataLength - read);
                if (n <= 0)
                {
                    break;
                }

                read += n;
            }
        }
    }

    /// <summary>Frees a segment's blocks for reuse.</summary>
    public void Free(SwapFileSegment segment)
    {
        VerifyOpen();
        FreeBlocks(segment.GetOffsets());
    }

    private void VerifyOpen()
    {
        if (randomAccessFile is null)
        {
            throw new InvalidOperationException("Swap file not open for read write access");
        }
    }

    /// <summary>Closes and deletes the swap file.</summary>
    public void Dispose()
    {
        lock (this)
        {
            if (swapFile.Exists)
            {
                Log.Info("Disposing swap file " + swapFile.FullName);

                try
                {
                    Close();
                }
                catch
                {
                    Log.Warning("Not able to close swap file " + swapFile.FullName);
                }

                try
                {
                    swapFile.Delete();
                }
                catch
                {
                    Log.Warning("Not able to delete swap file " + swapFile.FullName);
                }
            }
        }

        GC.SuppressFinalize(this);
    }

    private long[] AllocateFreeBlocks(int blockCount)
    {
        lock (this)
        {
            var growCount = blockCount - freeBlocks.Count;
            if (growCount > 0)
            {
                if (growCount < minBlockToGrow)
                {
                    growCount = minBlockToGrow;
                }

                var length = randomAccessFile!.Length;
                var newLength = length + (long)growCount * blockSize;
                Log.Info("Growing swap file " + swapFile.FullName + " with " + growCount + " blocks x "
                         + blockSize + " bytes to size " + newLength);
                randomAccessFile.SetLength(newLength);

                for (var i = 0; i < growCount; ++i)
                {
                    freeBlocks.AddLast(length + (long)i * blockSize);
                }
            }

            var offsets = new long[blockCount];
            for (var i = 0; i < blockCount; i++)
            {
                offsets[i] = freeBlocks.First!.Value;
                freeBlocks.RemoveFirst();
            }

            return offsets;
        }
    }

    private void FreeBlocks(long[] offsets)
    {
        lock (this)
        {
            for (var i = offsets.Length - 1; i >= 0; --i)
            {
                freeBlocks.AddFirst(offsets[i]);
            }
        }
    }
}
