namespace Compiere.Model;

/// <summary>
/// The <c>isNeedToSaveParent</c> accessor of the tab. Partial part of <see cref="GridTab"/>.
/// </summary>
/// <remarks>
/// <para><b>Why this file exists.</b> Java's <c>GridTab.isNeedToSaveParent</c> is <b>commented out</b> in this source level
/// (as are <c>GridController.isNeedToSaveParent</c>, which delegates to it, and the <c>APanel</c> caller that shows
/// "SaveParentFirst" when a tab switch jumps into a detail tab of an unsaved parent). The ported <see cref="GridTab"/>
/// therefore omitted the member, but the flag it reads (<c>m_parentNeedSave</c>) is live: it is set while the detail query
/// runs when the parent link value is empty, it makes the tab read-only, and it blocks <c>DataNew</c>.</para>
/// <para>The member is added here — in a separate partial file — so the port can port
/// <c>GridController.IsNeedToSaveParent</c> with Java's body without editing the large <see cref="GridTab"/> source that peer
/// ports share. The body is Java's exactly:
/// <c>if (isDetail()) return m_parentNeedSave; else return false;</c>.</para>
/// </remarks>
public partial class GridTab
{
    /// <summary>
    /// Whether this (detail) tab's parent record must be saved before the tab can be used (Java <c>isNeedToSaveParent</c>,
    /// commented out in the Java source; see the type remarks).
    /// </summary>
    /// <returns><see langword="true"/> for a detail tab whose parent link value is empty (the parent is new / unsaved);
    /// <see langword="false"/> for a top-level tab.</returns>
    public bool IsNeedToSaveParent() => IsDetail() && m_parentNeedSave;
}
