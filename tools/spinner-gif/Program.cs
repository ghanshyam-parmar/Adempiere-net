using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

int size = 64, frames = 12;

// GIF has 1-bit transparency, so an alpha ramp cannot be stored: blend the fade against a solid background instead.
var background = new Rgba32(243, 243, 243);
var dot = new Rgba32(0, 120, 215); // Windows Blue

using var gif = new Image<Rgba32>(size, size, background);
gif.Metadata.GetGifMetadata().RepeatCount = 0; // Loop forever

for (int f = 0; f < frames; f++)
{
    using var frame = new Image<Rgba32>(size, size, background);
    frame.Mutate(ctx =>
    {
        for (int i = 0; i < frames; i++)
        {
            double angle = (i * 360.0 / frames) * Math.PI / 180.0;
            float x = size / 2f + (float)(Math.Cos(angle) * 20);
            float y = size / 2f + (float)(Math.Sin(angle) * 20);
            byte alpha = (byte)(255 * ((i - f + frames) % frames) / (float)frames);
            var blended = new Rgba32(
                (byte)((dot.R * alpha + background.R * (255 - alpha)) / 255),
                (byte)((dot.G * alpha + background.G * (255 - alpha)) / 255),
                (byte)((dot.B * alpha + background.B * (255 - alpha)) / 255),
                (byte)255);
            ctx.Fill(blended, new EllipsePolygon(x, y, 4.5f));
        }
    });

    var frameMeta = frame.Frames.RootFrame.Metadata.GetGifMetadata();
    frameMeta.FrameDelay = 7; // 70 ms per frame (GIF delay is in 1/100 s)
    frameMeta.DisposalMethod = GifDisposalMethod.RestoreToBackground;
    gif.Frames.AddFrame(frame.Frames.RootFrame); // AddFrame clones the frame
}

gif.Frames.RemoveFrame(0); // drop the blank frame the Image<Rgba32>(size, size) constructor created

var outPath = System.IO.Path.Combine(AppContext.BaseDirectory, "spinner-fixed.gif");
gif.Save(outPath, new GifEncoder());
Console.WriteLine($"saved {outPath}");
Console.WriteLine($"frames={gif.Frames.Count} size={gif.Width}x{gif.Height} repeat={gif.Metadata.GetGifMetadata().RepeatCount}");
