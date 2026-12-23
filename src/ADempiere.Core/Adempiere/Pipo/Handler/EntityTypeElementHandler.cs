using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export an <c>AD_EntityType</c> record as a generic PO element.
/// Port of <c>org.adempiere.pipo.handler.EntityTypeElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><see cref="TAG_Name"/> is declared here although this tree's Java source of the class does not declare it
/// (its <c>PackinCustomHandler</c> references <c>EntityTypeElementHandler.TAG_Name</c>, a Java build gap). The value is
/// the generic element tag of the entity-type table (<c>GenericPO_AD_EntityType</c>), which is the name
/// <see cref="GenericPOHandler"/> writes for the same row, so the registry key matches the exported element.</item>
/// </list>
/// </remarks>
public class EntityTypeElementHandler : GenericPOHandler
{
    /// <summary>Element tag of an exported entity type (<c>GenericPO_AD_EntityType</c>).</summary>
    public new const string TAG_Name = GenericPOHandler.TAG_Name + "_" + I_AD_EntityType.Table_Name;

    /// <summary>Create the entity type element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var entityTypeId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_EntityType_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        //	Task
        packOut.CreateGenericPO(document, I_AD_EntityType.Table_ID, entityTypeId, true, null);
    }
}
