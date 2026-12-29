namespace org.adempiere.webui.component;

/// <summary>
/// Port of the ZK <c>ListModelExt</c> interface (org.zkoss.zul.ListModelExt): the sortable model extension used by
/// <see cref="ListModelTable{T}"/>. The ZK <c>ListModelList</c>/<c>ListDataListener</c> event plumbing is not ported.
/// </summary>
public interface IListModelExt
{
    /// <summary>Java <c>sort(Comparator cmpr, boolean ascending)</c>.</summary>
    void sort(object? cmpr, bool ascending);
}
