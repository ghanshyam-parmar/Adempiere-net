using System.Text;
using Adempiere.Exceptions;
using Adempiere.Util;
using Compiere.Impexp;
using Compiere.Util;

namespace Adempiere.Controller;

/// <summary>
/// Controller of the file-import form: it loads a text file or a data connection into the import format, previews the first
/// lines and writes the imported rows to the database. Port of <c>org.adempiere.controller.FileImportController</c>.
/// </summary>
/// <remarks>
/// <para>The MVC split is kept: the view implements the abstract render hooks (<see cref="SetBusy"/>,
/// <see cref="ClearView"/>, <see cref="FillView"/>, …) and the controller does the file/format work, exactly as Java.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.io.InputStream</c> → <see cref="Stream"/>; <c>java.io.BufferedReader</c> +
/// <c>java.io.InputStreamReader</c> → <see cref="StreamReader"/> with the buffer size <c>10240</c> and the <c>Encoding</c>
/// that replaces <c>java.nio.charset.Charset</c> (<see cref="SetCharset"/>). As in Java, a
/// <see langword="null"/> charset makes the reader constructor throw; that exception is caught by the same
/// <c>catch (Exception)</c> and logged, so the behaviour matches Java's <c>NullPointerException</c> path.</item>
/// <item><c>java.util.ArrayList&lt;String&gt;</c> → <see cref="List{T}"/>; <c>java.util.List&lt;String&gt;</c> →
/// <see cref="IList{T}"/>.</item>
/// <item><c>java.lang.reflect.Constructor</c> + <c>newInstance(Properties)</c> → <see cref="Activator.CreateInstance(Type, object[])"/>
/// with the ported context dictionary (<see cref="Env.GetCtx"/>) as the single argument, which is what Java passes as
/// <c>Properties</c>. The class is resolved through <see cref="ImpFormat.GetConnectionClass"/> (already a
/// <see cref="Type"/>).</item>
/// <item><c>AbstractBatchImport.testConnetion()</c> (Java typo) → the ported <see cref="AbstractBatchImport.TestConnection"/>
/// (the port fixes the spelling); <c>getData()</c> → <see cref="AbstractBatchImport.GetData"/>.</item>
/// <item><c>java.util.logging.Level</c> → <see cref="LogLevel"/>; <c>log.info/warning/config/log</c> →
/// <see cref="CLogger.Info"/>/<see cref="CLogger.Warning"/>/<see cref="CLogger.Config"/>/<see cref="CLogger.Log(LogLevel, string, Exception?)"/>.</item>
/// <item><c>cmd_reloadFile()</c>/<c>cmd_process()</c> keep the Java names in PascalCase with the underscore segment
/// (<see cref="Cmd_reloadFile()"/>, <see cref="Cmd_process"/>), the same spelling the port uses for
/// <c>set_Value</c>-style Java names.</item>
/// <item><c>format</c> stays uninitialised (<see langword="null"/>) until <see cref="LoadFormat"/>; the Java code
/// dereferences it in <see cref="GetRow"/>, <see cref="ParseLine"/>, <see cref="IsFromConnection"/> and the other format
/// accessors, so the port keeps that shape and uses the null-forgiving operator there (Java's
/// <c>NullPointerException</c> is the .NET <see cref="NullReferenceException"/>).</item>
/// <item><c>readData</c>'s <c>if (data == null) return;</c> is dead code in Java (the field is assigned at declaration);
/// the port drops the unreachable test and records it here.</item>
/// <item><c>AdempiereException</c> → the ported <see cref="AdempiereException"/>; the checked-exception clause disappears
/// because .NET has no checked exceptions, while the throw itself is kept.</item>
/// </list>
/// </remarks>
public abstract class FileImportController
{
    /// <summary>Number of lines that are loaded into the preview (Java <c>MAX_LOADED_LINES</c>).</summary>
    private const int MaxLoadedLines = 100;

    /// <summary>Number of preview lines shown (Java <c>MAX_SHOWN_LINES</c>).</summary>
    public const int MAX_SHOWN_LINES = 10;

    /// <summary>Marker for "no import format selected" (Java <c>s_none</c>).</summary>
    public const string s_none = "----"; //	no format indicator

    /// <summary>Logger (Java <c>log</c>).</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(FileImportController));

    /// <summary>Window number (Java <c>windowNo</c>).</summary>
    private int windowNo;

    /// <summary>The loaded lines (Java <c>data</c>).</summary>
    private readonly List<string> data = new();

    /// <summary>The import format (Java <c>format</c>).</summary>
    private ImpFormat? format;

    /// <summary>The number of imported records (Java <c>record</c>).</summary>
    private int record = -1;

    /// <summary>The charset used to read the file (Java <c>charset</c>).</summary>
    private Encoding? charset;

    /// <summary>The last loaded input stream (Java <c>inputStream</c>).</summary>
    private Stream? inputStream;

    /// <summary>Initialises the panel (Java <c>init</c>).</summary>
    /// <param name="windowNo">the window number.</param>
    public void Init(int windowNo)
    {
        log.Info("");
        this.windowNo = windowNo;
    }

    /// <summary>Locks the view while a load runs (Java <c>setBusy</c>).</summary>
    /// <param name="busy">whether the view is busy.</param>
    public abstract void SetBusy(bool busy);

    /// <summary>Clears the view (Java <c>clearView</c>).</summary>
    public abstract void ClearView();

    /// <summary>Clears the preview (Java <c>clearPreview</c>).</summary>
    public abstract void ClearPreview();

    /// <summary>Fills the view (Java <c>fillView</c>).</summary>
    public abstract void FillView();

    /// <summary>Fills the info view (Java <c>fillInfoView</c>).</summary>
    public abstract void FillInfoView();

    /// <summary>Appends one line to the view (Java <c>addLine</c>).</summary>
    /// <param name="line">the line text.</param>
    public abstract void AddLine(string line);

    /// <summary>Sets the charset used to read the file (Java <c>setCharset</c>).</summary>
    /// <param name="charset">the encoding, or <see langword="null"/> to keep the current one.</param>
    public void SetCharset(Encoding? charset) => this.charset = charset;

    /// <summary>The window number (Java <c>getWindowNo</c>).</summary>
    /// <returns>the window number.</returns>
    public int GetWindowNo() => windowNo;

    /// <summary>The number of imported records (Java <c>getRecordNo</c>).</summary>
    /// <returns>the record count.</returns>
    public int GetRecordNo() => record;

    /// <summary>Adds to the number of imported records (Java <c>addRecordNo</c>).</summary>
    /// <param name="recordToAdded">the number of records to add.</param>
    public void AddRecordNo(int recordToAdded) => record += recordToAdded;

    /// <summary>Sets the number of imported records (Java <c>setRecordNo</c>).</summary>
    /// <param name="record">the record count.</param>
    public void SetRecordNo(int record) => this.record = record;

    /// <summary>One import-format row (Java <c>getRow</c>).</summary>
    /// <param name="index">the row index.</param>
    /// <returns>the row, or <see langword="null"/> when the index is out of range.</returns>
    public ImpFormatRow? GetRow(int index)
    {
        if (GetRowCount() - 1 >= index)
        {
            return format!.GetRow(index);
        }

        return null;
    }

    /// <summary>Reads the data from the external connection named by the format (Java <c>readFromConnection</c>).</summary>
    public void ReadFromConnection()
    {
        ClearView();
        if (format is null)
        {
            return;
        }

        SetBusy(true);
        //	Connection class
        AbstractBatchImport? connectionDataLoader = null;
        //	Get class from parent
        var clazz = format.GetConnectionClass();
        //	Not yet implemented
        if (clazz is null)
        {
            log.Log(LogLevel.Info, "Using GenericDeviceHandler");
            //	Java returns here without releasing the busy state; the behaviour is preserved.
            return;
        }

        //
        try
        {
            //	new instance
            connectionDataLoader = (AbstractBatchImport?)Activator.CreateInstance(clazz, new object?[] { Env.GetCtx() });
            //	Get data
            var error = connectionDataLoader?.TestConnection();
            if (error is not null)
            {
                log.Warning("Connection error " + clazz + " (" + error + ")");
                return;
            }

            //
            ReadData(connectionDataLoader!.GetData());
        }
        catch (Exception e)
        {
            string? msg = e.Message;
            if (msg is null)
            {
                msg = e.ToString();
            }

            log.Warning("No transaction Constructor for " + clazz + " (" + msg + ")");
        }

        //	Update
        FillView();
        SetBusy(false);
    }

    /// <summary>Replaces the data with the rows read from a connection (Java <c>readData</c>).</summary>
    /// <param name="externalData">the rows read from the connection.</param>
    private void ReadData(IList<string>? externalData)
    {
        //	
        data.Clear();
        ClearView();
        foreach (var line in externalData!)
        {
            data.Add(line);
            if (data.Count <= MaxLoadedLines)
            {
                AddLine(line);
                AddLine("\n");
            }
        }

        var index = 1; //	second line as first may be heading
        if (data.Count == 1)
        {
            index = 0;
        }

        var length = 0;
        if (data.Count > 0)
        {
            length = data[index].Length;
        }

        FillView();
        SetBusy(false);
        log.Config("Records=" + data.Count
                                + ", Length=" + length);
    }

    /// <summary>Reloads the last file (Java <c>cmd_reloadFile()</c>).</summary>
    public void Cmd_reloadFile()
    {
        if (inputStream is null)
        {
            return;
        }

        //	Reload
        Cmd_reloadFile(inputStream);
    }

    /// <summary>Loads the file from the given stream (Java <c>cmd_reloadFile(InputStream)</c>).</summary>
    /// <param name="inputStream">the stream to read, or <see langword="null"/> to do nothing.</param>
    public void Cmd_reloadFile(Stream? inputStream)
    {
        this.inputStream = inputStream;
        if (inputStream is null)
        {
            return;
        }

        SetBusy(true);
        data.Clear();
        ClearView();
        try
        {
            //  see NaturalAccountMap
            using var reader = new StreamReader(inputStream, charset!, detectEncodingFromByteOrderMarks: false,
                bufferSize: 10240);
            //	not safe see p108 Network pgm
            var s = reader.ReadLine();
            while (s is not null)
            {
                data.Add(s);
                if (data.Count <= MaxLoadedLines)
                {
                    AddLine(s);
                    AddLine("\n");
                }

                s = reader.ReadLine();
            }
        }
        catch (Exception e)
        {
            log.Log(LogLevel.Severe, "", e);
        }

        var index = 1; //	second line as first may be heading
        if (data.Count == 1)
        {
            index = 0;
        }

        var length = 0;
        if (data.Count > 0)
        {
            length = data[index].Length;
        }

        FillView();
        SetBusy(false);
        log.Config("Records=" + data.Count
                                + ", Length=" + length);
    }

    /// <summary>The number of loaded lines (Java <c>getDataSize</c>).</summary>
    /// <returns>the line count.</returns>
    public int GetDataSize() => data.Count;

    /// <summary>The number of import-format rows (Java <c>getRowCount</c>).</summary>
    /// <returns>the row count, or <c>0</c> when no format is loaded.</returns>
    public int GetRowCount() => format?.GetRowCount() ?? 0;

    /// <summary>The length of one loaded line (Java <c>getRecordLength</c>).</summary>
    /// <param name="index">the line index.</param>
    /// <returns>the length, or <c>0</c> when the index is out of range.</returns>
    public int GetRecordLength(int index)
    {
        if (GetDataSize() - 1 >= index)
        {
            return data[index].Length;
        }

        //	
        return 0;
    }

    /// <summary>Parses one loaded line with the import format (Java <c>parseLine</c>).</summary>
    /// <param name="index">the line index.</param>
    /// <returns>the parsed fields.</returns>
    public string[] ParseLine(int index) => format!.ParseLine(data[index], false, true, false);

    /// <summary>Loads the import format by name (Java <c>loadFormat</c>).</summary>
    /// <param name="impFormat">the import-format name.</param>
    /// <returns><c>"FileImportNoFormat"</c> when the format does not exist, otherwise <see langword="null"/>.</returns>
    public string? LoadFormat(string? impFormat)
    {
        format = ImpFormat.Load(impFormat);
        if (format is null)
        {
            return "FileImportNoFormat";
        }

        //	Default return
        return null;
    }

    /// <summary>Whether the format is fed by a connection (Java <c>isFromConnection</c>).</summary>
    /// <returns>the flag.</returns>
    public bool IsFromConnection() => format!.IsFromConnection();

    /// <summary>Imports every loaded line into the database (Java <c>cmd_process</c>).</summary>
    /// <returns>the <c>@FileImportR/I@ (rows / imported#)</c> result message.</returns>
    /// <exception cref="AdempiereException">when no import format is loaded.</exception>
    public string Cmd_process()
    {
        if (format is null)
        {
            throw new AdempiereException("FileImportNoFormat");
        }

        log.Config(format.GetName() ?? "");

        //	For all rows - update/insert DB table
        var row = 0;
        var imported = 0;
        foreach (var line in data)
        {
            row++;
            if (format.UpdateDB(Env.GetCtx(), line, null))
            {
                imported++;
            }
        }

        //	Clear
        data.Clear();
        //
        return "@FileImportR/I@ (" + row + " / " + imported + "#)";
    }
}
