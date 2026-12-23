using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Adempiere.Model;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Model.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Copy Browser From Role, used for the (SBP_RoleCopyBrowser) process.
/// Port of <c>org.spin.process.CopyBrowserFromRole</c> (122 Java lines) plus its generated parent
/// <c>org.spin.process.CopyBrowserFromRoleAbstract</c> (82 Java lines, ported in
/// <see cref="CopyBrowserFromRoleAbstract"/>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → <see cref="int"/> (the stream pipeline runs
/// sequentially, so the two counters are plain locals passed by reference);
/// <c>getSelectionKeys().stream().filter(...).forEach(...)</c> → <see cref="List{T}"/> iterations with the same order of
/// effects; <c>Optional.ofNullable(x).ifPresent(...)</c> → a <see langword="null"/> check;
/// <c>Query.match()</c> → <see cref="Query.Match"/>.</para>
/// <para>Substitutions:</para>
/// <list type="bullet">
/// <item><c>X_AD_Browse_Access.setAD_Role_ID</c>/<c>setAD_Browse_ID</c>: the ported generated row exposes those key
/// columns as getter-only properties, so they are written with the public
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> and the generated column-name constants — never the protected
/// <c>Set_ValueNoCheck</c> of another instance. Java's generated setters write only the column, so no client/organization
/// copy is added. The settable <c>IsReadWrite</c> property maps one-to-one to the Java generated setter.</item>
/// <item><c>new MProcessAccess(processToAdd, getRecord_ID())</c>: the parent constructor is not ported (documented in
/// <see cref="MProcessAccess"/>), so the record is created with the <c>(ctx, id, trxName)</c> constructor, its
/// client/organization are copied from the role, and the key columns are written with
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> — exactly the substitution the ported <c>MWindow.AfterSave</c>/
/// <c>MProcess.AfterSave</c> and the sibling <see cref="CopyWindowFromRole"/> use, and exactly what Java's
/// <c>MProcessAccess(MProcess, int)</c> constructor does (<c>setClientOrg(role)</c>, process id, role id).</item>
/// <item><c>MBrowse.get(ctx, id)</c> → the ported cached <see cref="MBrowse.get"/>. It never returns
/// <see langword="null"/> (it returns the model row, matching Java's implementation), so the Java
/// <c>Optional.ofNullable(browser)</c> guard is ported as an explicit <see langword="null"/> check in the two helpers.</item>
/// <item><c>MProcess.get(ctx, id)</c> → <see cref="MProcess.Get(IDictionary{string,object?},int)"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c>/<c>getRecord_ID()</c> → <see cref="SvrProcess.GetCtx"/>/
/// <see cref="SvrProcess.Get_TrxName"/>/<see cref="SvrProcess.GetRecord_ID"/>; <c>saveEx()</c> →
/// <see cref="PO.SaveEx()"/>.</item>
/// <item><c>AdempiereException</c> → <see cref="AdempiereException"/>; the Java parameter getters
/// <c>isDependentEntities()</c>/<c>isReadWrite()</c> are the abstract's <see cref="CopyBrowserFromRoleAbstract"/> getters.
/// The helper name typo <c>addBrowsserAccess</c> is kept as <see cref="AddBrowsserAccess"/> so the correspondence stays
/// visible.</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class CopyBrowserFromRole : CopyBrowserFromRoleAbstract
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
        var browserAdded = 0;
        var processAdded = 0;
        foreach (var browserId in GetSelectionKeys()!)
        {
            if (browserId <= 0)
            {
                continue;
            }

            if (IsExistsBrowser(browserId))
            {
                continue;
            }

            MBrowse browser = MBrowse.get(GetCtx(), browserId);
            //	Add Window
            AddBrowsserAccess(browser, ref browserAdded);
            //	For Smart Browse
            if (IsDependentEntities())
            {
                MProcess process = MProcess.Get(GetCtx(), browser.AD_Process_ID);
                if (!IsExistsProcess(process.AD_Process_ID))
                {
                    AddProcessAccess(process, ref processAdded);
                }
            }
        }

        return "@AD_Browse_ID@ @Added@ " + browserAdded + ", @AD_Process_ID@ @Added@ " + processAdded;
    }

    /// <summary>
    /// Add Browser Access.
    /// </summary>
    /// <param name="browser">Browser.</param>
    /// <param name="browserAdded">Added counter.</param>
    private void AddBrowsserAccess(MBrowse? browser, ref int browserAdded)
    {
        if (browser is not null)
        {
            var access = new X_AD_Browse_Access(GetCtx(), 0, Get_TrxName());
            //	Java: access.setAD_Role_ID(getRecord_ID()); setAD_Browse_ID(browser.getAD_Browse_ID());
            access.Set_ValueOfColumn(X_AD_Browse_Access.COLUMNNAME_AD_Role_ID, GetRecord_ID());
            access.Set_ValueOfColumn(X_AD_Browse_Access.COLUMNNAME_AD_Browse_ID, browser.AD_Browse_ID);
            access.IsReadWrite = IsReadWrite() ? "Y" : "N";
            access.SaveEx();
            browserAdded++;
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
            //	Java: new MProcessAccess(processToAdd, getRecord_ID()) — parent constructor not ported (see type remarks).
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
    /// Validate if exists browser inside role.
    /// </summary>
    /// <param name="browserId">Browser id.</param>
    /// <returns>Whether the browse access exists.</returns>
    private bool IsExistsBrowser(int browserId)
    {
        return new Query(GetCtx(), I_AD_Browse_Access.Table_Name, "AD_Browse_ID = ? AND AD_Role_ID= ?", Get_TrxName())
            .SetParameters(browserId, GetRecord_ID())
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
