using System.Runtime.InteropServices;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Imaging;

/// <summary>Pixel buffers from native memory inside a scope, managed arrays outside one (decision 30g).</summary>
public class PixelMemoryTests
{
    [Fact]
    public void OutsideAScope_BuffersAreManagedArrays()
    {
        var memory = PixelMemory.Allocate(1000);

        Assert.False(PixelMemory.InScope);
        Assert.True(MemoryMarshal.TryGetArray<byte>(memory, out var array));
        Assert.Equal(1000, array.Count);
    }

    [Fact]
    public void InsideAScope_BuffersAreZeroedNativeMemory_FreedWhenItEnds()
    {
        Memory<byte> memory;
        using (PixelMemory.BeginScope())
        {
            Assert.True(PixelMemory.InScope);
            memory = PixelMemory.Allocate(200_000);

            Assert.False(MemoryMarshal.TryGetArray<byte>(memory, out _));
            Assert.Equal(200_000, memory.Length);
            Assert.True(memory.Span.IndexOfAnyExcept((byte)0) < 0);
            memory.Span.Fill(7); // writable
        }

        Assert.False(PixelMemory.InScope);
        Assert.Throws<ObjectDisposedException>(() => memory.Span.Length);
        Assert.Throws<ObjectDisposedException>(() => memory.Pin());
    }

    [Fact]
    public void ScopesNest_AndEachFreesOnlyItsOwn()
    {
        using var outer = PixelMemory.BeginScope();
        var kept = PixelMemory.Allocate(16);
        Memory<byte> inner;
        using (PixelMemory.BeginScope())
        {
            inner = PixelMemory.Allocate(16);
        }

        Assert.True(PixelMemory.InScope);
        Assert.Throws<ObjectDisposedException>(() => inner.Span.Length);
        Assert.Equal(16, kept.Span.Length);
    }

    [Fact]
    public void AScope_DoesNotReachOtherThreads()
    {
        using var scope = PixelMemory.BeginScope();

        // A thread of its own: waiting on a Task.Run from a pool thread can run it inline, on this thread.
        Memory<byte> elsewhere = default;
        var thread = new Thread(() => elsewhere = PixelMemory.Allocate(16));
        thread.Start();
        thread.Join();

        Assert.True(MemoryMarshal.TryGetArray<byte>(elsewhere, out _));
    }

    [Fact]
    public void EndingAnOuterScopeFirst_Throws()
    {
        var outer = PixelMemory.BeginScope();
        var inner = PixelMemory.BeginScope();

        Assert.Throws<InvalidOperationException>(outer.Dispose);

        inner.Dispose();
        outer.Dispose();
        Assert.False(PixelMemory.InScope);
    }

    /// <summary>The decode writes straight into the buffer, so in a scope a load is GC-free pixels.</summary>
    [Fact]
    public void ADecodeInAScope_IsNativeAndMatchesOneOutside()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "a.png");
        using (var bitmap = SkiaTestImages.CreateDistinct3x2())
        {
            File.WriteAllBytes(path, SkiaTestImages.Encode(bitmap, SkiaSharp.SKEncodedImageFormat.Png));
        }

        var reference = new ImageReference(path);
        var loader = new SkiaImageLoader();
        var managed = loader.Load(reference).Buffer.Pixels.ToArray();

        using (PixelMemory.BeginScope())
        {
            var buffer = loader.Load(reference).Buffer;

            Assert.False(MemoryMarshal.TryGetArray(buffer.Pixels, out _));
            Assert.Equal(managed, buffer.Pixels.ToArray());
        }
    }
}
