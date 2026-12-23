using System.Xml;
using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Util;

namespace Adempiere.Pipo.Handler;

/// <summary>
/// Export the <c>AD_Message</c> rows of a message id or of an entity type.
/// Port of <c>org.adempiere.pipo.handler.MessageElementHandler</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties</c> → <see cref="IDictionary{TKey,TValue}"/>;
/// <c>javax.xml.transform.sax.TransformerHandler</c> → <see cref="XmlWriter"/>; the cast of the
/// <c>PackOutProcess</c> context entry becomes an <c>as</c> lookup; the Java <c>@Override create</c> hides the
/// non-virtual staged <see cref="GenericPOHandler.Create(IDictionary{string, object?}, XmlWriter)"/> with
/// <see langword="new"/> (see <see cref="FormElementHandler"/>).</item>
/// <item><c>MMessage</c> is not ported; the SELECT returns the generated <see cref="X_AD_Message"/> rows (the query
/// does not depend on model behaviour), and <c>MMessage.COLUMNNAME_AD_Message_ID</c> becomes
/// <see cref="X_AD_Message.COLUMNNAME_AD_Message_ID"/> (same text).</item>
/// <item>Java's <c>IllegalArgumentException</c> becomes <see cref="ArgumentException"/>.</item>
/// </list>
/// </remarks>
public class MessageElementHandler : GenericPOHandler
{
    /// <summary>Create the message element.</summary>
    /// <param name="ctx">Context.</param>
    /// <param name="document">Output writer.</param>
    public new void Create(IDictionary<string, object?> ctx, XmlWriter document)
    {
        var messageId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_Message_ID);
        var entityTypeId = Env.GetContextAsInt(ctx, X_AD_Package_Exp_Detail.COLUMNNAME_AD_EntityType_ID);
        var packOut = ctx.TryGetValue("PackOutProcess", out var packOutValue) ? packOutValue as PackOut : null;
        if (packOut is null)
        {
            packOut = new PackOut();
            packOut.SetLocalContext(ctx);
        }

        string whereClause;
        object?[] parameters;
        if (messageId > 0)
        {
            whereClause = X_AD_Message.COLUMNNAME_AD_Message_ID + "=?";
            parameters = [messageId];
        }
        else if (entityTypeId > 0)
        {
            whereClause = " EXISTS (SELECT 1 FROM AD_EntityType et"
                          + " WHERE et.AD_EntityType_ID=? AND et.EntityType=AD_Message.EntityType)";
            parameters = [entityTypeId];
        }
        else
        {
            throw new ArgumentException("@AD_Message_ID@ / @AD_EntityType_ID@");
        }

        //	Iterate
        var list = new Query(ctx, X_AD_Message.Table_Name, whereClause, null)
            .SetParameters(parameters)
            .SetOrderBy(X_AD_Message.COLUMNNAME_AD_Message_ID)
            .List<X_AD_Message>();
        foreach (var message in list)
        {
            packOut.CreateGenericPO(document, I_AD_Message.Table_ID, message.AD_Message_ID, true, null);
        }
    }
}
