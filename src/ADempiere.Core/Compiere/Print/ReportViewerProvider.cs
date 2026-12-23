namespace Compiere.Print;

/// <summary>
/// Contract for a component that opens a report in a viewer (the Swing client, the JasperReports client plug-in,
/// ...).
/// Port of <c>org.compiere.print.ReportViewerProvider</c> (37 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.compiere.print</c> → C# namespace <c>Compiere.Print</c>, so its eventual home is
/// <c>Compiere\Print\ReportViewerProvider.cs</c>.</para>
/// <para><b>Documented gap — the viewer layer is not ported, and this source tree has no Java implementation of the
/// interface either.</b> In the Java tree, <c>base/src</c> contains <b>no</b> reference to
/// <c>ReportViewerProvider</c> other than its own declaration; the implementations and call sites live in the client
/// module (<c>org.compiere.print.SwingViewerProvider</c>, <c>org.compiere.print.ReportCtl</c>,
/// <c>org.adempiere.Adempiere</c>) and in <c>JasperReports/src/org/compiere/jr/report/ReportStarter.java</c> — Swing /
/// Jasper viewers, which this port does not contain (BR [ 4174 ] removed the Swing report viewer; the interface and its
/// second/third overloads survive only as contract). Consequently the port contains the contract only, exactly as the
/// Java <c>base</c> module does, and no ported class implements or calls it yet.</para>
/// <para><b>Type substitutions</b>:</para>
/// <list type="bullet">
/// <item><c>org.compiere.print.ReportEngine</c> → <see cref="ReportEngine"/> (ported in this namespace).</item>
/// <item><c>java.io.FileInputStream</c> → <see cref="FileStream"/>, the port's standard mapping for
/// <c>FileInputStream</c> (the overload hands an already-opened report file to the viewer).</item>
/// <item><c>java.lang.Object desktop</c> → <see cref="object"/>?: the parameter is the client's desktop/window handle
/// (the Swing implementation passes its <c>java.awt</c> desktop object). <c>java.awt</c> is not ported, so the
/// parameter keeps Java's untyped position — the same substitution the port uses elsewhere for absent UI types — and no
/// <c>java.awt</c>/<c>javax.swing</c> type is referenced.</item>
/// <item>Java's second parameter is literally named <c>string</c> (the report/file identifier); it is renamed
/// <c>reportFileName</c> here because <c>string</c> is a C# keyword. Position and type are unchanged.</item>
/// </list>
/// <para><b>No Java member is omitted.</b> The interface declares the three overloads above and no fields;
/// <c>serialVersionUID</c> does not exist in the Java source.</para>
/// </remarks>
public interface ReportViewerProvider
{
    /// <summary>
    /// Opens the given report in a viewer (Java <c>openViewer(ReportEngine re)</c>).
    /// </summary>
    /// <param name="re">The report engine holding the report.</param>
    void OpenViewer(ReportEngine re);

    /// <summary>
    /// Opens the given report file in a viewer (Java
    /// <c>openViewer(String string, FileInputStream fileInputStream)</c>).
    /// </summary>
    /// <param name="reportFileName">The report/file identifier (Java's parameter is named <c>string</c>).</param>
    /// <param name="fileInputStream">Stream over the report file.</param>
    void OpenViewer(string reportFileName, FileStream fileInputStream);

    /// <summary>
    /// Opens the given report in a viewer bound to the given desktop/window handle (Java
    /// <c>openViewer(ReportEngine re, Object desktop)</c>).
    /// </summary>
    /// <param name="re">The report engine holding the report.</param>
    /// <param name="desktop">The client desktop/window handle, or <see langword="null"/>; see the type remarks.</param>
    void OpenViewer(ReportEngine re, object? desktop);
}
