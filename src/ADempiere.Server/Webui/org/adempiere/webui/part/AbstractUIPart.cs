namespace org.adempiere.webui.part;

/// <summary>Port of <c>org.adempiere.webui.part.AbstractUIPart</c> (46 J): the abstract UI part base.</summary>
public abstract class AbstractUIPart : UIPart
{
    /// <summary>Java protected Page page.</summary>
    protected object? page;

    /// <inheritdoc />
    public virtual object? createPart(object? parent) => doCreatePart(parent);

    /// <summary>Java <c>doCreatePart(Component parent)</c>.</summary>
    protected abstract object? doCreatePart(object? parent);

    /// <inheritdoc />
    public virtual object? getComponent() => null;
}
