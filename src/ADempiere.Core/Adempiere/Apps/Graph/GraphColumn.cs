using Adempiere.Core.Domains.Models;
using Compiere.Model;
using Compiere.Model.Core;
using Compiere.Util;

namespace Adempiere.Apps.Graph;

/// <summary>
/// Column of a performance graph: label, data value, target value, pixel size, and the measure/goal/achievement
/// object it represents, plus the zoom <see cref="MQuery"/> of the represented rows.
/// Port of <c>org.adempiere.apps.graph.GraphColumn</c> (347 Java lines).
/// </summary>
/// <remarks>
/// <para><b>No render dependency.</b> The Java class imports only <c>java.math.BigDecimal</c>, <c>java.sql.Timestamp</c>,
/// <c>java.text.DecimalFormat</c>, <c>java.text.SimpleDateFormat</c> and the ported model/util classes: it contains no
/// <c>java.awt.Color</c> and no JFreeChart type and therefore has no pure-render gap. (The chart construction and the
/// AWT colour palette live in the sibling <c>org.adempiere.apps.graph.GraphBuilder</c>, which is a different class and is
/// out of scope here.) The only chart-side values — <c>m_width</c>/<c>m_height</c> in pixels — are plain
/// <see cref="double"/> fields and are ported as-is; no chart library is invented.</para>
/// <para><b>General Java → C# substitutions (house rules):</b> <c>BigDecimal</c> → <see cref="decimal"/>?;
/// <c>Timestamp</c> → <see cref="DateTime"/>?; <c>double</c> stays <see cref="double"/>;
/// <c>java.text.DecimalFormat</c> → the ported <see cref="DecimalFormat"/>;
/// <c>java.text.SimpleDateFormat</c> → the ported <see cref="SimpleDateFormat"/> through
/// <see cref="DisplayType.GetDateFormat(int)"/>; <c>java.util.logging.Level</c> is not used because the Java logger is
/// unused (see below).</para>
/// <para><b>Substituted model classes</b> (the two model classes the Java class subclasses are not on disk):</para>
/// <list type="bullet">
/// <item><description><c>org.compiere.model.MAchievement</c> is replaced by the generated <see cref="X_PA_Achievement"/>
/// row — the substitution the ported <c>MMeasure</c> already uses for the same class. The members used by Java
/// (<c>getName()</c>, <c>getManualActual()</c>, <c>getPA_Measure_ID()</c>) are the generated
/// <c>Name</c>/<c>ManualActual</c>/<c>PA_Measure_ID</c> accessors, so the data read is identical.</description></item>
/// <item><description><c>org.compiere.model.MProjectType</c> is not ported. The constructor's project-type reference and
/// the getter are therefore typed as the generated <see cref="X_C_ProjectType"/> row (a plain load of the same
/// <c>C_ProjectType</c> table); its custom <c>getQuery(MGoalRestriction[], String, Timestamp, int, MRole)</c> method does
/// not exist on the generated row, so the corresponding branch of <see cref="GetMQuery"/> is a documented gap
/// (see below).</description></item>
/// </list>
/// <para><b>Documented gaps (unported members and their reasons):</b></para>
/// <list type="bullet">
/// <item><description><b><c>GetMQuery</c>, project-type branch (Java lines 331-337).</b> Java calls
/// <c>pt.getQuery(goal.getRestrictions(false), getMeasureDisplay(), getDate(), getID(), MRole.getDefault())</c>, a
/// custom method of the unported <c>MProjectType</c> (itself built on <c>MMeasureCalc.addRestrictions</c>). The
/// branch is omitted; a project-type column therefore returns <see langword="null"/> exactly where the Java class
/// would return a query.</description></item>
/// <item><description><b><c>GetMQuery</c>, request-type branch (Java lines 338-344).</b> The ported
/// <see cref="MRequestType"/> documents that it omits <c>getSqlPI</c>/<c>getSqlBarChart</c>/<c>getQuery</c>, so the
/// call cannot be made; the branch is omitted with the same consequence (a request-type column returns
/// <see langword="null"/>).</description></item>
/// <item><description><b><c>m_labelValue</c> (Java lines 122-123 and the assignments in Java lines 200-207, 270-277).</b>
/// Java writes this private field in <c>setLabel</c>/<c>setValue</c> but exposes no getter and no code in
/// <c>base/src</c> reads it (verified: the only references are the four assignments themselves), so it is a
/// write-only field and its formatting is unobservable. It is omitted under the no-unused-members rule together with
/// the static <c>DecimalFormat s_format</c> (Java lines 133-134) that exists only to format it. Consequently
/// <see cref="SetLabel(string?)"/> and <see cref="SetValue(double)"/> only store the label/value, which is the whole
/// observable effect of the Java methods.</description></item>
/// <item><description><b><c>log</c> (Java line 132).</b> Java declares a private static <see cref="CLogger"/> but never
/// logs through it; omitted under the no-unused-members rule.</description></item>
/// </list>
/// <para><b>Null handling.</b> Java's <c>achievement.getManualActual().doubleValue()</c> throws a
/// <c>NullPointerException</c> on a null manual actual and <c>data.doubleValue()</c> is guarded by an explicit null
/// test in the other constructors. The port normalises a null <see cref="decimal"/>? to <c>0</c> in every constructor
/// (the same treatment the ported <c>MMeasure</c> gives <c>ManualActual</c>); this is the only behavioural deviation
/// and it only affects null database values.</para>
/// <para><b><c>MQuery.getEqualQuery</c> overload.</b> Java passes an <c>int</c> measure id, so Java's
/// <c>getEqualQuery(String, int)</c> overload is selected (it also derives the table name from the <c>_ID</c> column);
/// the port selects the identical <see cref="MQuery.GetEqualQuery(string, int)"/> overload.</para>
/// <para><b>Date label.</b> <see cref="SetLabel(DateTime?, string?)"/> keeps Java's month/quarter trimming based on the
/// <c>dd</c> position in the pattern and its <c>substring</c> arithmetic. The ported
/// <see cref="SimpleDateFormat"/> formats with <see cref="System.Globalization.CultureInfo.InvariantCulture"/> (a
/// documented property of that pre-existing port), and <c>String.indexOf</c> is
/// <see cref="string.IndexOf(string, StringComparison)"/> with <see cref="StringComparison.Ordinal"/>; the
/// <c>substring</c> begin/end arithmetic is otherwise unchanged.</para>
/// <para><b>No Java member other than the four listed gaps is omitted.</b> <c>serialVersionUID</c> does not exist in Java
/// here.</para>
/// </remarks>
public class GraphColumn
{
    /// <summary>Optional achievement (Java's <c>MAchievement</c>; substituted by the generated row).</summary>
    private X_PA_Achievement? m_achievement;

    /// <summary>Measure calc.</summary>
    private MMeasureCalc? m_mc;

    /// <summary>Goal.</summary>
    private MGoal? m_goal;

    /// <summary>Request type.</summary>
    private MRequestType? m_rt;

    /// <summary>Project type (Java's <c>MProjectType</c>; substituted by the generated row).</summary>
    private X_C_ProjectType? m_pt;

    /// <summary>Request/project type id.</summary>
    private int m_id;

    /// <summary>Display (measure display code).</summary>
    private string? m_measureDisplay;

    /// <summary>Date.</summary>
    private DateTime? m_date;

    /// <summary>Column label.</summary>
    private string? m_label;

    /// <summary>Column data value.</summary>
    private double m_value;

    /// <summary>Column data target value.</summary>
    private double m_targetValue;

    /// <summary>Column width in pixels.</summary>
    private double m_width;

    /// <summary>Column height in pixels.</summary>
    private double m_height;

    /// <summary>
    /// Base constructor. Port of the Java base constructor (Java lines 44-48).
    /// </summary>
    /// <param name="label">Label.</param>
    /// <param name="value">Value.</param>
    public GraphColumn(string? label, double value)
    {
        m_label = label;
        SetValue(value);
    }   //	BarGraphColumn

    /// <summary>
    /// Single achievement constructor. Port of the Java <c>GraphColumn(MAchievement)</c> constructor (Java lines
    /// 54-58), with the absent <c>MAchievement</c> substituted by the generated <see cref="X_PA_Achievement"/> row.
    /// </summary>
    /// <param name="achievement">Achievement.</param>
    public GraphColumn(X_PA_Achievement achievement)
        : this(achievement.Name, achievement.ManualActual is { } manualActual ? (double)manualActual : 0)
    {
        m_achievement = achievement;
    }   //	GraphColumn

    /// <summary>
    /// Achievement goal constructor. Port of the Java <c>GraphColumn(MGoal, BigDecimal)</c> constructor (Java lines
    /// 65-69).
    /// </summary>
    /// <param name="goal">Goal.</param>
    /// <param name="data">Count.</param>
    public GraphColumn(MGoal goal, decimal? data)
        : this("", data is { } dataValue ? (double)dataValue : 0)
    {
        m_goal = goal;
    }   //	GraphColumn

    /// <summary>
    /// Measure calc constructor. Port of the Java <c>GraphColumn(MMeasureCalc, BigDecimal)</c> constructor (Java lines
    /// 75-79).
    /// </summary>
    /// <param name="mc">Measure calc.</param>
    /// <param name="data">Data.</param>
    public GraphColumn(MMeasureCalc mc, decimal? data)
        : this("", data is { } dataValue ? (double)dataValue : 0)
    {
        m_mc = mc;
    }   //	GraphColumn

    /// <summary>
    /// Request type constructor. Port of the Java <c>GraphColumn(MRequestType, BigDecimal, int)</c> constructor (Java
    /// lines 85-90).
    /// </summary>
    /// <param name="rt">Request type.</param>
    /// <param name="data">Data.</param>
    /// <param name="id">Request type id.</param>
    public GraphColumn(MRequestType rt, decimal? data, int id)
        : this("", data is { } dataValue ? (double)dataValue : 0)
    {
        m_rt = rt;
        m_id = id;
    }   //	GraphColumn

    /// <summary>
    /// Project type constructor. Port of the Java <c>GraphColumn(MProjectType, BigDecimal, int)</c> constructor (Java
    /// lines 96-101), with the unported <c>MProjectType</c> substituted by the generated <see cref="X_C_ProjectType"/>
    /// row.
    /// </summary>
    /// <param name="pt">Project type.</param>
    /// <param name="data">Data.</param>
    /// <param name="id">Project type id.</param>
    public GraphColumn(X_C_ProjectType pt, decimal? data, int id)
        : this("", data is { } dataValue ? (double)dataValue : 0)
    {
        m_pt = pt;
        m_id = id;
    }   //	BarGraphColumn

    /// <summary>
    /// Gets the achievement goal. Port of <c>getGoal</c> (Java lines 140-143).
    /// </summary>
    /// <returns>Achievement or <see langword="null"/>.</returns>
    public MGoal? GetGoal()
    {
        return m_goal;
    }   //	getGoal

    /// <summary>
    /// Gets the single achievement. Port of <c>getAchievement</c> (Java lines 150-153).
    /// </summary>
    /// <returns>Achievement or <see langword="null"/>.</returns>
    public X_PA_Achievement? GetAchievement()
    {
        return m_achievement;
    }   //	getAchievement

    /// <summary>
    /// Gets the measure calc. Port of <c>getMeasureCalc</c> (Java lines 159-162).
    /// </summary>
    /// <returns>Measure calc, or <see langword="null"/>.</returns>
    public MMeasureCalc? GetMeasureCalc()
    {
        return m_mc;
    }   //	getMeasureCalc

    /// <summary>
    /// Gets the request type. Port of <c>getRequestType</c> (Java lines 164-167).
    /// </summary>
    /// <returns>Request type, or <see langword="null"/>.</returns>
    public MRequestType? GetRequestType()
    {
        return m_rt;
    }

    /// <summary>
    /// Gets the project type. Port of <c>getProjectType</c> (Java lines 169-172), with the unported
    /// <c>MProjectType</c> substituted by the generated <see cref="X_C_ProjectType"/> row.
    /// </summary>
    /// <returns>Project type, or <see langword="null"/>.</returns>
    public X_C_ProjectType? GetProjectType()
    {
        return m_pt;
    }

    /// <summary>
    /// Gets the measure display. Port of <c>getMeasureDisplay</c> (Java lines 174-177).
    /// </summary>
    /// <returns>Measure display.</returns>
    public string? GetMeasureDisplay()
    {
        return m_measureDisplay;
    }   //	getMeasureDisplay

    /// <summary>
    /// Gets the date. Port of <c>getDate</c> (Java lines 179-182).
    /// </summary>
    /// <returns>Date.</returns>
    public DateTime? GetDate()
    {
        return m_date;
    }   //	getDate

    /// <summary>
    /// Gets the request/project type id. Port of <c>getID</c> (Java lines 184-187).
    /// </summary>
    /// <returns>The id.</returns>
    public int GetID()
    {
        return m_id;
    }

    /// <summary>
    /// Gets the label. Port of <c>getLabel</c> (Java lines 192-195).
    /// </summary>
    /// <returns>The label.</returns>
    public string? GetLabel()
    {
        return m_label;
    }   //	getLabel

    /// <summary>
    /// Sets the label. Port of <c>setLabel(String)</c> (Java lines 200-207); the Java body's write-only
    /// <c>m_labelValue</c> computation is omitted (see the type remarks).
    /// </summary>
    /// <param name="label">The label to set.</param>
    public void SetLabel(string? label)
    {
        m_label = label;
    }   //	setLabel

    /// <summary>
    /// Sets the label from a date and a measure display. Port of <c>setLabel(Timestamp, String)</c> (Java lines
    /// 213-241).
    /// </summary>
    /// <param name="date">Date for the label.</param>
    /// <param name="MeasureDisplay">Measure display.</param>
    public void SetLabel(DateTime? date, string? MeasureDisplay)
    {
        if (date is not { } dateValue)
        {
            return;
        }

        m_date = dateValue;
        m_measureDisplay = MeasureDisplay;
        //
        var format = DisplayType.GetDateFormat(DisplayType.Date);
        var text = format.Format(dateValue);
        //	Month only
        if (MGoal.MEASUREDISPLAY_Month == MeasureDisplay
            || MGoal.MEASUREDISPLAY_Quarter == MeasureDisplay)
        {
            var pattern = format.ToPattern();
            var mmText = text;
            var index = pattern.IndexOf("dd", StringComparison.Ordinal);
            if (index == 0)         //	dd.MM.yyyy
            {
                mmText = text[3..];
            }
            else if (index > 0)     //	MM/dd/yyyy
            {
                mmText = text[..(index - 1)];
                if (text.Length > index + 2)
                {
                    mmText += text[(index + 2)..];
                }
            }

            SetLabel(mmText);
        }
        else    //	Day
        {
            SetLabel(text);
        }
    }   //	setLabel

    /// <summary>
    /// Gets the target value. Port of <c>getTargetValue</c> (Java lines 246-249).
    /// </summary>
    /// <returns>The target value.</returns>
    public double GetTargetValue()
    {
        return m_targetValue;
    }   //	getTargetValue

    /// <summary>
    /// Sets the target value. Port of <c>setTargetValue</c> (Java lines 254-257).
    /// </summary>
    /// <param name="targetValue">The target value to set.</param>
    public void SetTargetValue(double targetValue)
    {
        m_targetValue = targetValue;
    }   //	setTargetValue

    /// <summary>
    /// Gets the data value. Port of <c>getValue</c> (Java lines 262-265).
    /// </summary>
    /// <returns>The data value.</returns>
    public double GetValue()
    {
        return m_value;
    }   //	getValue

    /// <summary>
    /// Sets the data value. Port of <c>setValue</c> (Java lines 270-277); the Java body's write-only
    /// <c>m_labelValue</c> computation is omitted (see the type remarks).
    /// </summary>
    /// <param name="value">The data value to set.</param>
    public void SetValue(double value)
    {
        m_value = value;
    }   //	setValue

    /// <summary>
    /// Gets the column width in pixels. Port of <c>getColWidth</c> (Java lines 282-285).
    /// </summary>
    /// <returns>The column width in pixels.</returns>
    public double GetColWidth()
    {
        return m_width;
    }   //	getColWidth

    /// <summary>
    /// Sets the column width in pixels. Port of <c>setColWidth</c> (Java lines 290-293).
    /// </summary>
    /// <param name="width">The column width in pixels.</param>
    public void SetColWidth(double width)
    {
        m_width = width;
    }   //	getColWidth

    /// <summary>
    /// Gets the height in pixels. Port of <c>getColHeight</c> (Java lines 298-301).
    /// </summary>
    /// <returns>The height in pixels.</returns>
    public double GetColHeight()
    {
        return m_height;
    }   //	getHeight

    /// <summary>
    /// Sets the height in pixels. Port of <c>setColHeight</c> (Java lines 306-309).
    /// </summary>
    /// <param name="height">The height in pixels.</param>
    public void SetColHeight(double height)
    {
        m_height = height;
    }   //	setHeight

    /// <summary>
    /// Gets the zoom query of the column. Port of <c>getMQuery(MGoal)</c> (Java lines 311-346).
    /// </summary>
    /// <param name="mGoal">Goal whose restrictions are used by the measure-calc branch (Java's parameter).</param>
    /// <returns>The query, or <see langword="null"/> when the column represents no query-able object. The project-type
    /// and request-type branches are documented gaps, so those columns also return <see langword="null"/>.</returns>
    public MQuery? GetMQuery(MGoal mGoal)
    {
        MQuery? query = null;
        if (GetAchievement() is { } achievement)        //	Single Achievement
        {
            query = MQuery.GetEqualQuery("PA_Measure_ID", achievement.PA_Measure_ID);
        }
        else if (GetGoal() is { } goal)                 //	Multiple Achievements
        {
            query = MQuery.GetEqualQuery("PA_Measure_ID", goal.PA_Measure_ID);
        }
        else if (GetMeasureCalc() is { } mc)            //	Document
        {
            query = mc.GetQuery(mGoal.GetRestrictions(false),
                GetMeasureDisplay(), GetDate(),
                MRole.GetDefault());    //	logged in role
        }
        //	Java's project-type branch (Java lines 331-337) calls the unported MProjectType.getQuery(...) and is a
        //	documented gap; Java's request-type branch (Java lines 338-344) calls MRequestType.getQuery(...), which the
        //	ported MRequestType omits. See the type remarks.
        return query;
    }
}
