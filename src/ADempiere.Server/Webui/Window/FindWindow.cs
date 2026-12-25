using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.window;

/// <summary>Port of <c>org.adempiere.webui.window.FindWindow</c> (2234 J, partial): the Find dialog constants + ctor state.</summary>
public class FindWindow : Component.Window
{
    /// <summary>TABNO.</summary>
    public const int TABNO = 99;

    /// <summary>FIELDLENGTH.</summary>
    public const int FIELDLENGTH = 20;

    /// <summary>AD_REFERENCE_ID_YESNO.</summary>
    public const int AD_REFERENCE_ID_YESNO = 319;

    /// <summary>INDEX_COLUMNNAME.</summary>
    public const int INDEX_COLUMNNAME = 0;

    /// <summary>INDEX_OPERATOR.</summary>
    public const int INDEX_OPERATOR = 1;

    /// <summary>INDEX_VALUE.</summary>
    public const int INDEX_VALUE = 2;

    /// <summary>INDEX_VALUE2.</summary>
    public const int INDEX_VALUE2 = 3;

    /// <summary>INDEX_ANDOR.</summary>
    public const int INDEX_ANDOR = 4;

    /// <summary>INDEX_LEFTBRACKET.</summary>
    public const int INDEX_LEFTBRACKET = 5;

    /// <summary>INDEX_RIGHTBRACKET.</summary>
    public const int INDEX_RIGHTBRACKET = 6;

    /// <summary>The target window number.</summary>
    public int targetWindowNo { get; }

    /// <summary>Java ctor.</summary>
    public FindWindow(int targetWindowNo, string? title)
    {
        this.targetWindowNo = targetWindowNo;
        Title = title;
    }

    /// <summary>Java <c>onClose()</c>.</summary>
    public void onClose()
    {
    }

    /// <summary>Java <c>addSelectionColumn(GridField)</c>.</summary>
    public void addSelectionColumn(GridField? mField)
    {
    }
}
