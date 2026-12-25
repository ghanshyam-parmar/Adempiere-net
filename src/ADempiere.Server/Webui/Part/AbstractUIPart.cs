namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.AbstractUIPart</c> (46 J): the abstract UI part base.</summary>
public abstract class AbstractUIPart : UIPart
{
    /// <summary>Java protected Page page.</summary>
    protected object? page;

    /// <inheritdoc />
    public object? createPart(object? parent) => DoCreatePart(parent);

    /// <summary>Java <c>doCreatePart(Component parent)</c>.</summary>
    protected abstract object? DoCreatePart(object? parent);

    /// <inheritdoc />
    public virtual object? getComponent() => null;
}
