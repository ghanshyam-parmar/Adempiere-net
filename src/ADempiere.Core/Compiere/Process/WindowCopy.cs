using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Copy all Tabs of a Window.
/// Port of <c>org.compiere.process.WindowCopy</c> (103 Java lines).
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
/// <item><c>from.getTabs(false, get_TrxName())</c>: Java returns <c>MTab[]</c>; the ported <c>MWindow.GetTabs</c>
/// returns <c>X_AD_Tab[]</c> (the generated class), so each row is loaded as an <c>MTab</c> by its
/// <c>AD_Tab_ID</c> before it is copied. <c>new MTab(to, oldTab)</c> / <c>new MField(newTab, oldField)</c> →
/// the ported copy constructors; <c>getFields(false, trxName)</c> → <c>MTab.GetFields(bool, string?)</c>;
/// <c>save()</c> → <c>PO.Save()</c>; <c>get_ID()</c> → <c>PO.GetID()</c>.</item>
/// <item><c>AdempiereUserError</c> is ported (<c>Compiere.Util.AdempiereUserError</c>, a subclass of
/// <c>AdempiereException</c>), so the same messages are thrown with the same type.</item>
/// </list>
/// <para>Omitted Java members: <c>serialVersionUID</c>; the <c>throws Exception</c> declaration.</para>
/// </remarks>
public class WindowCopy : SvrProcess
{
    /// <summary>Window To.</summary>
    private int p_AD_WindowTo_ID = 0;

    /// <summary>Window From.</summary>
    private int p_AD_WindowFrom_ID = 0;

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
                if ("AD_Window_ID".Equals(name, StringComparison.Ordinal))
                {
                    p_AD_WindowFrom_ID = para[i].GetParameterAsInt();
                }
                else
                {
                    log.Log(LogLevel.Severe, "prepare - Unknown Parameter: " + name);
                }
            }
        }

        p_AD_WindowTo_ID = GetRecord_ID();
    }   //	prepare

    /// <summary>
    /// Process.
    /// </summary>
    /// <returns>Message.</returns>
    protected override string? DoIt()
    {
        log.Info("doIt - To AD_Window_ID=" + p_AD_WindowTo_ID + ", From=" + p_AD_WindowFrom_ID);
        var from = new MWindow(GetCtx(), p_AD_WindowFrom_ID, Get_TrxName());
        if (from.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@ (from->) @AD_Window_ID@");
        }

        var to = new MWindow(GetCtx(), p_AD_WindowTo_ID, Get_TrxName());
        if (to.GetID() == 0)
        {
            throw new AdempiereUserError("@NotFound@ (to<-) @AD_Window_ID@");
        }

        var tabCount = 0;
        var fieldCount = 0;
        //	Java: MTab[] oldTabs = from.getTabs(false, get_TrxName());
        foreach (var oldTabRow in from.GetTabs(false, Get_TrxName()))
        {
            var oldTab = new MTab(GetCtx(), oldTabRow.AD_Tab_ID, Get_TrxName());
            var newTab = new MTab(to, oldTab);
            if (newTab.Save())
            {
                tabCount++;
                //	Copy Fields
                var oldFields = oldTab.GetFields(false, Get_TrxName());
                for (var j = 0; j < oldFields.Length; j++)
                {
                    var oldField = oldFields[j];
                    var newField = new MField(newTab, oldField);
                    if (newField.Save())
                    {
                        fieldCount++;
                    }
                    else
                    {
                        throw new AdempiereUserError("@Error@ @AD_Field_ID@");
                    }
                }
            }
            else
            {
                throw new AdempiereUserError("@Error@ @AD_Tab_ID@");
            }
        }

        return "@Copied@ #" + tabCount + "/" + fieldCount;
    }   //	doIt
}   //	WindowCopy
