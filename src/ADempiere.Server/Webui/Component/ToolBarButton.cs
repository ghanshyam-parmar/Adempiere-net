using Adempiere.Server.Webui;
namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.ToolBarButton</c> (84 J): the toolbar button with the disableFilter/depressed sclass logic.</summary>
public class ToolBarButton : ISclassComponent
{
    /// <summary>The name (Java getName/setName).</summary>
    public string? Name { get; set; }

    /// <summary>The label.</summary>
    public string? Label { get; set; }

    /// <summary>Disabled (Java setDisabled).</summary>
    public bool Disabled { get; set; }

    /// <summary>Pressed (Java setPressed).</summary>
    public bool Pressed { get; set; }

    private string? sclass;

    /// <inheritdoc />
    public string? GetSclass() => sclass;

    /// <inheritdoc />
    public void SetSclass(string? value) => sclass = value;

    /// <summary>Java <c>setDisabled</c>: adds/removes the disableFilter class.</summary>
    public void SetDisabled(bool disabled)
    {
        Disabled = disabled;
        if (disabled)
        {
            LayoutUtils.AddSclass("disableFilter", this);
        }
        else if (sclass is not null && sclass.Contains("disableFilter", StringComparison.Ordinal))
        {
            sclass = sclass.Replace("disableFilter", string.Empty);
        }
    }

    /// <summary>Java <c>isDisabled</c>.</summary>
    public bool IsDisabled() => Disabled;

    /// <summary>Java <c>setPressed</c>: adds/removes the depressed class when not disabled.</summary>
    public void SetPressed(bool pressed)
    {
        Pressed = pressed;
        if (!IsDisabled())
        {
            if (pressed)
            {
                LayoutUtils.AddSclass("depressed", this);
            }
            else if (sclass is not null)
            {
                sclass = sclass.Replace("depressed", string.Empty);
            }
        }
    }
}


