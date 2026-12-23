using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Copy Forms From Role, used for the (SBP_RoleCopyForm) process.
/// Port of <c>org.spin.process.CopyFormFromRole</c> (85 Java lines) plus its generated parent
/// <c>org.spin.process.CopyFormFromRoleAbstract</c> (67 Java lines, ported in
/// <see cref="CopyFormFromRoleAbstract"/>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → a plain <see cref="int"/> (the stream pipeline
/// runs sequentially, so the counter is passed by reference); the <c>java.util.stream</c> <c>filter</c> chain →
/// <c>foreach</c> + <c>continue</c> in the same order of effects; <c>Optional.ofNullable(x).ifPresent(...)</c> →
/// a <see langword="null"/> check; <c>Query.match()</c> → <see cref="Query.Match"/>; <c>getCtx()</c> →
/// <see cref="SvrProcess.GetCtx"/>; <c>get_TrxName()</c> → <see cref="SvrProcess.Get_TrxName"/>.</para>
/// <para>Generated-base substitutions: <c>X_AD_Form_Access</c>'s <c>AD_Role_ID</c>/<c>AD_Form_ID</c> columns are
/// getter-only properties in the port, so the Java generated setters are written with the public
/// <see cref="PO.Set_ValueOfColumn(string?,object?)"/> and the generated column-name constants — never the
/// protected <c>Set_ValueNoCheck</c> of another instance. <c>setIsReadWrite(boolean)</c> maps to the Y/N-string
/// <c>IsReadWrite</c> property (house rule): <c>true</c> → <c>"Y"</c>, <c>false</c> → <c>"N"</c>.
/// <c>form.getAD_Form_ID()</c> → the inherited <see cref="X_AD_Form.AD_Form_ID"/> property.</para>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class CopyFormFromRole : CopyFormFromRoleAbstract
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
        var formAdded = 0;
        foreach (var formId in GetSelectionKeys()!)
        {
            if (formId <= 0)
            {
                continue;
            }

            if (IsExistsform(formId))
            {
                continue;
            }

            var form = new MForm(GetCtx(), formId, Get_TrxName());
            //	Add Window
            AddFormAccess(form, ref formAdded);
        }

        return "@AD_Form_ID@ @Added@ " + formAdded;
    }

    /// <summary>
    /// Add Form Access.
    /// </summary>
    /// <param name="form">Form.</param>
    /// <param name="formAdded">Added counter.</param>
    private void AddFormAccess(MForm? form, ref int formAdded)
    {
        if (form is not null)
        {
            var access = new X_AD_Form_Access(GetCtx(), 0, Get_TrxName());
            access.Set_ValueOfColumn(X_AD_Form_Access.COLUMNNAME_AD_Role_ID, GetRecord_ID());
            access.Set_ValueOfColumn(X_AD_Form_Access.COLUMNNAME_AD_Form_ID, form.AD_Form_ID);
            access.IsReadWrite = IsReadWrite() ? "Y" : "N";
            access.SaveEx();
            formAdded++;
        }
    }

    /// <summary>
    /// Validate if exists form.
    /// </summary>
    /// <param name="formId">Form id.</param>
    /// <returns>Whether the form access already exists for the role.</returns>
    private bool IsExistsform(int formId)
    {
        return new Query(GetCtx(), I_AD_Form_Access.Table_Name, "AD_Form_ID = ? AND AD_Role_ID= ?", Get_TrxName())
            .SetParameters(formId, GetRecord_ID())
            .Match();
    }
}
