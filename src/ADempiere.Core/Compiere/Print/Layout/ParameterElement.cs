using Compiere.Model;
using Compiere.Util;

namespace Compiere.Print.Layout;

/// <summary>
/// Parameter table: prints the query restrictions as a grid — the "Parameter:" header in the first cell and, for every
/// restriction, the name, the operator and the displayed value.
/// <code>
///  Parameter fromValue - toValue
/// </code>
/// Port of <c>org.compiere.print.layout.ParameterElement</c>.
/// </summary>
/// <remarks>
/// Substitutions:
/// <list type="bullet">
/// <item><c>java.util.Properties ctx</c> → <see cref="IDictionary{TKey,TValue}"/> of string/object;
/// <c>Msg.getMsg(ctx, "Parameter")</c> → <see cref="Msg.GetMsg(IDictionary{TKey,TValue}, string)"/>.</item>
/// <item><c>org.compiere.print.MPrintTableFormat</c> keeps its ported PascalCase members:
/// <see cref="MPrintTableFormat.GetPageHeader_Font"/>/<see cref="MPrintTableFormat.GetPageHeaderFG_Color"/> for the
/// header cell and <see cref="MPrintTableFormat.GetParameter_Font"/>/<see cref="MPrintTableFormat.GetParameter_Color"/>
/// for the restriction cells.</item>
/// <item><c>org.compiere.model.MQuery</c> → <see cref="MQuery"/>; <c>getRestrictionCount()</c>,
/// <c>getInfoName(r)</c>, <c>getInfoOperator(r)</c>, <c>getInfoDisplayAll(r)</c> map to the ported
/// <see cref="MQuery.GetRestrictionCount"/>, <see cref="MQuery.GetInfoName"/>,
/// <see cref="MQuery.GetInfoOperator"/> and <see cref="MQuery.GetInfoDisplayAll"/> (all string-returning, as in
/// Java).</item>
/// </list>
/// The grid arithmetic is inherited from <see cref="GridElement"/> unchanged: Java creates the grid with
/// <c>query.getRestrictionCount()</c> rows and 4 columns and fills cells with <c>setData</c>. Note that Java adds the
/// header cell at row 0 even when the query has no restrictions, which makes
/// <see cref="GridElement.SetData(int, int, string, FontSpec, Rgb)"/> throw
/// <c>ArrayIndexOutOfBoundsException</c> there; the port keeps that behaviour
/// (<see cref="IndexOutOfRangeException"/> with the same message).
/// </remarks>
public class ParameterElement : GridElement
{
    /// <summary>
    /// Parameter element.
    /// </summary>
    /// <param name="query">query.</param>
    /// <param name="ctx">context.</param>
    /// <param name="tFormat">table format.</param>
    public ParameterElement(MQuery query, IDictionary<string, object?> ctx, MPrintTableFormat tFormat)
        : base(query.GetRestrictionCount(), 4)
    {
        SetData(0, 0, Msg.GetMsg(ctx, "Parameter") + ":", tFormat.GetPageHeader_Font(),
            tFormat.GetPageHeaderFG_Color());
        for (var r = 0; r < query.GetRestrictionCount(); r++)
        {
            SetData(r, 1, query.GetInfoName(r), tFormat.GetParameter_Font(), tFormat.GetParameter_Color());
            SetData(r, 2, query.GetInfoOperator(r), tFormat.GetParameter_Font(), tFormat.GetParameter_Color());
            SetData(r, 3, query.GetInfoDisplayAll(r), tFormat.GetParameter_Font(), tFormat.GetParameter_Color());
        }
    }   //	ParameterElement
}
