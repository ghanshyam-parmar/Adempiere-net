namespace Compiere.Grid.Ed;

/// <summary>
/// Editor with a commit/rollback lifecycle. Port of <c>org.compiere.grid.ed.VManagedEditor</c>.
/// </summary>
/// <remarks>
/// Java uses it for editors that buffer their input until the record is saved (the grid's in-cell editors); the port keeps
/// the same three operations so the ported editor classes can implement the same contract.
/// </remarks>
public interface VManagedEditor
{
    /// <summary>Commits pending changes (Java <c>commitChanges</c>).</summary>
    void CommitChanges();

    /// <summary>Rolls back pending changes (Java <c>rollbackChanges</c>).</summary>
    void RollbackChanges();

    /// <summary>Whether there are pending changes (Java <c>isDirty</c>).</summary>
    /// <returns>the flag.</returns>
    bool IsDirty();
}