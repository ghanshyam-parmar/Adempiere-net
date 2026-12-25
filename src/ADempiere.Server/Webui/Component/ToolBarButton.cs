using org.adempiere.webui;
namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ToolBarButton</c> (84 J): the toolbar button with the disableFilter/depressed sclass logic.</summary>
public class ToolBarButton : ISclassComponent
{
    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The label.</summary>
    public string? Label { get; set; }

    /// <summary>disabled (Java setDisabled).</summary>
    public bool disabled { get; set; }

    /// <summary>pressed (Java setPressed).</summary>
    public bool pressed { get; set; }

    private string? sclass;

    /// <inheritdoc />
    public string? getSclass() => sclass;

    /// <inheritdoc />
    public void setSclass(string? value) => sclass = value;

    /// <summary>Java <c>setDisabled</c>: adds/removes the disableFilter class.</summary>
    public void setDisabled(bool disabled)
    {
        this.disabled = disabled;
        if (disabled)
        {
            LayoutUtils.addSclass("disableFilter", this);
        }
        else if (sclass is not null && sclass.Contains("disableFilter", StringComparison.Ordinal))
        {
            sclass = sclass.Replace("disableFilter", string.Empty);
        }
    }

    /// <summary>Java <c>isDisabled</c>.</summary>
    public bool IsDisabled() => disabled;

    /// <summary>Java <c>setPressed</c>: adds/removes the depressed class when not disabled.</summary>
    public void setPressed(bool pressed)
    {
        this.pressed = pressed;
        if (!IsDisabled())
        {
            if (pressed)
            {
                LayoutUtils.addSclass("depressed", this);
            }
            else if (sclass is not null)
            {
                sclass = sclass.Replace("depressed", string.Empty);
            }
        }
    }
}




