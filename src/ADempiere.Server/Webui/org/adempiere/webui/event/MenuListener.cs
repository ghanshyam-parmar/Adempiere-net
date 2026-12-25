namespace org.adempiere.webui.@event;

public interface MenuListener
{
    /// <summary>Handles a selected menu (Java <c>onMenuSelected</c>).</summary>
    void onMenuSelected(int menuId);
}

/// <summary>Port of <c>ValueChangeEvent</c> (79 J; @Deprecated in Java as well).</summary>
