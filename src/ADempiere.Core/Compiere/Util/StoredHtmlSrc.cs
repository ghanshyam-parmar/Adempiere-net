using System.Reflection;

namespace Compiere.Util;

/// <summary>
/// Load html-src (text) stored in JAR, e.g. to load a style-sheet.
/// Port of <c>org.compiere.util.StoredHtmlSrc</c> (51 Java lines).
/// </summary>
/// <remarks>
/// <para>
/// Java: <c>public class StoredHtmlSrc extends MultiPartElement implements Printable</c>. The ECS HTML library
/// (<c>org.adempiere.legacy.apache.ecs</c>, tools/src) is not ported, so the two inherited members this class uses are
/// carried by the class itself: <see cref="ElementType"/> and <see cref="TagText"/>. ECS rendering
/// (<c>Printable</c>/<c>Element.output</c>) and the rest of the <c>MultiPartElement</c> API are a documented gap, exactly
/// as the ECS stand-in of <see cref="WebDoc"/> documents; that stand-in should be pointed at this type when the element
/// tree is unified (not edited here).
/// </para>
/// <para>Language/JAR substitutions:</para>
/// <list type="bullet">
/// <item><c>getClass().getClassLoader().getResource(srcLocation)</c> (classpath/JAR resource) → the embedded manifest
/// resource of the assembly that declares this type. Java's slash-separated path is normalized to the dotted manifest
/// name, and because .NET prefixes the root namespace, a manifest name ending with that path is accepted too (the URL
/// <c>null</c> and "resource not found" paths are the same).</item>
/// <item><c>InputStreamReader</c>/<c>BufferedReader</c> over the URL stream → <see cref="StreamReader"/>: UTF-8, where
/// Java used the platform default charset (the same substitution <c>CLogFile</c> documents). Lines are concatenated
/// without separators, as in Java (<c>result += cssLine</c>).</item>
/// <item><c>java.util.logging.Logger</c> → <see cref="CLogger"/> (the port's logging layer, see <see cref="CLogMgt"/>);
/// <c>Logger.warning(String)</c> → <see cref="CLogger.Warning(string)"/>; the same two "failed to load html-src"
/// warnings are kept.</item>
/// <item>The Java <c>serialVersionUID</c> constant is dropped (no binary serialization in this port).</item>
/// </list>
/// </remarks>
public class StoredHtmlSrc
{
    /// <summary>Logger (Java's <c>protected static Logger log</c>).</summary>
    protected static readonly CLogger Log = CLogger.GetCLogger(typeof(StoredHtmlSrc));

    /// <summary>
    /// Load html-src (text) stored in JAR, e.g. to load a style-sheet.
    /// </summary>
    /// <param name="elementType">e.g. elementType=STYLE.</param>
    /// <param name="srcLocation">package/filename in SRC e.g. org/compiere/util/standard.css.</param>
    /// <remarks>
    /// todo if needed: also write for SinglePartElement and StringElement (Java note).
    /// </remarks>
    public StoredHtmlSrc(string elementType, string srcLocation)
    {
        ElementType = elementType;	//	Java: this.setElementType(elementType)

        var stream = GetResource(srcLocation);
        if (stream is null)
        {
            Log.Warning("failed to load html-src: " + srcLocation);
            return;
        }

        try
        {
            using (stream)
            using (var reader = new StreamReader(stream))
            {
                string? cssLine;
                var result = "";
                while ((cssLine = reader.ReadLine()) is not null)
                {
                    result += cssLine;
                }

                TagText = result;	//	Java: this.setTagText(result)
            }
        }
        catch (IOException)	//	Java: catch (IOException e1)
        {
            Log.Warning("failed to load html-src: " + srcLocation);
        }
    }

    /// <summary>Element type (Java ECS <c>getElementType()</c>/<c>setElementType(String)</c>).</summary>
    public string? ElementType { get; set; }

    /// <summary>Tag text (Java ECS <c>getTagText()</c>/<c>setTagText(String)</c>).</summary>
    public string? TagText { get; set; }

    /// <summary>
    /// Java <c>getClass().getClassLoader().getResource(srcLocation)</c>: opens the stored resource.
    /// </summary>
    /// <param name="srcLocation">Slash-separated resource path.</param>
    /// <returns>The resource stream, or <see langword="null"/> when it is not stored in the declaring assembly.</returns>
    private static Stream? GetResource(string srcLocation)
    {
        var assembly = typeof(StoredHtmlSrc).Assembly;
        var resourceName = srcLocation.Replace('/', '.');

        var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is not null)
        {
            return stream;
        }

        //	Java finds the resource anywhere on the classpath; .NET flattens the name with the root namespace in front.
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (name.EndsWith("." + resourceName, StringComparison.Ordinal))
            {
                return assembly.GetManifestResourceStream(name);
            }
        }

        return null;
    }
}
