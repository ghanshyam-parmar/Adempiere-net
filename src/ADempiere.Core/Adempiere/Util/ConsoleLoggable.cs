namespace Adempiere.Util;

/// <summary>
/// An <see cref="ILoggable"/> that writes to a <see cref="TextWriter"/> (the console by default).
/// Port of <c>org.adempiere.util.ConsoleLoggable</c>.
/// </summary>
public class ConsoleLoggable : ILoggable
{
    private readonly TextWriter output;

    /// <summary>Creates a loggable writing to <see cref="Console.Out"/>.</summary>
    public ConsoleLoggable()
        : this(Console.Out)
    {
    }

    /// <summary>Creates a loggable writing to <paramref name="output"/>.</summary>
    public ConsoleLoggable(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        this.output = output;
    }

    /// <inheritdoc />
    public void AddLog(string? msg) => output.WriteLine(msg);
}
