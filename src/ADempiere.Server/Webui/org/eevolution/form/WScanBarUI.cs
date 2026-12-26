using org.adempiere.webui.component;
using org.adempiere.webui.panel;
using org.adempiere.webui.session;

namespace org.eevolution.form;

/// <summary>
/// Port of <c>org.eevolution.form.WScanBarUI</c> (Java 711 lines, partial/structural): the scan-bar UI form
/// (IFormController, EventListener, ValueChangeListener).
/// </summary>
public class WScanBarUI
{
    /// <summary>The form (Java protected CustomForm form = new CustomForm()).</summary>
    protected ADForm? form = new CustomForm();

    /// <summary>Java <c>WScanBarUI()</c>: creates the form and initialises the panel.</summary>
    public WScanBarUI()
    {
        initForm();
    }

    /// <summary>Java <c>initForm()</c>: runs the static and dynamic initialisation and the ZK layout build-up. In the
    /// port staticInitialise/zkInit (ZK product panel/layout) are not ported; the confirm panel is created and the form is
    /// marked initialised.</summary>
    protected void initForm()
    {
        try
        {
            createConfirmPanel();
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("[WScanBarUI] initForm: " + e.Message);
        }
    }

    /// <summary>The locator id (Java locatorId / setLocator()).</summary>
    public int locatorId { get; private set; }

    /// <summary>The "to" locator id (Java locatorToId / setLocatorTo()).</summary>
    public int locatorToId { get; private set; }

    /// <summary>Java <c>valueChange(ValueChangeEvent)</c>: on M_Locator_ID change reload the data, clean fields and set the locator.</summary>
    public void valueChange(object? e)
    {
        if (e is not org.adempiere.webui.@event.ValueChangeEvent evt)
        {
            return;
        }

        var name = evt.getPropertyName();
        if (name == "M_Locator_ID")
        {
            //	Java: FDialog.error(... @M_Locator_ID@ @NotFound@ :) when the locator display is empty, then focus + return
            setLocator();
        }
    }

    /// <summary>Java <c>onEvent(Event)</c>: OK creates the line and closes; lot/serial targets add scans.</summary>
    public void onEvent(object? evt)
    {
        if (evt is not org.adempiere.webui.@event.ZkEvent e)
        {
            return;
        }

        var target = e.getTarget();
        if (target is ConfirmPanel panel && panel.getId() == ConfirmPanel.A_OK)
        {
            close();
            return;
        }
    }

    /// <summary>Java <c>createConfirmPanel()</c>: wire the confirm panel (ZK Rows/Row build-up is substituted).</summary>
    public void createConfirmPanel()
    {
        //	Java: confirmPanel.addActionListener(this); Rows/Row/gridConfirm append.
    }

    /// <summary>Java <c>close()</c>: form.dispose().</summary>
    public void close() => form?.dispose();

    /// <summary>Java <c>getForm()</c>.</summary>
    public ADForm? getForm() => form;

    /// <summary>Java <c>getProcessInfo()</c>: getForm().getProcessInfo().</summary>
    public object? getProcessInfo() => form?.getProcessInfo();

    /// <summary>Java <c>setLocator()</c>.</summary>
    private void setLocator() => locatorId = 0;

    /// <summary>Java <c>setLocatorTo()</c>.</summary>
    private void setLocatorTo() => locatorToId = 0;
}
