using Component = org.adempiere.webui.component;
using org.adempiere.webui.part;
using Compiere.Model.Core;

namespace org.adempiere.webui;

/// <summary>
/// Port of <c>org.adempiere.webui.TimelineEventFeed</c> (132 J, partial): the timeline XML feed servlet.
/// </summary>
/// <remarks>
/// The Java <c>doGet</c> reads S_Resource_ID / uuid / tlid / date parameters, uses ScheduleUtil.getAssignmentSlots and builds the
/// timeline XML (TimelineUtil, XmlFns, XMLs, ZkCssHelper helpers). The port has no HttpServlet: the data access part can be driven
/// through <see cref="BuildEvents"/> once the remaining helpers (TimelineUtil, XmlFns) are ported - the placeholder records the
/// requested resource id / date.
/// </remarks>
public class TimelineEventFeed
{
    /// <summary>The last requested S_Resource_ID.</summary>
    public int resourceId { get; private set; }

    /// <summary>The last requested date.</summary>
    public DateTime? Date { get; private set; }

    /// <summary>Java <c>doGet(HttpServletRequest, HttpServletResponse)</c> - parameter handling.</summary>
    public void doGet(int resourceId, DateTime? date)
    {
        this.resourceId = resourceId;
        Date = date;
    }
}
