namespace Compiere.Print;

/// <summary>
/// Extension contract for HTML report output: CSS/script resources, a class prefix and row/cell hooks that a
/// deployment-specific component can add to an HTML report.
/// Port of <c>org.compiere.print.IHTMLExtension</c> (37 Java lines), with the ECS element types documented as a gap.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation);
/// the Java file is <c>org/compiere/print/IHTMLExtension.java</c> (there is no
/// <c>org/adempiere/legacy/apache/ecs/IHTMLExtension.java</c> — this interface only *uses* the ECS package), so the C#
/// namespace is <c>Compiere.Print</c> and the eventual home is
/// <c>Compiere\Print\IHTMLExtension.cs</c>.</para>
/// <para><b>Documented gap — ECS (<c>org.adempiere.legacy.apache.ecs</c>) is not ported.</b> Two of the six Java members
/// are typed with the bundled Apache-ECS fork: <c>ConcreteElement</c> (<c>org.adempiere.legacy.apache.ecs.ConcreteElement</c>)
/// and the anchor element <c>a</c> (<c>org.adempiere.legacy.apache.ecs.xhtml.a</c>). That library has no counterpart in
/// this port — the HTML exporter (<c>Adempiere.Spin.Util.ExportFormatHTML</c>) writes HTML as plain strings through a
/// <see cref="System.Text.StringBuilder"/> instead of building an ECS element tree, so there is no element abstraction
/// to name here — and substituting an ECS-free signature would mean inventing that abstraction. Following the house
/// precedent for an absent type in a signature position (<c>MBankStatementMatcher.GetMatcher()</c> returns
/// <see cref="object"/>? for the absent <c>BankStatementMatcherInterface</c>), the ECS-typed parameters are declared
/// <see cref="object"/> — the minimal declaration, keeping the member names, positions and the rest of each signature
/// (including Java's <c>AD_PInstace_ID</c> spelling) intact. When an ECS port or a port-level HTML element abstraction
/// lands, re-type <c>row</c>/<c>columnElement</c>/<c>href</c> accordingly; only these two declarations change.</para>
/// <para><b>Type substitutions</b>: the three Java <c>String</c> getters → <see cref="string"/>? (<c>getClassPrefix</c>,
/// <c>getStyleURL</c> and <c>getScriptURL</c> may all answer <see langword="null"/>: the Java consumer tests them for
/// <see langword="null"/> before use); <c>getComponentId</c> is consumed by string concatenation in Java without a null
/// test → <see cref="string"/>; <c>org.compiere.print.PrintData</c> → <see cref="PrintData"/>,
/// <c>org.compiere.print.PrintDataElement</c> → <see cref="PrintDataElement"/>,
/// <c>org.compiere.print.MPrintFormatItem</c> → <see cref="MPrintFormatItem"/> (all ported in this namespace);
/// <c>int</c> is unchanged.</para>
/// <para><b>Rebase.</b> The Java consumer is <c>org.spin.util.ExportFormatHTML</c> (ported as
/// <c>Adempiere.Spin.Util.ExportFormatHTML</c>), which documents this interface as absent and therefore omits its
/// <c>createHTML(file, onlyTable, IHTMLExtension extension)</c> parameter, the CSS prefix, the style/script head links and
/// the row/cell extension hooks, and <c>org.compiere.print.ReportEngine.createHTML(File, boolean, IHTMLExtension)</c>
/// (also not ported). The four ECS-free members can drive the ported exporter immediately; the two hooks still need the
/// element layer described above, so <c>ExportFormatHTML</c> can be re-based part-ways (parameter type, prefix, style
/// and script URLs, component id) and keeps the hook branch as a documented gap.</para>
/// </remarks>
public interface IHTMLExtension
{
    /// <summary>
    /// Prefix that is added to the CSS class names of the report table and its cells (Java <c>getClassPrefix</c>).
    /// </summary>
    /// <returns>The CSS class prefix, or <see langword="null"/> when no prefix is used.</returns>
    string? GetClassPrefix();

    /// <summary>
    /// URL of the style sheet to link in the report's HTML head (Java <c>getStyleURL</c>).
    /// </summary>
    /// <returns>The style URL, or <see langword="null"/> when no style sheet is linked.</returns>
    string? GetStyleURL();

    /// <summary>
    /// URL of the script to link in the report's HTML head (Java <c>getScriptURL</c>).
    /// </summary>
    /// <returns>The script URL, or <see langword="null"/> when no script is linked.</returns>
    string? GetScriptURL();

    /// <summary>
    /// Extends a report row element (Java <c>extendRowElement(ConcreteElement row, PrintData printData)</c>).
    /// </summary>
    /// <param name="row">The ECS row element — Java <c>ConcreteElement</c>; see the type remarks.</param>
    /// <param name="printData">The print data of the report.</param>
    void ExtendRowElement(object row, PrintData printData);

    /// <summary>
    /// Extends the ID column cell of a report row (Java
    /// <c>extendIDColumn(int row, ConcreteElement columnElement, a href, PrintDataElement dataElement, MPrintFormatItem pfi, int AD_PInstace_ID)</c>).
    /// </summary>
    /// <param name="row">The row index.</param>
    /// <param name="columnElement">The ECS cell element — Java <c>ConcreteElement</c>; see the type remarks.</param>
    /// <param name="href">The ECS anchor element — Java <c>org.adempiere.legacy.apache.ecs.xhtml.a</c>; see the type
    /// remarks.</param>
    /// <param name="dataElement">The print data element of the ID column.</param>
    /// <param name="pfi">The print format item of the ID column.</param>
    /// <param name="AD_PInstace_ID">The print instance id (Java spelling of the parameter name).</param>
    void ExtendIDColumn(int row, object columnElement, object href, PrintDataElement dataElement, MPrintFormatItem pfi,
        int AD_PInstace_ID);

    /// <summary>
    /// Component id of the extension, used to build the zoom handler of the report links (Java <c>getComponentId</c>).
    /// </summary>
    /// <returns>The component id.</returns>
    string GetComponentId();
}
