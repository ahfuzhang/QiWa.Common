using System.Text;
using QiWa.Common;
using Xunit;

namespace QiWa.Common.Tests;

/// <summary>
/// AppendNoCheck must produce exactly the same bytes as Append once the room has been reserved with Extend,
/// and must stay memory safe (throw, not corrupt) when the caller under-reserves.
/// </summary>
public class AppendNoCheckTests
{
    [Fact]
    public void Byte_MatchesAppend()
    {
        var a = new RentedBuffer(1);
        var b = new RentedBuffer(1);
        b.Extend(256);
        for (int i = 0; i < 256; i++)
        {
            a.Append((byte)i);
            b.AppendNoCheck((byte)i);
        }
        Assert.Equal(a.AsSpan().ToArray(), b.AsSpan().ToArray());
        a.Dispose(); b.Dispose();
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("中文和emoji😀")]
    [InlineData("\ud800 lone surrogate")]
    public void String_MatchesAppend(string s)
    {
        var a = new RentedBuffer(1);
        var b = new RentedBuffer(1);
        a.Append("x"); a.Append(s);
        b.Extend(1 + Encoding.UTF8.GetByteCount(s));
        b.AppendNoCheck("x"); b.AppendNoCheck(s);
        Assert.Equal(a.AsSpan().ToArray(), b.AsSpan().ToArray());
        a.Dispose(); b.Dispose();
    }

    [Fact]
    public void String_Null_IsNoop()
    {
        var b = new RentedBuffer(1);
        Assert.False(b.AppendNoCheck((string)null!).Err());
        Assert.Equal(0, b.Length);
        b.Dispose();
    }

    [Fact]
    public void Span_MatchesAppend()
    {
        byte[] data = Enumerable.Range(0, 1000).Select(i => (byte)(i * 7)).ToArray();
        var a = new RentedBuffer(1);
        var b = new RentedBuffer(1);
        a.Append(data); a.Append(ReadOnlySpan<byte>.Empty);
        b.Extend(data.Length);
        b.AppendNoCheck(data); b.AppendNoCheck(ReadOnlySpan<byte>.Empty);
        Assert.Equal(a.AsSpan().ToArray(), b.AsSpan().ToArray());
        a.Dispose(); b.Dispose();
    }

    [Fact]
    public void Numbers_And_Bool_MatchAppend()
    {
        var a = new RentedBuffer(1);
        var b = new RentedBuffer(1);
        foreach (long v in new[] { 0L, -1L, long.MinValue, long.MaxValue, 1234567890123L })
        {
            a.Append(v);
            b.Extend(20); Assert.False(b.AppendNoCheck(v).Err());
        }
        foreach (ulong v in new[] { 0UL, ulong.MaxValue, 42UL })
        {
            a.Append(v);
            b.Extend(20); Assert.False(b.AppendNoCheck(v).Err());
        }
        foreach (double v in new[] { 0.0, -1.5, double.MaxValue, double.Epsilon, double.NaN, 3.141592653589793 })
        {
            a.Append(v);
            b.Extend(64); Assert.False(b.AppendNoCheck(v).Err());
        }
        foreach (bool v in new[] { true, false })
        {
            a.Append(v);
            b.Extend(5); b.AppendNoCheck(v);
        }
        Assert.Equal(Encoding.UTF8.GetString(a.AsSpan()), Encoding.UTF8.GetString(b.AsSpan()));
        a.Dispose(); b.Dispose();
    }

    [Fact]
    public void Number_WithoutRoom_ReturnsError()
    {
        var b = new RentedBuffer(1);
        b.Length = b.Data.Length; // buffer full
        Assert.True(b.AppendNoCheck(long.MinValue).Err());
        Assert.Equal(b.Data.Length, b.Length);
        b.Dispose();
    }

    [Fact]
    public void WithoutRoom_Throws_InsteadOfCorrupting()
    {
        var b = new RentedBuffer(1);
        b.Length = b.Data.Length; // buffer full
        Assert.ThrowsAny<Exception>(() => { var x = b; x.AppendNoCheck((byte)1); });
        Assert.ThrowsAny<Exception>(() => { var x = b; x.AppendNoCheck(new byte[] { 1, 2 }); });
        Assert.ThrowsAny<Exception>(() => { var x = b; x.AppendNoCheck("ab"); });
        b.Dispose();
    }

    [Fact]
    public void WriteVarintNoCheck_MatchesWriteVarint()
    {
        var a = new RentedBuffer(1);
        var b = new RentedBuffer(1);
        for (int shift = 0; shift < 64; shift++)
        {
            foreach (ulong v in new[] { (1UL << shift) - 1, 1UL << shift, (1UL << shift) + 1 })
            {
                ProtobufUtils.WriteVarint(ref a, v);
                b.Extend(10);
                ProtobufUtils.WriteVarintNoCheck(ref b, v);
            }
        }
        ProtobufUtils.WriteVarint(ref a, ulong.MaxValue);
        b.Extend(10);
        ProtobufUtils.WriteVarintNoCheck(ref b, ulong.MaxValue);
        Assert.Equal(a.AsSpan().ToArray(), b.AsSpan().ToArray());
        a.Dispose(); b.Dispose();
    }
}
