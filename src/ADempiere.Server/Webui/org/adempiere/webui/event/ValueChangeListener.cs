namespace org.adempiere.webui.@event;

public interface ValueChangeListener
{
    /// <summary>Handles the event (Java <c>valueChange</c>).</summary>
    void valueChange(ValueChangeEvent evt);
}

/// <summary>Port of <c>TableValueChangeEvent</c> (73 J; extends ValueChangeEvent).</summary>
