using Adempiere.Model;
using Compiere.Model.Process;
using Compiere.Model;
using Compiere.Process;

namespace Adempiere.Spin.Process;

/// <summary>
/// Generated process (Create Process Access from Windows): adds a process access for every selected process and,
/// when dependent entities are requested, for the process of the smart browse behind each selected process.
/// Port of <c>org.spin.process.RoleCreateFromWindowProcess</c> (72 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Java → C# substitutions</b>: the Java stream pipeline becomes a <c>foreach</c> over
/// <c>GetSelectionKeys()</c>; <c>AtomicInteger</c> → <see cref="int"/> counter;
/// <c>Optional.ofNullable(...).ifPresent(...)</c> → a null check.</para>
/// <para><b>Documented substitution</b>: Java's <c>new MProcessAccess(process, getRecord_ID())</c> parent constructor is
/// not ported, so the record is created with <c>(ctx, 0, trxName)</c>, its client/organization are taken from the
/// process, and the key columns are written with <see cref="PO.Set_ValueOfColumn"/> — exactly the substitution the
/// ported <c>CopyWindowFromRole</c> uses for the same reason. <c>IsReadWrite</c> is then set from the process
/// parameter, as Java does.</para>
/// </remarks>
public class RoleCreateFromWindowProcess : RoleCreateFromWindowProcessAbstract
{
    /// <inheritdoc />
    protected override string? DoIt()
    {
        var processAdded = 0;
        foreach (var processId in GetSelectionKeys() ?? [])
        {
            if (processId <= 0)
            {
                continue;
            }

            var process = MProcess.Get(GetCtx(), processId);
            //	Add to process
            AddProcessAccess(processId, ref processAdded);
            //	For Smart Browse
            if (IsDependentEntities())
            {
                if (process is not null && process.AD_Browse_ID > 0)
                {
                    var browse = new MBrowse(GetCtx(), process.AD_Browse_ID, Get_TrxName());
                    if (browse is not null && browse.AD_Process_ID > 0)
                    {
                        AddProcessAccess(browse.AD_Process_ID, ref processAdded);
                    }
                }
            }
        }

        return "@AD_Process_ID@ @Added@ " + processAdded;
    }

    /// <summary>Adds the process access for one process (Java <c>addProcessAccess</c>).</summary>
    /// <param name="processId">process id.</param>
    /// <param name="processAdded">counter to increment.</param>
    private void AddProcessAccess(int processId, ref int processAdded)
    {
        var process = MProcess.Get(GetCtx(), processId);
        if (process is null)
        {
            return;
        }

        //	Java: new MProcessAccess(process, getRecord_ID()) — parent ctor is not ported (see the type remarks)
        var access = new MProcessAccess(GetCtx(), 0, Get_TrxName());
        access.SetClientOrg(process);
        access.Set_ValueOfColumn("AD_Process_ID", process.GetID());
        access.Set_ValueOfColumn("AD_Role_ID", GetRecord_ID());
        access.Set_ValueOfColumn("IsReadWrite", IsReadWrite() ? "Y" : "N");
        access.SaveEx();
        processAdded++;
    }
}
