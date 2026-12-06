using System.Buffers;
using System.Runtime.InteropServices;

namespace FlyerFlipper.Core.Imaging;

/// <summary>
/// Where pixel buffers get their memory (decision 30g). Outside a <see cref="Scope"/> they are ordinary
/// managed arrays. Inside one, they are native memory, freed when the scope ends.
/// </summary>
/// <remarks>
/// Every pixel array is big enough for the large object heap, and filling that heap starts a full (gen 2)
/// collection: making thumbnails for a big folder set one off every few images. A store job decodes,
/// processes and copies the result into a display image, after which none of its buffers are needed, so
/// the job runs inside a scope and its pixels never touch the managed heap. A buffer allocated in a scope
/// must not be used after the scope ends; nothing it is handed to may keep it.
/// Scopes belong to the thread that began them. Allocations on other threads get managed arrays.
/// </remarks>
public static class PixelMemory
{
    [ThreadStatic]
    private static Scope? t_current;

    /// <summary>Whether allocations on this thread currently come from a scope.</summary>
    public static bool InScope => t_current is not null;

    /// <summary>Starts a scope on this thread; dispose it, on the same thread, to free what it allocated.</summary>
    public static Scope BeginScope() => t_current = new Scope(t_current);

    /// <summary><paramref name="length"/> zeroed bytes: native in a scope, a managed array outside one.</summary>
    public static Memory<byte> Allocate(long length)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(length, Array.MaxLength);
        return t_current is { } scope ? scope.Allocate((int)length) : new byte[length];
    }

    public sealed class Scope : IDisposable
    {
        private readonly Scope? _outer;
        private readonly int _threadId = Environment.CurrentManagedThreadId;
        private readonly List<NativeBuffer> _buffers = [];
        private bool _disposed;

        internal Scope(Scope? outer) => _outer = outer;

        internal Memory<byte> Allocate(int length)
        {
            var buffer = new NativeBuffer(length);
            _buffers.Add(buffer);
            return buffer.Memory;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            if (Environment.CurrentManagedThreadId != _threadId || !ReferenceEquals(t_current, this))
            {
                throw new InvalidOperationException("Pixel memory scopes must end on their own thread, innermost first.");
            }

            _disposed = true;
            t_current = _outer;
            foreach (var buffer in _buffers)
            {
                ((IDisposable)buffer).Dispose();
            }

            _buffers.Clear();
        }
    }

    /// <summary>Zeroed native memory. Using it once freed throws, rather than reading freed memory.</summary>
    private sealed unsafe class NativeBuffer(int length) : MemoryManager<byte>
    {
        private byte* _pointer = (byte*)NativeMemory.AllocZeroed((nuint)Math.Max(length, 1));

        public override Span<byte> GetSpan() => new(Pointer(), length);

        public override MemoryHandle Pin(int elementIndex = 0)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(elementIndex);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(elementIndex, length);
            return new MemoryHandle(Pointer() + elementIndex);
        }

        public override void Unpin()
        {
        }

        private byte* Pointer()
        {
            ObjectDisposedException.ThrowIf(_pointer is null, this);
            return _pointer;
        }

        protected override void Dispose(bool disposing)
        {
            if (_pointer is not null)
            {
                NativeMemory.Free(_pointer);
                _pointer = null;
            }
        }
    }
}
