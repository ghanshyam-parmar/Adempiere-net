namespace org.zkoss.image
{
    /// <summary>
    /// Minimal stand-in for the ZK <c>org.zkoss.image.AImage</c> used by the ported editor factory: it carries the
    /// image bytes (the ZK client image rendering is not ported).
    /// </summary>
    public class AImage
    {
        /// <summary>Java ctor <c>AImage(String name, byte[] image)</c>: the name is not used by the port.</summary>
        public AImage(string? name, byte[]? image)
        {
            Name = name;
            ImageData = image;
        }

        /// <summary>Java ctor <c>AImage(String name, InputStream is)</c>: reads the image bytes from the stream.</summary>
        public AImage(string? name, Stream? stream)
        {
            Name = name;
            if (stream != null)
            {
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                ImageData = buffer.ToArray();
            }
        }

        /// <summary>The optional image name.</summary>
        public string? Name { get; }

        /// <summary>The image bytes (Java <c>getByteData()</c>).</summary>
        public byte[]? ImageData { get; }

        /// <summary>Java <c>getByteData()</c>.</summary>
        public byte[]? getByteData() => ImageData;
    }
}
