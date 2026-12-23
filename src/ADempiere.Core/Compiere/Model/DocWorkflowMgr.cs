namespace Compiere.Model;

/// <summary>
/// Document value workflow manager.
/// Line-for-line port of <c>org.compiere.model.DocWorkflowMgr</c> (34 Java lines); Java package
/// <c>org.compiere.model</c> -&gt; C# namespace <see cref="Compiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Stage17</c>; <c>ADempiere.Core.csproj</c> excludes the
/// <c>Stage*</c> folders from compilation, so this file is staged rather than built.</para>
/// <para>No Java type needs substituting: <c>boolean</c> -&gt; <see cref="bool"/>, <c>int</c> -&gt;
/// <see cref="int"/>, <c>PO</c> -&gt; <see cref="PO"/> (same namespace). Java method name
/// <c>process</c> is kept PascalCased as <c>Process</c>, matching the other ported contracts.</para>
/// </remarks>
public interface DocWorkflowMgr
{
    /// <summary>Process document value workflow.</summary>
    /// <param name="document">document.</param>
    /// <param name="AD_Table_ID">table.</param>
    /// <returns>true if workflow started.</returns>
    bool Process(PO document, int AD_Table_ID);
}
