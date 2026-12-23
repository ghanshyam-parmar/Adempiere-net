using System.Text;
using Compiere.Model;

namespace Adempiere.Model;

/// <summary>
/// Factory of zoom information (Advanced Zoom and RelationTypes).
/// Port of <c>org.adempiere.model.ZoomInfoFactory</c> (124 Java lines); Java package
/// <c>org.adempiere.model</c> → C# namespace <see cref="Adempiere.Model"/>.
/// </summary>
/// <remarks>
/// <para><b>Why this file is part of the batch</b>: it is the element type used by
/// <see cref="GenericZoomProvider"/> (the assigned port of <c>org.adempiere.model.GenericZoomProvider</c>). Its nested
/// <see cref="ZoomInfo"/> is the only type <c>GenericZoomProvider.retrieveZoomInfos</c> constructs, so the class cannot be
/// ported without this nested type; it is ported here rather than invented inside the provider.</para>
/// <para><b>Documented gap — the static method <c>retrieveZoomInfos(PO, int)</c> is omitted.</b> Java's body first calls
/// <c>MRelationType.retrieveZoomInfos(po, windowID)</c>, which the ported <see cref="MRelationType"/> does not declare
/// (documented gap in that file: the zoom members were omitted because <c>IZoomProvider</c>/<c>ZoomInfoFactory.ZoomInfo</c>
/// had not been ported when it was written). Now that the interface and this nested type exist, re-adding those
/// <see cref="MRelationType"/> members and this static method completes both sides. The omitted method is the only
/// consumer of the Java static <c>logger</c> field, so the logger is omitted with it. No substitute member is invented;
/// the Java <c>GenericZoomProvider</c> path (the other call in that method) is fully ported in
/// <see cref="GenericZoomProvider"/>.</para>
/// <para><b>Ported member</b>: nested <see cref="ZoomInfo"/> — the three public final fields, the constructor and
/// <c>toString()</c>. Substitutions: <c>StringBuffer</c> → <see cref="StringBuilder"/>; <c>MQuery.getRecordCount()</c> →
/// <see cref="MQuery.GetRecordCount"/>; Java allows a <c>null</c> <c>MQuery</c>/display string, so the nullable types are
/// kept and the Java <c>query == null ? "<no query>" : …</c> branch is reproduced.</para>
/// </remarks>
public class ZoomInfoFactory
{
    /// <summary>
    /// Simple class that contains zoom information; currently used by <c>org.compiere.apps.AZoomAcross</c>
    /// (Java <c>ZoomInfoFactory.ZoomInfo</c>).
    /// </summary>
    public sealed class ZoomInfo
    {
        /// <summary>Display name of the destination (Java <c>destinationDisplay</c>).</summary>
        public readonly string? destinationDisplay;

        /// <summary>Query of the zoom target (Java <c>query</c>).</summary>
        public readonly MQuery? query;

        /// <summary>AD_Window_ID of the zoom target (Java <c>windowId</c>).</summary>
        public readonly int windowId;

        /// <summary>Creates zoom information.</summary>
        /// <param name="windowId">AD_Window_ID of the target.</param>
        /// <param name="query">Query of the target.</param>
        /// <param name="destinationDisplay">Display name of the destination.</param>
        public ZoomInfo(int windowId, MQuery? query, string? destinationDisplay)
        {
            this.windowId = windowId;
            this.query = query;
            this.destinationDisplay = destinationDisplay;
        }

        /// <inheritdoc />
        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append("ZoomInfo[");
            sb.Append("Display=");
            sb.Append(destinationDisplay);
            sb.Append(", AD_Window_ID=").Append(windowId);
            sb.Append(", RecordCount=");
            if (query is null)
            {
                sb.Append("<no query>");
            }
            else
            {
                sb.Append(query.GetRecordCount());
            }

            sb.Append(']');
            return sb.ToString();
        }
    }
}
