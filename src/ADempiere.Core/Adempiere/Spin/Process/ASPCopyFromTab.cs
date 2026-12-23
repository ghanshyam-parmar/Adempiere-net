using Adempiere.Exceptions;
using Compiere.Model;

namespace Adempiere.Spin.Process;

/// <summary>
/// Copy From Customized Tab process.
/// Port of <c>org.spin.process.ASPCopyFromTab</c> (100 Java lines); Java package <c>org.spin.process</c> →
/// C# namespace <see cref="Adempiere.Spin.Process"/>.
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Adempiere\Process\Staging</c> (staging folders are excluded from compilation by
/// <c>ADempiere.Core.csproj</c>); the file is relocated to the folder that matches its namespace at integration.</para>
/// <para>Line-for-line port. Language mappings (house rules): <c>AtomicInteger</c> → a plain <see cref="int"/> (the
/// loops are sequential); <c>forEach</c> → <c>foreach</c>; <c>Optional.isPresent/get</c> →
/// <see cref="System.Linq.Enumerable.FirstOrDefault{T}(IEnumerable{T},Func{T,bool})"/> plus a <c>null</c> check;
/// <c>field.setIsDisplayed(false)</c> → the Y/N <c>IsDisplayed</c> string property (<c>"N"</c>);
/// <c>saveEx</c> → <see cref="PO.SaveEx()"/>; <c>getRecord_ID()</c>/<c>getCtx()</c>/<c>get_TrxName()</c> →
/// <see cref="Compiere.Process.SvrProcess.GetRecord_ID"/>/<see cref="Compiere.Process.SvrProcess.GetCtx"/>/
/// <see cref="Compiere.Process.SvrProcess.Get_TrxName"/>.</para>
/// <para><b>Absent relation accessor</b>: <c>MFieldCustom.getAD_Field()</c> is not ported (the ported
/// <see cref="MFieldCustom"/> documents that it reads the generated <c>X_AD_Field</c> row instead), so
/// <c>getAD_Field().getAD_Column_ID()</c> is the <see cref="MField"/> row loaded by the custom field's
/// <c>AD_Field_ID</c> followed by its generated <c>AD_Column_ID</c> column. That is the same field row the Java
/// relation resolves.</para>
/// <para><c>copyTranslation</c> keeps Java's nested query/lambda shape: the outer translated-column lookup becomes
/// <c>FirstOrDefault</c> + <c>null</c> check, the two <c>Query.list()</c> pipelines become <c>foreach</c> over
/// <see cref="Query.List{T}()"/>, and the innermost filtered <c>forEach</c> becomes a <c>foreach</c> over the same
/// translated columns. The translated value is written with <c>PO.Set_ValueOfColumn</c> exactly as Java's
/// <c>set_ValueOfColumn</c> call.</para>
/// </remarks>
public class ASPCopyFromTab : ASPCopyFromTabAbstract
{
    /// <inheritdoc />
    protected override void Prepare()
    {
        base.Prepare();
        if (GetRecord_ID() == 0)
        {
            throw new AdempiereException("@AD_TabCustom_ID@ @NotFound@");
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        var fromCustomTab = new MTabCustom(GetCtx(), GetTabCustomId(), Get_TrxName());
        var toCustomTab = new MTabCustom(GetCtx(), GetRecord_ID(), Get_TrxName());
        List<MFieldCustom> fromFieldList = fromCustomTab.GetFields();
        if (fromFieldList is null
            || fromFieldList.Count == 0)
        {
            return "@AD_FieldCustom_ID@ = 0";
        }
        //	Set default to old fields
        foreach (var field in toCustomTab.GetFields())
        {
            field.IsDisplayed = "N";
            field.SaveEx();
        }
        //	Set translation
        CopyTranslation(fromCustomTab, toCustomTab);
        //	Get current fields
        List<MFieldCustom> toFieldList = toCustomTab.GetFields();
        var counter = 0;
        //	Set
        foreach (var fromField in fromFieldList)
        {
            var maybeCustomField = toFieldList
                .FirstOrDefault(toField => new MField(GetCtx(), toField.AD_Field_ID, Get_TrxName()).AD_Column_ID
                                          == new MField(GetCtx(), fromField.AD_Field_ID, Get_TrxName()).AD_Column_ID);
            if (maybeCustomField is not null)
            {
                var fieldToOverwrite = maybeCustomField;
                fieldToOverwrite.OverwriteValuesFromCustomField(fromField);
                fieldToOverwrite.SaveEx();
                CopyTranslation(fromField, fieldToOverwrite);
                counter++;
            }
        }
        return "@Update@: " + counter;
    }

    /// <summary>
    /// Copy translation from PO.
    /// </summary>
    /// <param name="source">Source PO.</param>
    /// <param name="target">Target PO.</param>
    private void CopyTranslation(PO source, PO target)
    {
        string tableName = source.Get_TableName()! + "_Trl";
        var translatedColumn = MTable.Get(GetCtx(), source.Get_Table_ID())!.GetColumnsAsList()
            .FirstOrDefault(column => column.IsTranslated());
        if (translatedColumn is not null)
        {
            foreach (var sourceTranslation in new Query(GetCtx(), tableName,
                         source.Get_KeyColumns()[0] + " = ?", Get_TrxName())
                     .SetParameters(source.GetID())
                     .List<PO>())
            {
                foreach (var targetTranslation in new Query(GetCtx(), tableName,
                             target.Get_KeyColumns()[0] + " = ? AND AD_Language = ?", Get_TrxName())
                         .SetParameters(target.GetID(), sourceTranslation.Get_ValueAsString("AD_Language"))
                         .List<PO>())
                {
                    foreach (var column in MTable.Get(GetCtx(), source.Get_Table_ID())!.GetColumnsAsList()
                                 .Where(translated => translated.IsTranslated()))
                    {
                        targetTranslation.Set_ValueOfColumn(column.GetColumnName(),
                            sourceTranslation.Get_Value(column.GetColumnName()));
                    }
                    targetTranslation.SaveEx();
                }
            }
        }
    }
}
