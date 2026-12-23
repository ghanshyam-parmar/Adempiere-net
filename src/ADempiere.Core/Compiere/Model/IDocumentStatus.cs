namespace Compiere.Model;

/// <summary>Document status configuration.</summary>
public interface IDocumentStatus
{
    /// <summary>The table name.</summary>
    const string Table_Name = "PA_DocumentStatus";

    /// <summary>The name.</summary>
    string? GetName();

    /// <summary>The table id.</summary>
    int GetAD_Table_ID();

    /// <summary>The project id.</summary>
    int GetC_Project_ID();

    /// <summary>The organization id.</summary>
    int GetAD_Org_ID();

    /// <summary>The where clause.</summary>
    string? GetWhereClause();

    /// <summary>The window id.</summary>
    int GetAD_Window_ID();

    /// <summary>The name print color id.</summary>
    int GetName_PrintColor_ID();

    /// <summary>The number print color id.</summary>
    int GetNumber_PrintColor_ID();

    /// <summary>The name print font id.</summary>
    int GetName_PrintFont_ID();

    /// <summary>The number print font id.</summary>
    int GetNumber_PrintFont_ID();

    /// <summary>The form id.</summary>
    int GetAD_Form_ID();

    /// <summary>The client id.</summary>
    int GetAD_Client_ID();
}