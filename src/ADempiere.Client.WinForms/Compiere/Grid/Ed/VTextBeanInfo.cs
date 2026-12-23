using Compiere.Swing;

namespace Compiere.Grid.Ed;

/// <summary>
/// IDE metadata for the <see cref="VText"/> bean: its properties and icons. Port of
/// <c>org.compiere.grid.ed.VTextBeanInfo</c>.
/// </summary>
/// <remarks>
/// <para>Java extends <c>java.beans.SimpleBeanInfo</c> and is picked up by the JavaBeans introspector of an IDE (it
/// describes <see cref="VText"/> as a bean: which properties it has and which icon files it uses). The .NET runtime has no
/// bean-introspection counterpart — nothing instantiates a <c>BeanInfo</c> for a WinForms control — so the port keeps the
/// same data as plain descriptor objects: <see cref="GetPropertyDescriptors"/> returns the Java property list and
/// <see cref="GetAdditionalBeanInfo"/> identifies the introspected superclass.</para>
/// <para><b>Documented substitutions:</b></para>
/// <list type="bullet">
/// <item><c>java.beans.SimpleBeanInfo</c> → no base type: there is no counterpart, so the members are carried over as plain
/// methods of a plain class.</item>
/// <item><c>java.beans.PropertyDescriptor</c> → the nested <see cref="PropertyDescriptor"/> data class (property name, bean
/// class, Java read method, Java write method). Java's constructor validates the two method names against the bean class and
/// throws <c>IntrospectionException</c>; the port does not reflect (the data is static and the Java class never threw),
/// which is recorded here instead of being simulated.</item>
/// <item><c>java.beans.Introspector.getBeanInfo(Class)</c> → the nested <see cref="BeanInfo"/> holding the superclass
/// <see cref="Type"/>; no property list is computed for it because there is no introspection.</item>
/// <item><c>java.awt.Image</c> → <see cref="Image"/>; the four icon-file fields are private and never assigned in Java
/// either, so they are declared as <c>const null</c> (same values, no unused-field warning) and
/// <see cref="GetIcon"/> therefore returns <see langword="null"/> for every icon kind, exactly as Java does.</item>
/// <item><c>SimpleBeanInfo.loadImage(String)</c> → <see cref="LoadImage"/>, which resolves an embedded resource of the
/// client assembly (no bean icon resources ship with the port).</item>
/// <item><b>Port member mapping</b> (the Java method names in the descriptors, and their ported counterparts):
/// <c>background</c> → the <see cref="Control.BackColor"/> property (the ported <see cref="CTextArea"/> maps Java's
/// <c>setBackground(Color)</c> onto that override); <c>border</c> → <see cref="VText.SetBorder"/>;
/// <c>display</c> → <see cref="CTextArea.GetDisplay"/>; <c>editable</c> → <see cref="CTextArea.IsEditable"/>/
/// <see cref="CTextArea.SetEditable"/>; <c>font</c> → <see cref="VText.SetFont"/>; <c>foreground</c> →
/// <see cref="VText.SetForeground"/>; <c>mandatory</c> → <see cref="CTextArea.IsMandatory"/>/
/// <see cref="CTextArea.SetMandatory"/>; <c>value</c> → <see cref="VText.GetValue"/>/<see cref="VText.SetValue"/>
/// (re-declared on <see cref="VText"/>).</item>
/// </list>
/// </remarks>
public class VTextBeanInfo
{
    /// <summary>16x16 colour icon kind (Java <c>BeanInfo.ICON_COLOR_16x16</c>).</summary>
    public const int ICON_COLOR_16x16 = 1;

    /// <summary>32x32 colour icon kind (Java <c>BeanInfo.ICON_COLOR_32x32</c>).</summary>
    public const int ICON_COLOR_32x32 = 2;

    /// <summary>16x16 monochrome icon kind (Java <c>BeanInfo.ICON_MONO_16x16</c>).</summary>
    public const int ICON_MONO_16x16 = 3;

    /// <summary>32x32 monochrome icon kind (Java <c>BeanInfo.ICON_MONO_32x32</c>).</summary>
    public const int ICON_MONO_32x32 = 4;

    /// <summary>The described bean class (Java <c>beanClass</c>).</summary>
    private readonly Type beanClass = typeof(VText);

    /// <summary>16x16 colour icon file name (Java <c>iconColor16x16Filename</c>): never assigned in Java.</summary>
    private const string? IconColor16x16Filename = null;

    /// <summary>32x32 colour icon file name (Java <c>iconColor32x32Filename</c>): never assigned in Java.</summary>
    private const string? IconColor32x32Filename = null;

    /// <summary>16x16 monochrome icon file name (Java <c>iconMono16x16Filename</c>): never assigned in Java.</summary>
    private const string? IconMono16x16Filename = null;

    /// <summary>32x32 monochrome icon file name (Java <c>iconMono32x32Filename</c>): never assigned in Java.</summary>
    private const string? IconMono32x32Filename = null;

    /// <summary>Creates the bean info (Java <c>VTextBeanInfo()</c>).</summary>
    public VTextBeanInfo()
    {
    }

    /// <summary>
    /// The property descriptors of <see cref="VText"/>, in Java's order (Java <c>getPropertyDescriptors</c>).
    /// </summary>
    /// <returns>the descriptors: <c>background</c>, <c>border</c>, <c>display</c>, <c>editable</c>, <c>font</c>,
    /// <c>foreground</c>, <c>mandatory</c>, <c>value</c>.</returns>
    public PropertyDescriptor[] GetPropertyDescriptors()
    {
        var background = new PropertyDescriptor("background", beanClass, null, "setBackground");
        var border = new PropertyDescriptor("border", beanClass, null, "setBorder");
        var display = new PropertyDescriptor("display", beanClass, "getDisplay", null);
        var editable = new PropertyDescriptor("editable", beanClass, "isEditable", "setEditable");
        var font = new PropertyDescriptor("font", beanClass, null, "setFont");
        var foreground = new PropertyDescriptor("foreground", beanClass, null, "setForeground");
        var mandatory = new PropertyDescriptor("mandatory", beanClass, "isMandatory", "setMandatory");
        var value = new PropertyDescriptor("value", beanClass, "getValue", "setValue");
        return [background, border, display, editable, font, foreground, mandatory, value];
    }

    /// <summary>
    /// The bean icon for an icon kind, or <see langword="null"/> (Java <c>getIcon(int)</c>).
    /// </summary>
    /// <param name="iconKind">one of the <c>ICON_*</c> constants.</param>
    /// <returns>the image, or <see langword="null"/>; Java's four file-name fields are never assigned, so this always
    /// returns <see langword="null"/>.</returns>
    public Image? GetIcon(int iconKind)
    {
        switch (iconKind)
        {
            case ICON_COLOR_16x16:
                return null;
            case ICON_COLOR_32x32:
                return null;
            case ICON_MONO_16x16:
                return null;
            case ICON_MONO_32x32:
                return null;
        }

        return null;
    }

    /// <summary>
    /// Describes the bean's superclass (Java <c>getAdditionalBeanInfo</c>).
    /// </summary>
    /// <returns>one entry describing the superclass of <see cref="VText"/> — <see cref="CTextArea"/> in the port, as in
    /// Java.</returns>
    public BeanInfo[] GetAdditionalBeanInfo()
    {
        var superclass = beanClass.BaseType;
        if (superclass is null)
        {
            return [];
        }

        return [new BeanInfo(superclass)];
    }

    /// <summary>
    /// Loads an image from an embedded resource of the client assembly (Java <c>SimpleBeanInfo.loadImage</c>).
    /// </summary>
    /// <param name="resourceName">the resource name.</param>
    /// <returns>the image, or <see langword="null"/> when the resource does not exist or cannot be decoded.</returns>
    protected Image? LoadImage(string resourceName)
    {
        try
        {
            using var stream = beanClass.Assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                return null;
            }

            using var image = Image.FromStream(stream);
            return new Bitmap(image);
        }
        catch (Exception e) when (e is ArgumentException or IOException)
        {
            return null;
        }
    }

    /// <summary>
    /// JavaBeans property description: the property name, its bean class and the Java read/write method names. Port of
    /// <c>java.beans.PropertyDescriptor</c> (data only, see the class remarks).
    /// </summary>
    public sealed class PropertyDescriptor
    {
        /// <summary>
        /// Creates the descriptor (Java <c>PropertyDescriptor(String, Class, String, String)</c>).
        /// </summary>
        /// <param name="propertyName">the property name.</param>
        /// <param name="beanClass">the bean class.</param>
        /// <param name="readMethod">the Java getter name, or <see langword="null"/> when the property is write-only.</param>
        /// <param name="writeMethod">the Java setter name, or <see langword="null"/> when the property is read-only.</param>
        public PropertyDescriptor(string propertyName, Type beanClass, string? readMethod, string? writeMethod)
        {
            PropertyName = propertyName;
            BeanClass = beanClass;
            ReadMethod = readMethod;
            WriteMethod = writeMethod;
        }

        /// <summary>The property name (Java <c>getName</c>).</summary>
        public string PropertyName { get; }

        /// <summary>The bean class (Java <c>getBeanClass</c>).</summary>
        public Type BeanClass { get; }

        /// <summary>The Java getter name (Java <c>getReadMethod().getName()</c>), or <see langword="null"/>.</summary>
        public string? ReadMethod { get; }

        /// <summary>The Java setter name (Java <c>getWriteMethod().getName()</c>), or <see langword="null"/>.</summary>
        public string? WriteMethod { get; }
    }

    /// <summary>
    /// Bean description of a class (the data of Java <c>java.beans.BeanInfo</c>); the port carries the described class only,
    /// because .NET has no introspected property model to report.
    /// </summary>
    public sealed class BeanInfo
    {
        /// <summary>Creates the description (Java <c>Introspector.getBeanInfo(Class)</c> result).</summary>
        /// <param name="beanClass">the described class.</param>
        public BeanInfo(Type beanClass) => BeanClass = beanClass;

        /// <summary>The described class (Java <c>getBeanDescriptor().getBeanClass()</c>).</summary>
        public Type BeanClass { get; }
    }
}
