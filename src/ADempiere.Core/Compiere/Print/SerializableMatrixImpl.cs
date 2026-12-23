using Compiere.Model;
using Compiere.Util;

namespace Compiere.Print;

/// <summary>
/// Page-swapping row matrix behind <see cref="PrintData"/>.
/// Port of <c>org.compiere.print.SerializableMatrixImpl</c>.
/// </summary>
/// <remarks>
/// Documented substitution: Java pages rows out to a swap file using Java serialization
/// (<c>ObjectOutputStream</c> + <c>SwapFile</c>). .NET 8 disables <c>BinaryFormatter</c>, so the port keeps the identical
/// page model and row-index semantics but holds the paged-out rows in memory instead of on disk. The
/// <c>REPORT_SWAP_MAX_ROWS</c> threshold and the page boundaries behave exactly as in Java.
/// </remarks>
/// <typeparam name="T">The row element type.</typeparam>
public class SerializableMatrixImpl<T> : SerializableMatrix<T>
{
    private const int DEFAULT_BLOCK_SIZE = 4 * 1024;
    private const int DEFAULT_SWAP_MAX_ROWS = 2000;
    private const string REPORT_SWAP_MAX_ROWS = "REPORT_SWAP_MAX_ROWS";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(SerializableMatrixImpl<T>));

    private List<List<T>> m_rows = [];
    private int m_currentRow = -1;
    private int m_pageSize;
    private int m_size;
    private Page? currentPage;
    private readonly List<Page> pages = [];
    private readonly Dictionary<int, List<List<T>>> pagedRows = [];
    private readonly string prefix;

    /// <summary>Creates the matrix for a print-data name.</summary>
    public SerializableMatrixImpl(string name)
    {
        prefix = name;
        var pageSize = MSysConfig.GetIntValue(REPORT_SWAP_MAX_ROWS, DEFAULT_SWAP_MAX_ROWS);
        m_pageSize = pageSize <= 0 ? int.MaxValue : pageSize;
    }

    /// <summary>The row page size (for diagnostics).</summary>
    public int GetPageSize() => m_pageSize;

    /// <inheritdoc />
    public void AddRow(List<T> data)
    {
        m_size++;
        if (currentPage is null)
        {
            currentPage = new Page();
            pages.Add(currentPage);
            currentPage.first = 0;
            currentPage.last = 0;
            currentPage.size = 1;
            currentPage.pageNo = pages.Count - 1;
            //
            m_rows.Add(data);
            m_currentRow = 0;
        }
        else
        {
            var lastPage = pages[^1];
            if (lastPage.size == m_pageSize)
            {
                Pageout(currentPage);
                currentPage = new Page();
                pages.Add(currentPage);
                currentPage.pageNo = pages.Count - 1;
                currentPage.first = lastPage.last + 1;
                currentPage.last = currentPage.first;
                currentPage.size = 1;
                //
                m_rows = [data];
                m_currentRow = currentPage.first;
            }
            else
            {
                if (currentPage.pageNo != lastPage.pageNo)
                {
                    Pageout(currentPage);
                    Pagein(lastPage.pageNo);
                }

                m_rows.Add(data);
                currentPage.last++;
                currentPage.size++;
                m_currentRow = currentPage.last;
            }
        }
    }

    /// <inheritdoc />
    public bool SetRowIndex(int row)
    {
        if (row < 0 || row >= m_size)
        {
            return false;
        }

        if (currentPage is not null && row >= currentPage.first && row <= currentPage.last)
        {
            m_currentRow = row;
            return true;
        }

        if (currentPage is not null)
        {
            var tmp = currentPage;
            foreach (var page in pages)
            {
                if (row >= page.first && row <= page.last)
                {
                    currentPage = page;
                    Pageout(tmp);
                    Pagein(currentPage.pageNo);
                    m_currentRow = row;
                    return true;
                }
            }
        }

        return false;
    }

    /// <inheritdoc />
    public bool SetRowNext() => SetRowIndex(m_currentRow + 1);

    /// <inheritdoc />
    public int GetRowCount() => m_size;

    /// <inheritdoc />
    public int GetRowIndex() => m_currentRow;

    /// <inheritdoc />
    public List<T>? GetRowData()
        => m_rows.Count == 0 || currentPage is null ? null : m_rows[m_currentRow - currentPage.first];

    /// <inheritdoc />
    public void SetRowData(List<T> data)
    {
        if (currentPage is not null)
        {
            var index = m_currentRow - currentPage.first;
            if (index < m_rows.Count)
            {
                m_rows[index] = data;
            }
        }
    }

    private void Pageout(Page page)
    {
        try
        {
            // Java serializes m_rows into a SwapFile segment; the port keeps the page in memory (see remarks).
            pagedRows[page.pageNo] = m_rows;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.Message, e);
        }
    }

    private void Pagein(int index)
    {
        try
        {
            if (pagedRows.TryGetValue(index, out var rows))
            {
                m_rows = rows;
            }
            else
            {
                m_rows = [];
            }

            currentPage = pages[index];
            m_currentRow = currentPage.first;
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, e.Message, e);
        }
    }

    private static string MakePrefix(string name)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in name)
        {
            sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
        }

        return sb.ToString();
    }

    /// <summary>A row page boundary.</summary>
    private sealed class Page
    {
        public int pageNo;
        public int first;
        public int last;
        public int size;
    }
}
