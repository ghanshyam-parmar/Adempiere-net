using Component = org.adempiere.webui.component;
using Compiere.Model;
using Compiere.Model.Core;

namespace org.adempiere.webui.window;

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
    public void set(MUser? from, string? to, string? subject, string? message)
    {
        From = from;
        To = to;
        Subject = subject;
        Message = message;
    }

    /// <summary>Java <c>setTo</c>.</summary>
    public void setTo(string? newTo) => To = newTo;

    /// <summary>Java <c>setCc</c>.</summary>
    public void setCc(string? newCc) => Cc = newCc;

    /// <summary>Java <c>getTo</c>.</summary>
    public string? getTo() => To;

    /// <summary>Java <c>getCc</c>.</summary>
    public string? getCc() => Cc;

    /// <summary>Java <c>setFrom</c>.</summary>
    public void setFrom(MUser? newFrom) => From = newFrom;

    /// <summary>Java <c>getFrom</c>.</summary>
    public MUser? getFrom() => From;

    /// <summary>Java <c>setSubject</c>.</summary>
    public void setSubject(string? newSubject) => Subject = newSubject;

    /// <summary>Java <c>getSubject</c>.</summary>
    public string? getSubject() => Subject;

    /// <summary>Java <c>setMessage</c>.</summary>
    public void setMessage(string? newMessage) => Message = newMessage;

    /// <summary>Java <c>getMessage</c>.</summary>
    public string? getMessage() => Message;

    /// <summary>Java <c>onEvent(Event)</c>.</summary>
    public void onEvent(object? e)
    {
    }

    /// <summary>Java attachment.</summary>
    public object? attachment { get; private set; }

    /// <summary>Java <c>getAttachment()</c>.</summary>
    public object? getAttachment() => attachment;

    /// <summary>Java <c>setAttachment(Object)</c>.</summary>
    public void setAttachment(object? value) => attachment = value;

    /// <summary>Java <c>valueChange(ValueChangeEvent evt)</c>.</summary>
    public void valueChange(object? evt)
    {
    }
}
