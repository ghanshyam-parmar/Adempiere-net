using Compiere.Model;
using Compiere.Print;
using Compiere.Util;

namespace Adempiere.Spin.Util;

/// <summary>
/// Resolves the dynamic report-export handler class from the report view's <c>Classname</c> and delegates to it.
/// Port of <c>org.spin.util.ReportExportHandler</c>.
/// </summary>
/// <remarks>
/// <para><b>Documented substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of
/// <see cref="string"/>/<see cref="object"/>; <c>java.io.File</c> → <see cref="FileInfo"/>;
/// <c>java.util.List</c> → <see cref="List{T}"/>; <c>java.util.logging.Level</c> →
/// <see cref="LogLevel"/>.</item>
/// <item><b>Reflection gap (precise)</b>: Java's <c>Class.forName(className)</c> resolves the Java FQN stored in
/// <c>AD_ReportView.Classname</c>. The port uses <see cref="Type.GetType(string)"/> (the equivalent, as in
/// <c>AppSupportHandler</c>), so <c>Classname</c> must hold a <b>.NET</b> type name (namespace-qualified, or
/// assembly-qualified for types outside this assembly). A Java FQN simply does not resolve and the standard
/// <see cref="ReportExport"/> is used, exactly Java's "class not found" path. Java's
/// <c>clazz.getDeclaredConstructor(new Class[]{Properties.class, ReportEngine.class})</c> →
/// <see cref="Type.GetConstructor(Type[])"/> with <see cref="IDictionary{TKey,TValue}"/> of string/object and
/// <see cref="ReportEngine"/>; <c>constructor.newInstance(...)</c> → <see cref="System.Reflection.ConstructorInfo.Invoke(object?[])"/>.
/// A missing constructor maps Java's <c>NoSuchMethodException</c> to <see cref="MissingMethodException"/>, and a
/// result that is not a <see cref="ReportExport"/> maps <c>ClassCastException</c> to
/// <see cref="InvalidCastException"/>; both are caught by the same catch block as Java.</item>
/// <item><c>MReportView.get(ctx, id)</c> → <see cref="MReportView.Get"/> (nullable, as Java can return
/// <see langword="null"/>); <c>getAD_ReportView_ID()</c> → <see cref="MReportView.AD_ReportView_ID"/>;
/// <c>getClassname()</c> → <see cref="MReportView.Classname"/>.</item>
/// <item><c>CLogger.fine/severe/finest/warning</c> → <see cref="CLogger.Fine"/>/<see cref="CLogger.Severe"/>/
/// <see cref="CLogger.Finest"/>/<see cref="CLogger.Warning"/>; <c>log(Level.INFO, ...)</c> →
/// <see cref="CLogger.Log(LogLevel,string)"/>.</item>
/// <item><c>String.equals</c> → <see cref="string.Equals(string?, string?, StringComparison)"/> with the ordinal
/// comparison. <c>getExportFormatList()</c> is nullable in the port (Java returns <see langword="null"/> when the
/// delegate is missing); the Java call sites that already dereference the delegate use the null-forgiving operator,
/// which reproduces Java's <c>NullPointerException</c> behaviour when the delegate is absent.</item>
/// <item>The field <c>ctx</c> is a <see cref="IDictionary{TKey,TValue}"/> (Java's <c>Properties</c>) and is never
/// mutated here; <c>reportView</c>/<c>reportEngine</c> stay nullable because both Java constructors accept
/// <see langword="null"/> (and the second constructor leaves the engine unset).</item>
/// </list>
/// </remarks>
public class ReportExportHandler
{
    /// <summary>Report view.</summary>
    private readonly MReportView? reportView;

    /// <summary>Report engine.</summary>
    private readonly ReportEngine? reportEngine;

    /// <summary>Context.</summary>
    private readonly IDictionary<string, object?> ctx;

    /// <summary>Report export.</summary>
    private ReportExport? reportExport;

    /// <summary>Static logger.</summary>
    private static readonly CLogger log = CLogger.GetCLogger(typeof(ReportExportHandler));

    /// <summary>Last message.</summary>
    private string? lastMessage;

    /// <summary>
    /// Creates a handler for a report engine, resolving the report view from its print format.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reportEngine">Report engine.</param>
    public ReportExportHandler(IDictionary<string, object?> ctx, ReportEngine reportEngine)
    {
        this.ctx = ctx;
        this.reportEngine = reportEngine;
        reportView = MReportView.Get(ctx, reportEngine.GetPrintFormat().AD_ReportView_ID);
        //	Load class
        Load();
    }

    /// <summary>
    /// Creates a handler from a report view.
    /// </summary>
    /// <param name="ctx">Context.</param>
    /// <param name="reportView">Report view.</param>
    public ReportExportHandler(IDictionary<string, object?> ctx, MReportView? reportView)
    {
        this.ctx = ctx;
        this.reportView = reportView;
        //	Load class
        Load();
    }

    /// <summary>
    /// Gets the handler class from the report view's class name, used for the handler.
    /// </summary>
    /// <returns>The handler class, or <see langword="null"/> when none is configured or found.</returns>
    private Type? GetHandlerClass()
    {
        if (reportView is null
            || reportView.AD_ReportView_ID <= 0)
        {
            return null;
        }

        var className = reportView.Classname;
        //	Validate null values
        if (global::Compiere.Util.Util.IsEmpty(className))
        {
            return null;
        }

        try
        {
            //	Java's Class.forName throws ClassNotFoundException; Type.GetType answers null for an unknown name.
            var clazz = global::Adempiere.Util.JavaClassNameMapper.Resolve(className!);
            if (clazz is not null)
            {
                //	Make sure that it is a PO class: walk the superclass chain (the exact Java loop).
                var superClazz = clazz.BaseType;
                //	Validate super class
                while (superClazz is not null)
                {
                    if (superClazz == typeof(ReportExport))
                    {
                        log.Fine("Use: " + className);
                        return clazz;
                    }

                    //	Get Super Class
                    superClazz = superClazz.BaseType;
                }
            }
        }
        catch (Exception e)
        {
            log.Severe(e.Message);
        }

        //	
        log.Finest("Not found: " + className);
        return null;
    } //	getHandlerClass

    /// <summary>
    /// Loads the default class.
    /// </summary>
    private void Load()
    {
        //	Get class from parent
        var clazz = GetHandlerClass();
        //	Not yet implemented
        if (clazz is null)
        {
            log.Log(LogLevel.Info, "Using Standard Report Export");
            reportExport = new ReportExport(ctx, reportEngine);
            return;
        }

        //	
        try
        {
            var constructor = clazz.GetConstructor([typeof(IDictionary<string, object?>), typeof(ReportEngine)])
                              ?? throw new MissingMethodException("No transaction Constructor for " + clazz);
            //	new instance
            reportExport = (ReportExport)constructor.Invoke([ctx, reportEngine]);
        }
        catch (Exception e)
        {
            var msg = e.Message;
            if (msg is null)
            {
                msg = e.ToString();
            }

            log.Warning("No transaction Constructor for " + clazz + " (" + msg + ")");
        }
    }

    /// <summary>
    /// Gets the export format list.
    /// </summary>
    /// <returns>The list, or <see langword="null"/> when no report export is loaded.</returns>
    public List<AbstractExportFormat>? GetExportFormatList()
    {
        if (reportExport is null)
        {
            return null;
        }

        //	
        return reportExport.GetExportFormatList();
    }

    /// <summary>
    /// Exports to a file.
    /// </summary>
    /// <param name="exportName">Exporter name.</param>
    /// <param name="file">Target file.</param>
    /// <returns><see langword="true"/> when the export succeeded.</returns>
    [Obsolete("Use ExportTo instead.")]
    public bool ExportToFile(string exportName, FileInfo file) => ExportTo(exportName, file);

    /// <summary>
    /// Exports to a service or file based on the exporter's default action.
    /// </summary>
    /// <param name="exportName">Exporter name.</param>
    /// <param name="file">Target file.</param>
    /// <returns><see langword="true"/> when the export succeeded.</returns>
    public bool ExportTo(string exportName, FileInfo file)
    {
        if (reportExport is null)
        {
            return false;
        }

        var result = false;
        //	
        foreach (var exporter in GetExportFormatList()!)
        {
            if (string.Equals(exporter.GetName(), exportName, StringComparison.Ordinal))
            {
                result = exporter.ExportTo(file);
                lastMessage = exporter.GetMessage();
            }
        }

        //	Default
        return result;
    }

    /// <summary>
    /// Gets the exporter for a name.
    /// </summary>
    /// <param name="exportName">Exporter name.</param>
    /// <returns>The exporter, or <see langword="null"/>.</returns>
    public AbstractExportFormat? GetExporter(string exportName)
    {
        foreach (var exporter in GetExportFormatList()!)
        {
            if (string.Equals(exporter.GetName(), exportName, StringComparison.Ordinal))
            {
                return exporter;
            }
        }

        //	Default
        return null;
    }

    /// <summary>
    /// Gets the exporter for an extension.
    /// </summary>
    /// <param name="exportExtension">File extension, without a dot.</param>
    /// <returns>The exporter, or <see langword="null"/>.</returns>
    public AbstractExportFormat? GetExporterFromExtension(string exportExtension)
    {
        foreach (var exporter in GetExportFormatList()!)
        {
            if (string.Equals(exporter.GetExtension(), exportExtension, StringComparison.Ordinal))
            {
                return exporter;
            }
        }

        //	Default
        return null;
    }

    /// <summary>
    /// Gets the last message.
    /// </summary>
    /// <returns>The last exporter message, or <see langword="null"/>.</returns>
    public string? GetLastMessage() => lastMessage;
} //	ReportExportHandler
