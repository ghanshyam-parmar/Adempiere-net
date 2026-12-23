using Compiere.Model;
using Compiere.Util;

namespace Compiere.Process;

/// <summary>
/// Reindex all Content.
/// Port of <c>org.compiere.process.KIndexRerun</c> (85 Java lines).
/// </summary>
/// <remarks>
/// <para><b>Staged</b>: written into <c>Compiere\Process\Staging</c>; Java package <c>org.compiere.process</c> →
/// C# namespace <c>Compiere.Process</c>, so its eventual home is <c>Compiere\Process\KIndexRerun.cs</c>.</para>
/// <para><b>Substitutions</b> (house rules):</para>
/// <list type="bullet">
/// <item><c>MContainer.getAllIDs</c>/<c>MNewsChannel.getAllIDs</c>/<c>MNewsItem.getAllIDs</c> → the ported static
/// <see cref="PO.GetAllIDs(string, string?, string?)"/>; the C# generator does not emit the table-class statics, and
/// <see cref="PO.GetAllIDs(string, string?, string?)"/> builds the same
/// <c>SELECT &lt;table&gt;_ID FROM &lt;table&gt; WHERE ...</c> statement (documented in the ported
/// <c>MContainer</c>/<c>MNewsChannel</c> models). The <c>int[]</c> length loops are kept.</item>
/// <item><c>((BigDecimal)para[i].getParameter()).intValue()</c> → <see cref="ProcessInfoParameter.GetParameterAsInt"/>
/// (the port's parameter accessor; the constant is <c>CM_WebProject_ID</c>).</item>
/// <item><c>new MContainer(...)</c>/<c>new MNewsChannel(...)</c>/<c>new MNewsItem(...)</c> and
/// <c>reIndex(false)</c> are the ported models' constructors and <c>ReIndex(bool)</c> methods (already ported).</item>
/// <item><c>log.log(Level.SEVERE, ...)</c> → <see cref="CLogger.Log(LogLevel, string)"/>.</item>
/// <item>Java's dangling <c>if (para[i].getParameter() == null) ;</c> is an empty statement and does not gate the test
/// that follows. It is kept as an empty block (never as an <c>if (...) ; else</c> chain) so the Java control flow is
/// preserved exactly.</item>
/// </list>
/// <para><b>Preserved Java behaviour</b>: containers of the web project are re-indexed first, then each news channel
/// with its news items, and the process returns the raw string <c>"finished..."</c>.</para>
/// </remarks>
public class KIndexRerun : SvrProcess
{
    /// <summary>WebProject Parameter.</summary>
    private int p_CM_WebProject_ID = 0;

    /// <inheritdoc />
    protected override void Prepare()
    {
        var para = GetParameter();
        for (var i = 0; i < para.Length; i++)
        {
            var name = para[i].GetParameterName();
            if (para[i].GetParameter() is null)
            {
                //	Java: empty statement here; the parameter-name check below runs regardless.
            }

            if ("CM_WebProject_ID".Equals(name))
            {
                p_CM_WebProject_ID = para[i].GetParameterAsInt();
            }
            else
            {
                log.Log(LogLevel.Severe, "Unknown Parameter: " + name);
            }
        }
    }

    /// <inheritdoc />
    protected override string? DoIt()
    {
        // ReIndex Container
        var containers = PO.GetAllIDs("CM_Container", "CM_WebProject_ID=" + p_CM_WebProject_ID, Get_TrxName());
        for (var i = 0; i < containers.Length; i++)
        {
            var thisContainer = new MContainer(GetCtx(), containers[i], Get_TrxName());
            thisContainer.ReIndex(false);
        }

        // ReIndex News
        var newsChannels = PO.GetAllIDs("CM_NewsChannel", "CM_WebProject_ID=" + p_CM_WebProject_ID, Get_TrxName());
        for (var i = 0; i < newsChannels.Length; i++)
        {
            var thisChannel = new MNewsChannel(GetCtx(), newsChannels[i], Get_TrxName());
            thisChannel.ReIndex(false);
            var newsItems = PO.GetAllIDs("CM_NewsItem", "CM_NewsChannel_ID=" + newsChannels[i], Get_TrxName());
            for (var k = 0; k < newsItems.Length; k++)
            {
                var thisItem = new MNewsItem(GetCtx(), newsItems[k], Get_TrxName());
                thisItem.ReIndex(false);
            }
        }

        return "finished...";
    }
}
