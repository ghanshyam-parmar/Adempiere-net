using Adempiere.Core.Domains.Models;
using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Copy Window from other ASP, used for the (SBP_ASPCopyFromWindow) process.
/// Port of <c>org.spin.process.ASPCopyWindowFrom</c> (113 Java lines) plus its generated parent
/// <c>org.spin.process.ASPCopyWindowFromAbstract</c> (52 Java lines, ported in
/// <see cref="ASPCopyWindowFromAbstract"/>).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Spin\Staging</c> (staging folders are excluded from compilation);
/// Java package <c>org.spin.process</c> → C# namespace <see cref="Adempiere.Spin.Process"/>.</para>
/// <para>Line-for-line port. Language mappings: <c>AtomicInteger</c> → a plain <see cref="int"/> (the stream pipeline
/// runs sequentially); <c>getSelectionKeys().forEach(...)</c> → <c>foreach</c>;
/// <c>Optional.ofNullable(...).ifPresent(...)</c> → <see langword="null"/> checks;
/// <c>stream().filter(...).findFirst()</c> → <see cref="System.Linq.Enumerable.FirstOrDefault{T}(IEnumerable{T},Func{T,bool})"/>;
/// <c>PO.copyValues</c> → <see cref="PO.CopyValues(PO,PO)"/>; <c>getTable_ID()</c> →
/// <see cref="SvrProcess.GetTable_ID"/>; <c>getRecord_ID()</c> → <see cref="SvrProcess.GetRecord_ID"/>;
/// <c>getCtx()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/>/<see cref="SvrProcess.Get_TrxName"/>.</para>
/// <para>Generated-base substitutions:</para>
/// <list type="bullet">
/// <item><c>MWindowCustom.ASP_Level_ID</c> is a getter-only property in the port, so Java's <c>setASP_Level_ID</c> is
/// written with the public <see cref="PO.Set_ValueOfColumn(string?,object?)"/> and the generated column-name constant —
/// never the protected <c>Set_ValueNoCheck</c> of another instance. The settable <c>AD_Role_ID</c>/<c>AD_User_ID</c>
/// properties map one-to-one to the Java generated setters (the same substitution the sibling
/// <see cref="ASPCopyProcessFrom"/> documents).</item>
/// <item><c>MWindowCustom.getTabs()</c>: the ported <see cref="MWindowCustom.GetTabs"/> returns the generated
/// <see cref="X_AD_TabCustom"/> rows (Java's returns <c>MTabCustom</c> instances). The generated rows are used directly
/// for the deactivation pass (<c>IsActive</c>/<c>SeqNo</c>/<c>SaveEx</c> and <c>AD_Tab_ID</c> are identical), and each
/// matched row is re-wrapped by id with <see cref="MTabCustom"/> before Java's
/// <see cref="MTabCustom.OverwriteValuesFromCustomTab"/> call, so the overwrite works on the same rows the Java typed
/// list holds. <c>MTabCustom.getFields()</c> already returns <see cref="MFieldCustom"/> in the port, and
/// <c>setIsActive(false)</c>/<c>setIsDisplayed(false)</c> are the Y/N-string properties (house rule).</item>
/// </list>
/// <para>No omissions: every member this class uses is ported.</para>
/// </remarks>
public class ASPCopyWindowFrom : ASPCopyWindowFromAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@Record_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var counter = 0;
        foreach (var customWindowId in GetSelectionKeys()!)
        {
            var fromCustomWindow = new MWindowCustom(GetCtx(), customWindowId, Get_TrxName());
            var toCustomWindow = new MWindowCustom(GetCtx(), 0, Get_TrxName());
            //	Copy all
            PO.CopyValues(fromCustomWindow, toCustomWindow);
            if (GetTable_ID() == I_ASP_Level.Table_ID)
            {
                toCustomWindow.Set_ValueOfColumn(X_AD_WindowCustom.COLUMNNAME_ASP_Level_ID, GetRecord_ID());
            }
            else if (GetTable_ID() == I_AD_Role.Table_ID)
            {
                toCustomWindow.AD_Role_ID = GetRecord_ID();
            }
            else if (GetTable_ID() == I_AD_User.Table_ID)
            {
                toCustomWindow.AD_User_ID = GetRecord_ID();
            }

            toCustomWindow.SaveEx();
            //	Overwrite tabs
            List<X_AD_TabCustom> fromTabList = fromCustomWindow.GetTabs();
            List<X_AD_TabCustom> toTabList = toCustomWindow.GetTabs();
            if (fromTabList is not null
                && fromTabList.Count > 0)
            {
                foreach (var tab in toTabList)
                {
                    tab.IsActive = "N";
                    tab.SeqNo = 0;
                    tab.SaveEx();
                }

                //	Set
                foreach (var fromTabRow in fromTabList)
                {
                    var maybeCustomTab = toTabList
                        .FirstOrDefault(toTab => toTab.AD_Tab_ID == fromTabRow.AD_Tab_ID);
                    if (maybeCustomTab is not null)
                    {
                        //	Java: tabToOverwrite is an MTabCustom row of the toTabList
                        var tabToOverwrite = new MTabCustom(GetCtx(), maybeCustomTab.AD_TabCustom_ID, Get_TrxName());
                        var fromTab = new MTabCustom(GetCtx(), fromTabRow.AD_TabCustom_ID, Get_TrxName());
                        tabToOverwrite.OverwriteValuesFromCustomTab(fromTab);
                        tabToOverwrite.SaveEx();
                        counter++;
                        //	Copy fields
                        List<MFieldCustom> fromFieldList = fromTab.GetFields();
                        List<MFieldCustom> toFieldList = tabToOverwrite.GetFields();
                        if (fromFieldList is not null
                            && fromFieldList.Count != 0)
                        {
                            //	Set default to old parameters
                            foreach (var field in toFieldList)
                            {
                                field.IsDisplayed = "N";
                                field.SaveEx();
                            }

                            //	Set
                            foreach (var fromField in fromFieldList)
                            {
                                var maybeCustomField = toFieldList
                                    .FirstOrDefault(toField => toField.AD_Field_ID == fromField.AD_Field_ID);
                                if (maybeCustomField is not null)
                                {
                                    var fieldToOverwrite = maybeCustomField;
                                    fieldToOverwrite.OverwriteValuesFromCustomField(fromField);
                                    fieldToOverwrite.SaveEx();
                                }
                            }
                        }
                    }
                }
            }
        }

        return "@Update@: " + counter;
    }
}
