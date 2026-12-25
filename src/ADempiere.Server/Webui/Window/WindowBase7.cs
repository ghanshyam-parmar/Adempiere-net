using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace Adempiere.Server.Webui.Window;

/// <summary>Port of <c>org.adempiere.webui.window.AboutWindow</c> (533 J, partial): the About window.</summary>
public class AboutWindow : Component.Window
{
    /// <summary>Java <c>AboutWindow()</c>.</summary>
    public AboutWindow()
    {
        Shadow = false;
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WEMailDialog</c> (541 J, partial): the e-mail dialog (from/to/cc/subject/message).</summary>
public class WEMailDialog : Component.Window
{
    /// <summary>The from user.</summary>
    public MUser? From { get; private set; }

    /// <summary>The to (Java getTo/setTo).</summary>
    public string? To { get; private set; }

    /// <summary>The cc (Java getCc/setCc).</summary>
    public string? Cc { get; private set; }

    /// <summary>The subject (Java getSubject/setSubject).</summary>
    public string? Subject { get; private set; }

    /// <summary>The message (Java getMessage/setMessage).</summary>
    public string? Message { get; private set; }

    /// <summary>Java ctor.</summary>
    public WEMailDialog(object? owner, string? title, MUser? from, string? to, string? subject, string? message)
    {
        Title = title;
        From = from;
        To = to;
        Subject = subject;
        Message = message;
    }

    /// <summary>Java <c>set(MUser, String, String, String)</c>.</summary>
    public void Set(MUser? from, string? to, string? subject, string? message)
    {
        From = from;
        To = to;
        Subject = subject;
        Message = message;
    }

    /// <summary>Java <c>setTo</c>.</summary>
    public void SetTo(string? newTo) => To = newTo;

    /// <summary>Java <c>setCc</c>.</summary>
    public void SetCc(string? newCc) => Cc = newCc;

    /// <summary>Java <c>getTo</c>.</summary>
    public string? GetTo() => To;

    /// <summary>Java <c>getCc</c>.</summary>
    public string? GetCc() => Cc;

    /// <summary>Java <c>setFrom</c>.</summary>
    public void SetFrom(MUser? newFrom) => From = newFrom;

    /// <summary>Java <c>getFrom</c>.</summary>
    public MUser? GetFrom() => From;

    /// <summary>Java <c>setSubject</c>.</summary>
    public void SetSubject(string? newSubject) => Subject = newSubject;

    /// <summary>Java <c>getSubject</c>.</summary>
    public string? GetSubject() => Subject;

    /// <summary>Java <c>setMessage</c>.</summary>
    public void SetMessage(string? newMessage) => Message = newMessage;

    /// <summary>Java <c>getMessage</c>.</summary>
    public string? GetMessage() => Message;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.WLocatorDialog</c> (562 J, partial): the locator dialog.</summary>
public class WLocatorDialog : Component.Window
{
    /// <summary>The value (Java getValue).</summary>
    public int? Value { get; private set; }

    /// <summary>Changed (Java isChanged).</summary>
    public bool Changed { get; private set; }

    /// <summary>Java ctor.</summary>
    public WLocatorDialog(string? title, object? locatorLookup)
    {
        Title = title;
    }

    /// <summary>Java <c>getValue()</c>.</summary>
    public int? GetValue() => Value;

    /// <summary>Java <c>isChanged()</c>.</summary>
    public bool IsChanged() => Changed;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

/// <summary>Port of <c>org.adempiere.webui.window.InfoSchedule</c> (579 J, partial): the resource schedule window.</summary>
public class InfoSchedule : Component.Window
{
    /// <summary>The resource assignment (Java getMResourceAssignment).</summary>
    public MResourceAssignment? MResourceAssignment { get; private set; }

    /// <summary>Create new (Java isCreateNew).</summary>
    public bool CreateNew { get; }

    /// <summary>Java ctor (assignment, createNew).</summary>
    public InfoSchedule(MResourceAssignment? assignment, bool createNew)
    {
        MResourceAssignment = assignment;
        CreateNew = createNew;
    }

    /// <summary>Java ctor.</summary>
    public InfoSchedule()
    {
    }

    /// <summary>Java <c>getMResourceAssignment()</c>.</summary>
    public MResourceAssignment? GetMResourceAssignment() => MResourceAssignment;

    /// <summary>Java <c>isCreateNew()</c>.</summary>
    public bool IsCreateNew() => CreateNew;

    /// <summary>Java <c>mAssignmentCallback(MResourceAssignment)</c>.</summary>
    public void MAssignmentCallback(MResourceAssignment? assignment) => MResourceAssignment = assignment;

    /// <summary>Java <c>dateCallback(Date)</c>.</summary>
    public void DateCallback(object? date)
    {
    }

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void OnEvent(object? e)
    {
    }
}

