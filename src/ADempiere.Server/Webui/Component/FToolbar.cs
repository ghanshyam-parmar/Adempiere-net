namespace org.adempiere.webui.component;

/// <summary>Port of <c>org.adempiere.webui.component.FToolbar</c> (39 J): getName() returns getId().</summary>
public class FToolbar
{
    /// <summary>The id (Java getId).</summary>
    public string? Id { get; set; }

    /// <summary>Java <c>getName()</c> - the id.</summary>
    public string? GetName() => Id;
}
