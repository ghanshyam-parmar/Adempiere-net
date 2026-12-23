using Compiere.Model;

namespace Adempiere.Model;

/// <summary>
/// Provider of zoom targets for a persistent object (Advanced Zoom and RelationTypes).
/// Port of <c>org.adempiere.model.IZoomProvider</c> (36 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Model\Staging</c> (staging folders are excluded from compilation); the
/// interface belongs to namespace <c>Adempiere.Model</c>, whose siblings (<c>MBrowse</c>, <c>MBrowseField</c>,
/// <c>MRelationType</c>, <c>MView</c>, <c>MViewColumn</c>) live in <c>Adempiere\Model\</c>, so its eventual home is
/// <c>Adempiere\Model\IZoomProvider.cs</c>.</para>
/// <para><b>Documented gap — <c>ZoomInfoFactory.ZoomInfo</c>, the element type of the only member.</b> Java declares
/// <c>List&lt;org.adempiere.model.ZoomInfoFactory.ZoomInfo&gt; retrieveZoomInfos(PO po)</c>. <c>ZoomInfoFactory</c>
/// (124 Java lines, same Java package) and its nested <c>ZoomInfo</c> are not ported, so the element type does not exist
/// in this port and no substitute class is invented. As <c>MBankStatementMatcher.GetMatcher()</c> does for the absent
/// <c>BankStatementMatcherInterface</c>, the absent type position is typed <see cref="object"/>?; the member itself
/// (name, single parameter, <c>java.util.List</c> → <see cref="List{T}"/> collection) is already the Java contract.
/// When <c>ZoomInfoFactory</c> is ported, re-type the element to <c>ZoomInfoFactory.ZoomInfo</c>.</para>
/// <para><b>Rebase.</b> <c>Adempiere.Model.MRelationType</c> documents this exact gap ("<c>org.adempiere.model.IZoomProvider</c>
/// and <c>ZoomInfoFactory.ZoomInfo</c> are not ported") and therefore does not implement the interface and omits its
/// three <c>retrieveZoomInfos</c> members plus the private <c>evaluateQuery</c> helper they are the only callers of; it can
/// now declare <c>: IZoomProvider</c> and re-add them. <c>org.adempiere.model.GenericZoomProvider</c> — the other Java
/// implementation (41-line declaration site of <c>implements IZoomProvider</c>) — is not ported and is the second rebase
/// candidate.</para>
/// <para><b>Type substitutions</b>: <c>java.util.List</c> → <see cref="List{T}"/>; <c>org.compiere.model.PO</c> →
/// <see cref="PO"/> (ported in <c>Compiere.Model</c>); <c>org.compiere.model.MQuery</c> appears in the Java javadoc only
/// (<c>MQuery.getRecordCount()</c> is commentary), so no member needs it.</para>
/// <para><b>No Java member is omitted.</b> The interface declares one method and no fields; <c>serialVersionUID</c> does
/// not exist in the Java source.</para>
/// </remarks>
public interface IZoomProvider
{
    /// <summary>
    /// Retrieves the zoom targets of a persistent object.
    /// </summary>
    /// <param name="po">The <see cref="PO"/> the zoom targets are needed for.</param>
    /// <returns>
    /// The zoom targets. The record count of a target's query might be zero. Each element is Java's
    /// <c>ZoomInfoFactory.ZoomInfo</c> (see the type remarks for the absent element type).
    /// </returns>
    List<object?> RetrieveZoomInfos(PO po);
}
