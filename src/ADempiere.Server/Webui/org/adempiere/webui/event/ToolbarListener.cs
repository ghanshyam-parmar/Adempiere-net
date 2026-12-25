namespace org.adempiere.webui.@event;

public interface ToolbarListener
{
    /// <summary>Ignore user changes.</summary>
    void onIgnore();

    /// <summary>Create new record.</summary>
    void onNew();

    /// <summary>Navigate to the first record.</summary>
    void onFirst();

    /// <summary>Navigate to the last record.</summary>
    void onLast();

    /// <summary>Next record.</summary>
    void onNext();

    /// <summary>Previous record.</summary>
    void onPrevious();

    /// <summary>Parent record.</summary>
    void onParentRecord();

    /// <summary>Detail record.</summary>
    void onDetailRecord();

    /// <summary>Refresh.</summary>
    void onRefresh();

    /// <summary>Print.</summary>
    void onPrint();

    /// <summary>Report.</summary>
    void onReport();

    /// <summary>Toggle.</summary>
    void onToggle();

    /// <summary>Help.</summary>
    void onHelp();

    /// <summary>Delete.</summary>
    void onDelete();

    /// <summary>Save.</summary>
    void onSave();

    /// <summary>Find.</summary>
    void onFind();

    /// <summary>Attachment.</summary>
    void onAttachment();

    /// <summary>History records.</summary>
    void onHistoryRecords();

    /// <summary>Archive.</summary>
    void onArchive();

    /// <summary>Zoom across.</summary>
    void onZoomAcross();

    /// <summary>Active workflows.</summary>
    void onActiveWorkflows();

    /// <summary>Process.</summary>
    void onProcess();

    /// <summary>Requests.</summary>
    void onRequests();

    /// <summary>Product info.</summary>
    void onProductInfo();

    /// <summary>Quick entry.</summary>
    void onQuickEntry();
}

/// <summary>Port of <c>WTableModelEvent</c> (137 J; extends ListDataEvent).</summary>
