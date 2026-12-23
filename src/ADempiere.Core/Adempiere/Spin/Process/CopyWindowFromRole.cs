using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Copy Window From Role, used for the (SBP_RoleCopyWindow) process.
/// Port of <c>org.spin.process.CopyWindowFromRole</c> (146 lines) plus its generated parent
/// <c>org.spin.process.CopyWindowFromRoleAbstract</c> (82 lines, ported in
/// <see cref="CopyWindowFromRoleAbstract"/>).
/// </summary>
/// <remarks>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → <see cref="int"/> (the stream pipeline runs
/// sequentially, so the two counters are plain locals passed by reference); <c>java.util.stream</c> filters →
/// <c>continue</c>/<c>foreach</c> with the same order of effects; <c>Query&lt;MProcess&gt;.list()</c> →
/// <see cref="Query.List{T}"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>tab.getAD_Table_ID()</c>/<c>tab.getAD_Tab_ID()</c> are the generated <see cref="X_AD_Tab"/> properties: the
/// ported <see cref="MWindow.GetTabs"/> returns <see cref="X_AD_Tab"/> rows (the <c>MTab</c> model is not what that method
/// builds), so <see cref="GetDependentProcesses"/> takes the generated type.</item>
/// <item><c>new MWindowAccess(window, AD_Role_ID)</c> and <c>new MProcessAccess(process, AD_Role_ID)</c>: the parent
/// constructors are not ported (documented in <see cref="MWindow"/>), so the record is created with the
/// <c>(ctx, id, trxName)</c> constructor, its client/organization are copied from the role, and the key columns are written
/// with the public <see cref="PO.Set_ValueOfColumn"/> — exactly the substitution the ported <c>MWindow.AfterSave</c> and
/// <c>MProcess.AfterSave</c> use. The <c>IsReadWrite</c> flag is then set from the process parameter, as Java does.</item>
/// <item><c>Query.match()</c> → <see cref="Query.Match"/>.</item>
/// <item><see cref="MTab"/> itself is not touched: Java's <c>getDependentProcesses(MTab)</c> only reads
/// <c>AD_Table_ID</c>/<c>AD_Tab_ID</c>, which the generated row exposes.</item>
/// </list>
/// <para>No omissions.</para>
/// </remarks>
public class CopyWindowFromRole : CopyWindowFromRoleAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@AD_Role_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var windowAdded = 0;
        var processAdded = 0;
        foreach (var windowId in GetSelectionKeys()!)
        {
            if (windowId <= 0)
            {
                continue;
            }

            if (IsExistsWindow(windowId))
            {
                continue;
            }

            var window = MWindow.Get(GetCtx(), windowId);
            //	Add Window
            AddWindowAccess(window, ref windowAdded);
            //	For Smart Browse
            if (IsDependentEntities())
            {
                foreach (var tab in window.GetTabs(false, Get_TrxName()))
                {
                    //	From Process for Table
                    foreach (var process in GetDependentProcesses(tab))
                    {
                        if (IsExistsProcess(process.AD_Process_ID))
                        {
                            continue;
                        }

                        AddProcessAccess(process, ref processAdded);
                    }
                }
            }
        }

        return "@AD_Window_ID@ @Added@ " + windowAdded + ", @AD_Process_ID@ @Added@ " + processAdded;
    }

    /// <summary>
    /// Get a list of process that exists in source role based on process of tables or columns linked to process.
    /// </summary>
    /// <param name="tab">Window tab.</param>
    /// <returns>The dependent processes.</returns>
    private List<MProcess> GetDependentProcesses(X_AD_Tab tab)
    {
        return new Query(GetCtx(), I_AD_Process.Table_Name, "EXISTS(SELECT 1 FROM AD_Table_Process pa "
                + "				WHERE pa.AD_Process_ID = AD_Process.AD_Process_ID "
                + "				AND pa.AD_Table_ID = ?) "
                + "OR EXISTS(SELECT 1 FROM AD_Field f "
                + "					INNER JOIN AD_Column c ON(c.AD_Column_ID = f.AD_Column_ID) "
                + "					WHERE c.AD_Process_ID = AD_Process.AD_Process_ID "
                + "					AND f.AD_Tab_ID = ?)", Get_TrxName())
            .SetParameters(tab.AD_Table_ID, tab.AD_Tab_ID)
            .List<MProcess>();
    }

    /// <summary>
    /// Add Window Access.
    /// </summary>
    /// <param name="window">Window.</param>
    /// <param name="processAdded">Added counter.</param>
    private void AddWindowAccess(MWindow? window, ref int processAdded)
    {
        if (window is not null)
        {
            //	Java: new MWindowAccess(window, getRecord_ID()) — parent constructor not ported (see type remarks).
            var access = new MWindowAccess(GetCtx(), 0, Get_TrxName());
            var role = MRole.Get(GetCtx(), GetRecord_ID());
            access.SetClientOrg(role);
            access.Set_ValueOfColumn(X_AD_Window_Access.COLUMNNAME_AD_Window_ID, window.AD_Window_ID);
            access.Set_ValueOfColumn(X_AD_Window_Access.COLUMNNAME_AD_Role_ID, GetRecord_ID());
            access.IsReadWrite = IsReadWrite() ? "Y" : "N";
            access.SaveEx();
            processAdded++;
        }
    }

    /// <summary>
    /// Add process Access.
    /// </summary>
    /// <param name="process">Process.</param>
    /// <param name="processAdded">Added counter.</param>
    private void AddProcessAccess(MProcess? process, ref int processAdded)
    {
        if (process is not null)
        {
            //	Java: new MProcessAccess(process, getRecord_ID()) — parent constructor not ported (see type remarks).
            var access = new MProcessAccess(GetCtx(), 0, Get_TrxName());
            var role = MRole.Get(GetCtx(), GetRecord_ID());
            access.SetClientOrg(role);
            access.Set_ValueOfColumn(X_AD_Process_Access.COLUMNNAME_AD_Process_ID, process.AD_Process_ID);
            access.Set_ValueOfColumn(X_AD_Process_Access.COLUMNNAME_AD_Role_ID, GetRecord_ID());
            access.IsReadWrite = IsReadWrite() ? "Y" : "N";
            access.SaveEx();
            processAdded++;
        }
    }

    /// <summary>
    /// Validate if exists window inside process.
    /// </summary>
    /// <param name="windowId">Window id.</param>
    /// <returns>Whether the window access exists.</returns>
    private bool IsExistsWindow(int windowId)
    {
        return new Query(GetCtx(), I_AD_Window_Access.Table_Name, "AD_Window_ID = ? AND AD_Role_ID= ?", Get_TrxName())
            .SetParameters(windowId, GetRecord_ID())
            .Match();
    }

    /// <summary>
    /// Validate if exist process.
    /// </summary>
    /// <param name="processId">Process id.</param>
    /// <returns>Whether the process access exists.</returns>
    private bool IsExistsProcess(int processId)
    {
        return new Query(GetCtx(), I_AD_Process_Access.Table_Name, "AD_Process_ID = ? AND AD_Role_ID= ?", Get_TrxName())
            .SetParameters(processId, GetRecord_ID())
            .Match();
    }
}
