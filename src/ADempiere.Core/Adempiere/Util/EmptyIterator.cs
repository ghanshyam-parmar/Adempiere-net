using System.Collections;

namespace Adempiere.Util;

/// <summary>
/// Provides an iterator over an empty sequence.
/// Port of <c>org.adempiere.util.EmptyIterator</c>.
/// </summary>
/// <remarks>
/// Deviation from Java: the original kept a single <c>Iterator&lt;Object&gt;</c> instance and cast it to
/// <c>Iterator&lt;E&gt;</c>, which is unchecked in Java but impossible in .NET (no covariance from
/// <c>IEnumerator&lt;object&gt;</c> to <c>IEnumerator&lt;T&gt;</c>). One singleton enumerator is therefore kept per
/// element type via a nested generic type.
/// <see cref="IEnumerator.Current"/> throws <see cref="InvalidOperationException"/> where Java's <c>next()</c>
/// throws <c>NoSuchElementException</c>.
/// </remarks>
public sealed class EmptyIterator
{
    private EmptyIterator()
    {
    }

    /// <summary>Returns the shared empty enumerator for <typeparamref name="T"/>.</summary>
    public static IEnumerator<T> GetInstance<T>() => Empty<T>.Instance;

    private sealed class Empty<T> : IEnumerator<T>
    {
        internal static readonly Empty<T> Instance = new();

        public T Current => throw new InvalidOperationException("The iterator is empty.");

        object? IEnumerator.Current => Current;

        public bool MoveNext() => false;

        public void Reset()
        {
        }

        public void Dispose()
        {
        }
    }
}
