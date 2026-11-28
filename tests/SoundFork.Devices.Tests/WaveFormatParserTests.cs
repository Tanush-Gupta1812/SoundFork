using System.Runtime.InteropServices;
using SoundFork.Core;
using SoundFork.Devices.Interop;
using Xunit;

namespace SoundFork.Devices.Tests;

public sealed class WaveFormatParserTests
{
    [Fact]
    public void Parse_PackedWaveFormatExtensibleIeeeFloat_DetectsIsFloatTrue()
    {
        byte[] raw = new byte[40];
        // wFormatTag = 0xFFFE (WAVE_FORMAT_EXTENSIBLE)
        BitConverter.GetBytes(WasapiConstants.WaveFormatExtensibleTag).CopyTo(raw, 0);
        // nChannels = 2
        BitConverter.GetBytes((ushort)2).CopyTo(raw, 2);
        // nSamplesPerSec = 48000
        BitConverter.GetBytes(48000u).CopyTo(raw, 4);
        // nAvgBytesPerSec = 384000
        BitConverter.GetBytes(384000u).CopyTo(raw, 8);
        // nBlockAlign = 8
        BitConverter.GetBytes((ushort)8).CopyTo(raw, 12);
        // wBitsPerSample = 32
        BitConverter.GetBytes((ushort)32).CopyTo(raw, 14);
        // cbSize = 22
        BitConverter.GetBytes((ushort)22).CopyTo(raw, 16);
        // wValidBitsPerSample = 32 (offset 18)
        BitConverter.GetBytes((ushort)32).CopyTo(raw, 18);
        // dwChannelMask = 3 (offset 20)
        BitConverter.GetBytes(3u).CopyTo(raw, 20);
        // SubFormat = KSDATAFORMAT_SUBTYPE_IEEE_FLOAT (offset 24)
        WasapiConstants.KsDataFormatSubtypeIeeeFloat.ToByteArray().CopyTo(raw, 24);

        nint ptr = Marshal.AllocHGlobal(raw.Length);
        try
        {
            Marshal.Copy(raw, 0, ptr, raw.Length);
            AudioFormat parsed = WaveFormatParser.Parse(ptr);
            Assert.Equal(48000, parsed.SampleRate);
            Assert.Equal(2, parsed.Channels);
            Assert.Equal(32, parsed.BitsPerSample);
            Assert.True(parsed.IsFloat);
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }
}
