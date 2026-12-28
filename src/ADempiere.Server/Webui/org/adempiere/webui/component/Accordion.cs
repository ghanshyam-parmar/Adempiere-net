using org.adempiere.webui.@event;

namespace org.adempiere.webui.component;

/// <summary>
/// Port of <c>org.adempiere.webui.component.Accordion</c> (Java 160 lines): a custom accordion implemented as a
/// <see cref="Borderlayout"/> (headers above the selected section on North, the selected component on Center, the
/// remaining headers below on South). Each header is a <see cref="Div"/> holding a <see cref="ToolBarButton"/> whose
/// click selects the section.
/// </summary>
public class Accordion : Borderlayout
{
    /// <summary>Java serialVersionUID.</summary>
    private const long serialVersionUID = 5898232602746332810L;

    /// <summary>Java <c>southBox</c>.</summary>
    private readonly Vbox southBox;

    /// <summary>Java <c>northBox</c>.</summary>
    private readonly Vbox northBox;

    /// <summary>Java <c>labelList</c>.</summary>
    private readonly List<string?> labelList = [];

    /// <summary>Java <c>headerList</c>.</summary>
    private readonly List<Div> headerList = [];

    /// <summary>Java <c>componentList</c>.</summary>
    private readonly List<object?> componentList = [];

    /// <summary>The selected index (Java <c>selectedIndex</c>, -1 when none).</summary>
    public int selectedIndex { get; private set; } = -1;

    /// <summary>Java <c>Accordion()</c>.</summary>
    public Accordion()
    {
        var north = new North();
        appendChild(north);
        northBox = new Vbox();
        northBox.setWidth("100%");
        north.appendChild(northBox);
        north.setSplittable(false);
        north.setCollapsible(false);

        var center = new Center();
        center.setFlex(true);
        appendChild(new Center());

        var south = new South();
        appendChild(south);
        southBox = new Vbox();
        southBox.setWidth("100%");
        south.appendChild(southBox);
        south.setSplittable(false);
        south.setCollapsible(false);
    }

    /// <summary>Java <c>add(Component component, String label)</c>: adds a section header (button in a div) and its
    /// component.</summary>
    public void add(object? component, string? label)
    {
        var button = new ToolBarButton();
        button.setLabel(label);
        button.addEventListener("onClick", this);
        button.setWidth("100%");

        var div = new Div();
        div.setClass("z-center-header");
        div.appendChild(button);
        northBox.appendChild(div);

        labelList.Add(label);
        headerList.Add(div);
        componentList.Add(component);
    }

    /// <summary>Java <c>setLabel(int index, String label)</c>: updates the header button text and the center title when
    /// the section is selected.</summary>
    public void setLabel(int index, string? label)
    {
        labelList[index] = label;
        if (headerList[index].getFirstChild() is ToolBarButton button)
        {
            button.setLabel(label);
        }

        if (selectedIndex == index && getCenter() is Center center)
        {
            center.setTitle(label);
        }
    }

    /// <summary>Java <c>onEvent(Event event)</c>: a header button click selects the matching section.</summary>
    public void onEvent(object? eventArg)
    {
        var evt = eventArg as ZkEvent;
        if (evt?.getName() == "onClick" && evt.getTarget() is ToolBarButton button)
        {
            var label = button.getLabel();
            var index = labelList.IndexOf(label);
            if (index >= 0)
            {
                setSelectedIndex(index);
            }
        }
    }

    /// <summary>Java <c>setSelectedIndex(int index)</c>: renders the selected section.</summary>
    public void setSelectedIndex(int index)
    {
        selectedIndex = index;
        render(index);
    }

    /// <summary>Java <c>render(int index)</c>: headers before index on North, the component on Center, headers after
    /// index on South.</summary>
    private void render(int index)
    {
        northBox.Children.Clear();
        southBox.Children.Clear();
        if (getCenter() is Center center)
        {
            center.Children.Clear();
        }

        for (var i = 0; i < index; i++)
        {
            northBox.appendChild(headerList[i]);
        }

        if (getCenter() is Center selected)
        {
            selected.setTitle(index >= 0 && index < labelList.Count ? labelList[index] : null);
            selected.appendChild(componentList[index]);
        }

        for (var i = index + 1; i < labelList.Count; i++)
        {
            southBox.appendChild(headerList[i]);
        }

        invalidate();
    }

    /// <summary>Java <c>setTooltiptext(int index, String tooltiptext)</c>.</summary>
    public void setTooltiptext(int index, string? tooltiptext)
    {
        headerList[index].setTooltiptext(tooltiptext);
    }

    /// <summary>Java <c>getHeader(int index)</c>: the header div component.</summary>
    public Div getHeader(int index) => headerList[index];
}
