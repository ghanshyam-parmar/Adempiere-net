using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;
using System.Data.Common;
using System.Reflection;
using System.Xml.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Compiere.Model.Product;
using Compiere.Model.Cost;
using Compiere.Model.Acct.Core;
using Compiere.Process;
using DocActionInterface = Compiere.Process.DocAction;

namespace Compiere.Print;

/// <summary>
/// Print data: a hierarchy of rows whose cells are <see cref="PrintDataElement"/> values (or nested print data).
/// Port of <c>org.compiere.print.PrintData</c>.
/// </summary>
/// <remarks>
/// The XML members use <see cref="System.Xml.Linq"/> where Java uses DOM/SAX; <see cref="ParseXML"/> delegates to
/// <see cref="PrintDataHandler"/>, which parses the document instead of acting as a SAX handler.
/// </remarks>
public partial class PrintData
{
    /// <summary>The XML root tag.</summary>
    public const string XML_TAG = "adempiereData";

    /// <summary>The XML row tag.</summary>
    public const string XML_ROW_TAG = "row";

    /// <summary>The XML name attribute.</summary>
    public const string XML_ATTRIBUTE_NAME = "name";

    /// <summary>The XML count attribute.</summary>
    public const string XML_ATTRIBUTE_COUNT = "count";

    /// <summary>The XML row-number attribute.</summary>
    public const string XML_ATTRIBUTE_NO = "no";

    /// <summary>The XML function-row attribute.</summary>
    public const string XML_ATTRIBUTE_FUNCTION_ROW = "function_row";

    private const string LEVEL_NO = "LEVELNO";

    private static readonly CLogger Log = CLogger.GetCLogger(typeof(PrintData));

    private SerializableMatrix<object?> m_matrix;
    private readonly IDictionary<string, object?> m_ctx;
    private readonly string m_name;
    private readonly List<int> m_functionRows = [];
    private bool m_hasLevelNo;
    private PrintDataColumn[]? m_columnInfo;
    private string? m_sql;
    private string? m_TableName;

    // TableID is added to complete Record_ID and/or Line_ID.
    private bool hasDummyTableID;

    /// <summary>Creates print data with a name.</summary>
    public PrintData(IDictionary<string, object?> ctx, string name)
    {
        if (name is null)
        {
            throw new ArgumentException("Name cannot be null");
        }

        m_ctx = ctx;
        m_name = name;
        m_matrix = new SerializableMatrixImpl<object?>(name);
    }

    /// <summary>Creates print data with an initial row.</summary>
    public PrintData(IDictionary<string, object?> ctx, string name, List<object?>? nodes)
        : this(ctx, name)
    {
        if (nodes is not null)
        {
            AddRow(false, 0, nodes);
        }
    }

    /// <summary>The context.</summary>
    public IDictionary<string, object?> GetCtx() => m_ctx;

    /// <summary>The name.</summary>
    public string GetName() => m_name;

    /// <summary>Sets the column information.</summary>
    public void SetColumnInfo(PrintDataColumn[] newInfo) => m_columnInfo = newInfo;

    /// <summary>The column information.</summary>
    public PrintDataColumn[]? GetColumnInfo() => m_columnInfo;

    /// <summary>Sets the SQL used to fill the data.</summary>
    public void SetSQL(string? sql) => m_sql = sql;

    /// <summary>The SQL used to fill the data.</summary>
    public string? GetSQL() => m_sql;

    /// <summary>Whether a dummy table id was added.</summary>
    public bool IsHasDummyTableID() => hasDummyTableID;

    /// <summary>Sets whether a dummy table id was added.</summary>
    public void SetHasDummyTableID(bool value) => hasDummyTableID = value;

    /// <summary>Sets the table name.</summary>
    public void SetTableName(string? tableName) => m_TableName = tableName;

    /// <summary>The table name.</summary>
    public string? GetTableName() => m_TableName;

    /// <inheritdoc />
    public override string ToString()
    {
        var sb = new System.Text.StringBuilder("PrintData[");
        sb.Append(m_name).Append(",Rows=").Append(m_matrix.GetRowCount());
        if (m_TableName is not null)
        {
            sb.Append(",TableName=").Append(m_TableName);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>Whether the data has no rows or no nodes.</summary>
    public bool IsEmpty() => m_matrix.GetRowCount() == 0 || m_matrix.GetRowData() is null;

    /// <summary>The number of nodes in the current row.</summary>
    public int GetNodeCount()
    {
        if (m_matrix.GetRowCount() == 0)
        {
            return 0;
        }

        return m_matrix.GetRowData()?.Count ?? 0;
    }

    /// <summary>Adds an empty row.</summary>
    public void AddRow(bool functionRow, int levelNo) => AddRow(functionRow, levelNo, []);

    /// <summary>Adds a row with nodes.</summary>
    public void AddRow(bool functionRow, int levelNo, List<object?> nodes)
    {
        m_matrix.AddRow(nodes);
        if (functionRow)
        {
            m_functionRows.Add(m_matrix.GetRowIndex());
        }

        if (m_hasLevelNo && levelNo != 0)
        {
            AddNode(new PrintDataElement(LEVEL_NO, levelNo, DisplayType.Integer, null));
        }
    }

    /// <summary>Selects a row by index.</summary>
    public bool SetRowIndex(int row) => m_matrix.SetRowIndex(row);

    /// <summary>Selects the next row.</summary>
    public bool SetRowNext() => m_matrix.SetRowNext();

    /// <summary>The number of rows.</summary>
    public int GetRowCount() => m_matrix.GetRowCount();

    /// <summary>The current row index.</summary>
    public int GetRowIndex() => m_matrix.GetRowIndex();

    /// <summary>Whether a row is a function row.</summary>
    public bool IsFunctionRow(int row) => m_functionRows.Contains(row);

    /// <summary>Whether the current row is a function row.</summary>
    public bool IsFunctionRow() => m_functionRows.Contains(m_matrix.GetRowIndex());

    /// <summary>Whether the current row contains a page break.</summary>
    public bool IsPageBreak()
    {
        // Page break requires function and meta data.
        var nodes = m_matrix.GetRowData();
        if (IsFunctionRow() && nodes is not null)
        {
            foreach (var o in nodes)
            {
                if (o is PrintDataElement pde && pde.IsPageBreak())
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Sets whether level numbers are added to rows.</summary>
    public void SetHasLevelNo(bool hasLevelNo) => m_hasLevelNo = hasLevelNo;

    /// <summary>Whether level numbers are added to rows.</summary>
    public bool HasLevelNo() => m_hasLevelNo;

    /// <summary>The line level number of the current row.</summary>
    public int GetLineLevelNo()
    {
        var nodes = m_matrix.GetRowData();
        if (nodes is null || !m_hasLevelNo)
        {
            return 0;
        }

        foreach (var o in nodes)
        {
            if (o is PrintDataElement pde && LEVEL_NO.Equals(pde.GetColumnName()))
            {
                return Convert.ToInt32(pde.GetValue());
            }
        }

        return 0;
    }

    /// <summary>Appends nested print data to the current row.</summary>
    public void AddNode(PrintData? parent)
    {
        if (parent is null)
        {
            throw new ArgumentException("Parent cannot be null");
        }

        var nodes = m_matrix.GetRowData();
        if (nodes is null)
        {
            nodes = [];
            AddRow(false, 0, nodes);
        }

        nodes.Add(parent);
    }

    /// <summary>Appends a data element to the current row.</summary>
    public void AddNode(PrintDataElement? node)
    {
        if (node is null)
        {
            throw new ArgumentException("Node cannot be null");
        }

        var nodes = m_matrix.GetRowData();
        if (nodes is null)
        {
            nodes = [];
            AddRow(false, 0, nodes);
        }

        nodes.Add(node);
    }

    /// <summary>Appends a plain string node to the current row.</summary>
    public void AddNode(string? s)
    {
        if (s is null)
        {
            return;
        }

        var nodes = m_matrix.GetRowData();
        if (nodes is null)
        {
            nodes = [];
            AddRow(false, 0, nodes);
        }

        nodes.Add(s);
    }

    /// <summary>The node at an index, or <see langword="null"/>.</summary>
    public object? GetNode(int index)
    {
        var nodes = m_matrix.GetRowData();
        if (nodes is null || index < 0 || index >= nodes.Count)
        {
            return null;
        }

        return nodes[index];
    }

    /// <summary>The node with a column name, or <see langword="null"/>.</summary>
    public object? GetNode(string? name)
    {
        var index = GetIndex(name);
        return index < 0 ? null : m_matrix.GetRowData()![index];
    }

    /// <summary>The node of a column id, or <see langword="null"/>.</summary>
    public object? GetNode(int? adColumnId)
    {
        var index = GetIndex(adColumnId ?? 0);
        return index < 0 ? null : m_matrix.GetRowData()![index];
    }

    /// <summary>The primary-key element of the current row, or <see langword="null"/>.</summary>
    public PrintDataElement? GetPKey()
    {
        var nodes = m_matrix.GetRowData();
        if (nodes is null)
        {
            return null;
        }

        foreach (var o in nodes)
        {
            if (o is PrintDataElement pde && pde.IsPKey())
            {
                return pde;
            }
        }

        return null;
    }

    /// <summary>The index of a column name in the current row, or -1.</summary>
    public int GetIndex(string? columnName)
    {
        var nodes = m_matrix.GetRowData();
        if (nodes is null)
        {
            return -1;
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            var o = nodes[i];
            if (o is PrintDataElement pde)
            {
                if (columnName is not null && columnName.Equals(pde.GetColumnName()))
                {
                    return i;
                }
            }
            else if (o is PrintData pd)
            {
                if (columnName is not null && columnName.Equals(pd.GetName()))
                {
                    return i;
                }
            }
            else if (o is string)
            {
                return i;
            }
            else if (o is not null)
            {
                Log.Log(LogLevel.Severe, "Element not PrintData(Element) " + o.GetType().FullName);
            }
        }

        // As data is stored sparse, there might be lots of NULL values.
        return -1;
    }

    /// <summary>The index of a column id in the current row, or -1.</summary>
    public int GetIndex(int adColumnId)
    {
        if (m_columnInfo is null)
        {
            return -1;
        }

        foreach (var info in m_columnInfo)
        {
            if (info.GetAD_Column_ID() == adColumnId)
            {
                return GetIndex(info.GetColumnName());
            }
        }

        Log.Log(LogLevel.Severe, "Column not found - AD_Column_ID=" + adColumnId);
        return -1;
    }

    /// <summary>Dumps the whole print data to the log.</summary>
    public void Dump() => DumpInternal(this);

    /// <summary>Dumps the header to the log.</summary>
    public void DumpHeader() => DumpHeaderInternal(this);

    /// <summary>Dumps the current row to the log.</summary>
    public void DumpCurrentRow() => DumpRow(this, m_matrix.GetRowIndex());

    private static void DumpInternal(PrintData pd)
    {
        DumpHeaderInternal(pd);
        for (var i = 0; i < pd.GetRowCount(); i++)
        {
            DumpRow(pd, i);
        }
    }

    private static void DumpHeaderInternal(PrintData pd)
    {
        Log.Info(pd.ToString());
        var columnInfo = pd.GetColumnInfo();
        if (columnInfo is not null)
        {
            for (var i = 0; i < columnInfo.Length; i++)
            {
                Log.Config(i + ": " + columnInfo[i]);
            }
        }
    }

    private static void DumpRow(PrintData pd, int row)
    {
        var savedRow = pd.GetRowIndex();
        if (!pd.SetRowIndex(row))
        {
            return;
        }

        var nodes = pd.m_matrix.GetRowData();
        if (nodes is not null)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                Log.Info(row + " - " + i + ": " + nodes[i]);
            }
        }

        pd.SetRowIndex(savedRow);
    }

    /// <summary>The report line of the current row, or <see langword="null"/>.</summary>
    public MReportLine? GetMReportLine()
    {
        var nodes = m_matrix.GetRowData();
        if (nodes is null || !m_hasLevelNo)
        {
            return null;
        }

        foreach (var o in nodes)
        {
            if (o is PrintDataElement pde && "PA_ReportLine_ID".Equals(pde.GetColumnName()))
            {
                var id = Convert.ToInt32(pde.GetValue());
                if (id > 0)
                {
                    return new MReportLine(m_ctx, id, null);
                }
            }
        }

        return null;
    }

    /// <summary>Adds a row and its report line id.</summary>
    public void AddRow(bool functionRow, int levelNo, int reportLineId)
    {
        AddRow(functionRow, levelNo);
        if (m_hasLevelNo && reportLineId != 0)
        {
            AddNode(new PrintDataElement("PA_ReportLine_ID", reportLineId, DisplayType.Integer, null));
        }
    }
}

/// <summary>
/// Print data — part B (XML document creation and parsing).
/// Port of <c>org.compiere.print.PrintData</c>.
/// </summary>
/// <remarks>
/// Java uses DOM (<c>DocumentBuilderFactory</c>) to build and <c>Transformer</c> to write the document, and SAX to read it.
/// The port uses <see cref="XDocument"/>/<see cref="System.Xml.XmlWriter"/> and parses through
/// <see cref="PrintDataHandler"/>. The document comment uses a fixed banner because <c>org.compiere.Adempiere</c>
/// (the bootstrap class providing <c>getSummaryAscii</c>) is not ported.
/// </remarks>
public partial class PrintData
{
    private const string DocumentComment = "Adempiere PrintData";

    /// <summary>The XML document for this print data.</summary>
    public XDocument GetDocument()
    {
        var document = new XDocument(new XComment(DocumentComment));
        // Root.
        var root = new XElement(XML_TAG,
            new XAttribute(XML_ATTRIBUTE_NAME, GetName()),
            new XAttribute(XML_ATTRIBUTE_COUNT, GetRowCount().ToString()));
        document.Add(root);
        ProcessXml(this, root);
        return document;
    }

    private static void ProcessXml(PrintData pd, XElement root)
    {
        for (var r = 0; r < pd.GetRowCount(); r++)
        {
            pd.SetRowIndex(r);
            var row = new XElement(XML_ROW_TAG, new XAttribute(XML_ATTRIBUTE_NO, r.ToString()));
            if (pd.IsFunctionRow())
            {
                row.Add(new XAttribute(XML_ATTRIBUTE_FUNCTION_ROW, "yes"));
            }

            root.Add(row);
            //
            for (var i = 0; i < pd.GetNodeCount(); i++)
            {
                var o = pd.GetNode(i);
                if (o is PrintData pdX)
                {
                    var element = new XElement(XML_TAG,
                        new XAttribute(XML_ATTRIBUTE_NAME, pdX.GetName()),
                        new XAttribute(XML_ATTRIBUTE_COUNT, pdX.GetRowCount().ToString()));
                    row.Add(element);
                    ProcessXml(pdX, element); // recursive call
                }
                else if (o is PrintDataElement pde)
                {
                    if (!pde.IsNull())
                    {
                        var element = new XElement(PrintDataElement.XML_TAG,
                            new XAttribute(PrintDataElement.XML_ATTRIBUTE_NAME, pde.GetColumnName()));
                        if (pde.HasKey())
                        {
                            element.Add(new XAttribute(PrintDataElement.XML_ATTRIBUTE_KEY, pde.GetValueKey()));
                        }

                        element.Add(new XText(pde.GetValueDisplay(Env.GetLanguage(Env.GetCtx())))); // not formatted
                        row.Add(element);
                    }
                }
                else if (o is not null)
                {
                    Log.Log(LogLevel.Severe, "Element not PrintData(Element) " + o.GetType().FullName);
                }
            }
        }
    }

    /// <summary>Writes the document to a stream.</summary>
    public bool CreateXML(Stream result)
    {
        try
        {
            var settings = new System.Xml.XmlWriterSettings { Encoding = System.Text.Encoding.UTF8, Indent = true };
            using var writer = System.Xml.XmlWriter.Create(result, settings);
            GetDocument().Save(writer);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "(StreamResult)", e);
            return false;
        }

        return true;
    }

    /// <summary>Writes the document to a file.</summary>
    public bool CreateXML(string fileName)
    {
        try
        {
            var file = new FileInfo(fileName);
            using var stream = file.Create();
            CreateXML(stream);
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "(file)", e);
            return false;
        }

        return true;
    }

    /// <summary>Reads print data from an XML file.</summary>
    public static PrintData? ParseXML(IDictionary<string, object?> ctx, FileInfo input)
    {
        Log.Config(input.ToString());
        try
        {
            var handler = new PrintDataHandler(ctx);
            handler.Parse(input);
            return handler.GetPrintData();
        }
        catch (Exception e)
        {
            Log.Log(LogLevel.Severe, "", e);
        }

        return null;
    }
}
