namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Accordion</c> (160 J, partial): the accordion section list.</summary>
public class Accordion : Borderlayout
{
    private readonly List<object?> components = [];
    private readonly List<string?> labels = [];
    private readonly List<string?> tooltips = [];

    /// <summary>The selected index.</summary>
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Java <c>add(Component, String label)</c>.</summary>
    public void Add(object? component, string? label)
    {
        components.Add(component);
        labels.Add(label);
        tooltips.Add(null);
    }

    /// <summary>Java <c>setLabel(int, String)</c>.</summary>
    public void SetLabel(int index, string? label)
    {
        if (index >= 0 && index < labels.Count)
        {
            labels[index] = label;
        }
    }

    /// <summary>Java <c>setSelectedIndex</c>.</summary>
    public void setSelectedIndex(int index) => SelectedIndex = index;

    /// <summary>Java <c>setTooltiptext(int, String)</c>.</summary>
    public void setTooltiptext(int index, string? tooltiptext)
    {
        if (index >= 0 && index < tooltips.Count)
        {
            tooltips[index] = tooltiptext;
        }
    }

    /// <summary>Java <c>getHeader(int)</c>.</summary>
    public object? GetHeader(int index) => index >= 0 && index < labels.Count ? labels[index] : null;
}
