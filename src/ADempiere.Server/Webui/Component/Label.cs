using org.adempiere.webui;
namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.Label</c> (122 J): value (strips '&amp;'), mandatory flag, mandatory-field-label class.</summary>
public class Label : ISclassComponent
{
    /// <summary>The value (Java getValue).</summary>
    public string? Value { get; set; }

    /// <summary>mandatory (Java isMandatory).</summary>
    public bool mandatory { get; private set; }

    /// <summary>The mandatory decorator (component/descriptor).</summary>
    public object? Decorator { get; private set; }

    private string? sclass;

    /// <inheritdoc />
    public string? getSclass() => sclass;

    /// <inheritdoc />
    public void setSclass(string? value) => sclass = value;

    /// <summary>Java <c>Label()</c>.</summary>
    public Label()
    {
    }

    /// <summary>Java <c>Label(String value)</c>: '&amp;' removed.</summary>
    public Label(string? value) => Value = value?.Replace("&", string.Empty);

    /// <summary>Java <c>isMandatory</c>.</summary>
    public bool IsMandatory() => mandatory;

    /// <summary>Java <c>setMandatory</c>: sets the mandatory-field-label class.</summary>
    public void SetMandatory(bool mandatory)
    {
        this.mandatory = mandatory;
        if (mandatory)
        {
            sclass = "mandatory-field-label";
        }
    }
}



