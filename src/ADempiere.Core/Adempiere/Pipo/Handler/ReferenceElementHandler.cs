using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_Reference</c> record together with its list validation values or its table validation row.
/// Port of <c>org.adempiere.pipo.handler.ReferenceElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item>The generator does not emit the <c>X_AD_Reference.VALIDATIONTYPE_*</c> constants (only the column name), so
/// the two values used here are declared locally with the Java values (<c>"L"</c> list validation, <c>"T"</c> table
/// validation).</item>
/// <item><c>Query.list()</c> for the generated rows becomes <see cref="Query.List{T}"/> on
/// <see cref="X_AD_Ref_List"/> / <see cref="X_AD_Ref_Table"/>, which have the reader constructor the query needs.</item>
/// </list>
/// </remarks>
public class ReferenceElementHandler : GenericPOHandler
{
    /// <summary>Validation type: list validation.</summary>
    private const string VALIDATIONTYPE_ListValidation = "L";

    /// <summary>Validation type: table validation.</summary>
    private const string VALIDATIONTYPE_TableValidation = "T";

    /// <summary>Create the reference element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var referenceId = Env.GetContextAsInt(ctx, X_AD_Reference.COLUMNNAME_AD_Reference_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Reference
        var reference = new X_AD_Reference(ctx, referenceId, null);
        packOut.CreateGenericPO(document, reference, true, null);
        if (reference.ValidationType == VALIDATIONTYPE_ListValidation)
        {
            var referenceListAsList = new Query(ctx, I_AD_Ref_List.Table_Name,
                    I_AD_Ref_List.COLUMNNAME_AD_Reference_ID + " = ?", null)
                .SetParameters(referenceId)
                .SetOnlyActiveRecords(true)
                .List<X_AD_Ref_List>();
            foreach (var referenceList in referenceListAsList)
            {
                packOut.CreateGenericPO(document, referenceList, true, null);
            }
        }
        else if (reference.ValidationType == VALIDATIONTYPE_TableValidation)
        {
            var referenceTableAsList = new Query(ctx, I_AD_Ref_Table.Table_Name,
                    I_AD_Ref_Table.COLUMNNAME_AD_Reference_ID + " = ?", null)
                .SetParameters(referenceId)
                .SetOnlyActiveRecords(true)
                .List<X_AD_Ref_Table>();
            foreach (var referenceTable in referenceTableAsList)
            {
                packOut.CreateGenericPO(document, referenceTable, true, null);
            }
        }
    }
}
