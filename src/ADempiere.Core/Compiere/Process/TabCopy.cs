using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy Tab Fields.
/// Port of <c>org.compiere.process.TabCopy</c> (90 Java lines).
/// </summary>
/// <remarks>
/// <para>Substitutions (house rules):</para>
/// <list type="bullet">
/// <item><c>Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of <see cref="string"/>/<see cref="object"/>;
/// <c>getCtx()</c>/<c>getRecord_ID()</c>/<c>get_TrxName()</c> → <see cref="SvrProcess.GetCtx"/> /
/// <see cref="SvrProcess.GetRecord_ID"/> / <see cref="SvrProcess.Get_TrxName"/>.</item>
/// <item><c>getParameter()</c> → <see cref="SvrProcess.GetParameter()"/>; the Java empty “ignore null value”
/// branch is inverted to <c>if (para[i].GetParameter() is not null)</c> (CS0642 is an error under
/// <c>-warnaserror</c>).</item>
/// <item><c>new MTab(ctx, id, trxName)</c> / <c>new MField(tab, from)</c> → the ported constructors;
/// <c>get_ID()</c> → <c>PO.GetID()</c>; <c>getAD_Table_ID()</c> → the generated
/// <c>X_AD_Tab.AD_Table_ID</c> property; <c>getFields(false, trxName)</c> → <c>MTab.GetFields(bool, string?)</c>;
/// <c>save()</c> → <c>PO.Save()</c>.</item>
/// <item><c>AdempiereUserError</c> is ported (<c>Compiere.Util.AdempiereUserError</c>, a subclass of
/// <c>AdempiereException</c>), so the same messages are thrown with the same type.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>; the <c>throws Exception</c> declaration.</para>
/// </remarks>
public class TabCopy : SvrProcess
{
    /// <summary>Tab To.</summary>
    private int p_AD_TabTo_ID = 0;

    /// <summary>Tab From.</summary>
    private int p_AD_TabFrom_ID = 0;

    /// <summary>
    /// Prepare - e.g., get Parameters.
    /// </summary>
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            //	Java: if (para[i].getParameter() == null) ; else if ...
            if (para[i].GetParameter() is not null)
            {
                if ("AD_Tab_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_AD_TabFrom_ID = para[i].GetParameterAsInt();
                }
                else
                {
                    log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
                }
            }
        }

        p_AD_TabTo_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("To AD_Tab_ID=" + p_AD_TabTo_ID + ", From=" + p_AD_TabFrom_ID);
        var from = new MTab(GetCtx(), p_AD_TabFrom_ID, Get_TrxName());
        if (from.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@ (from->) @AD_Tab_ID@");
        }

        var to = new MTab(GetCtx(), p_AD_TabTo_ID, Get_TrxName());
        if (to.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@ (to<-) @AD_Tab_ID@");
        }

        if (from.AD_Table_ID != to.AD_Table_ID)
        {
            throw new AdempiereUserError("@Error@ @AD_Table_ID@");
        }

        var count = 0;
        var oldFields = from.GetFields(false, Get_TrxName());
        for (var i = 0; i < oldFields.Length; i++)
        {
            var oldField = oldFields[i];
            var newField = new MField(to, oldField);
            if (newField.Save())
            {
                count++;
            }
            else
            {
                throw new AdempiereUserError("@Error@ @AD_Field_ID@");
            }
        }

        return "@Copied@ #" + count;
    }   //	doIt
}   //	TabCopy
