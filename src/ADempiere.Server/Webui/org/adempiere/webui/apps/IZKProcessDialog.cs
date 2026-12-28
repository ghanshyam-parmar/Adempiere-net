using Component = org.adempiere.webui.component;
using Compiere.Model;

namespace org.adempiere.webui.apps;

/// <summary>Port of <c>org.adempiere.webui.apps.IZKProcessDialog</c> (33 J): the process dialog contract.</summary>
public interface IZKProcessDialog
{
    /// <summary>Java <c>runProcess()</c>.</summary>
    void runProcess();

    /// <summary>Java <c>printScreen()</c>.</summary>
    void printScreen();

    /// <summary>Java <c>validateScreen()</c>.</summary>
    void validateScreen();

    /// <summary>Java <c>showCenterScreen()</c>.</summary>
    void showCenterScreen();

    /// <summary>Java <c>dispose()</c>.</summary>
    void dispose();

    /// <summary>Java <c>getParentContainer()</c>.</summary>
    object? getParentContainer();

    /// <summary>Java <c>getParentProcess()</c>.</summary>
    object? getParentProcess();

    /// <summary>Java <c>isEmbedded()</c>.</summary>
    bool isEmbedded();
}
