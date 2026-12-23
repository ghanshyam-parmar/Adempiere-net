namespace Compiere.Apps;

/// <summary>
/// Client image access. Stands in for the image lookups the Java client made through
/// <c>Compiere.Util.Env.GetImage</c>/<c>Adempiere.getImage16()</c>.
/// </summary>
/// <remarks>
/// <para>The Java client loads GIF icons from <c>org/compiere/images</c>. The port ships the application logo
/// (<c>logo.ico</c> for the window icon, <c>logo.png</c> for the splash/About artwork) and renders every action/tree icon from
/// the client's Font Awesome font (see <see cref="AIcon"/>), so no per-icon asset file is needed.</para>
/// <para>The embedded resource name is derived from the project's <c>RootNamespace</c> (<c>Compiere</c>), not from the assembly
/// name, so <see cref="WindowIcon"/> probes every plausible name and finally the <c>logo.ico</c> copied next to the executable.</para>
/// </remarks>
internal static class EnvImages
{
    /// <summary>The embedded resource names the logo may have been compiled under.</summary>
    private static readonly string[] IconResourceNames =
    [
        "Compiere.logo.ico",
        "ADempiere.Client.WinForms.logo.ico",
        "logo.ico",
    ];

    /// <summary>The embedded resource names the logo image may have been compiled under.</summary>
    private static readonly string[] ImageResourceNames =
    [
        "Compiere.logo.png",
        "ADempiere.Client.WinForms.logo.png",
        "logo.png",
    ];

    /// <summary>The cached window icon.</summary>
    private static Icon? s_windowIcon;

    /// <summary>The cached logo image.</summary>
    private static Image? s_logoImage;

    /// <summary>The window icon, loaded from the application logo.</summary>
    /// <returns>the icon, or the default application icon when the logo is unavailable.</returns>
    public static Icon WindowIcon()
    {
        if (s_windowIcon is not null)
        {
            return s_windowIcon;
        }

        var assembly = typeof(EnvImages).Assembly;
        foreach (var resourceName in IconResourceNames)
        {
            try
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream is null)
                {
                    continue;
                }

                s_windowIcon = new Icon(stream);
                return s_windowIcon;
            }
            catch (Exception)
            {
                //	Try the next name / the disk copy.
            }
        }

        //	The copy in the output directory (ApplicationIcon / None Update) is the last resort.
        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "logo.ico");
            if (File.Exists(file))
            {
                s_windowIcon = new Icon(file);
                return s_windowIcon;
            }
        }
        catch (Exception)
        {
            //	Fall through to the default icon.
        }

        s_windowIcon = SystemIcons.Application;
        return s_windowIcon;
    }

    /// <summary>The application logo image (Java <c>Adempiere.getImage16()</c> artwork), from the embedded/copied logo.png.</summary>
    /// <returns>the image, or <see langword="null"/> when the logo is unavailable.</returns>
    public static Image? LogoImage()
    {
        if (s_logoImage is not null)
        {
            return s_logoImage;
        }

        var assembly = typeof(EnvImages).Assembly;
        foreach (var resourceName in ImageResourceNames)
        {
            try
            {
                using var stream = assembly.GetManifestResourceStream(resourceName);
                if (stream is null)
                {
                    continue;
                }

                using var loaded = Image.FromStream(stream);
                s_logoImage = new Bitmap(loaded);
                return s_logoImage;
            }
            catch (Exception)
            {
                //	Try the next name / the disk copy.
            }
        }

        try
        {
            var file = Path.Combine(AppContext.BaseDirectory, "logo.png");
            if (File.Exists(file))
            {
                using var loaded = Image.FromFile(file);
                s_logoImage = new Bitmap(loaded);
                return s_logoImage;
            }
        }
        catch (Exception)
        {
            //	No logo image: the caller shows its fallback.
        }

        return null;
    }
}
