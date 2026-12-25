using Component = org.adempiere.webui.component;
using org.adempiere.webui.util;

namespace org.adempiere.webui.dashboard;

/// <summary>Port of <c>org.adempiere.webui.dashboard.DPCalendar</c> (39 J).</summary>
public class DPCalendar : DashboardPanel
{
    /// <summary>Java iframe URL: the Google Calendar embed.</summary>
    public const string CALENDAR_URL = "http://www.google.com/calendar/embed?showTitle=0&amp;showTabs=0&amp;height=300&amp;wkst=1&amp;bgcolor=%23FFFFFF&amp;color=%232952A3";

    /// <summary>The iframe URL (Java <c>new Iframe(url)</c>).</summary>
    public string url { get; } = CALENDAR_URL;

    /// <summary>The iframe width (Java <c>setWidth("300px")</c>).</summary>
    public string width { get; } = "300px";

    /// <summary>The iframe height (Java <c>setHeight("310px")</c>).</summary>
    public string height { get; } = "310px";

    /// <summary>Java ctor: the Google Calendar iframe.</summary>
    public DPCalendar()
    {
    }
}
