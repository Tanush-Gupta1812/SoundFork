using System.Runtime.InteropServices;
using SoundFork.Core;
using SoundFork.Devices.Interop;

namespace SoundFork.Devices;

internal static class WaveFormatParser
{
    public static AudioFormat Parse(nint waveFormatPtr)
    {
        if (waveFormatPtr == nint.Zero)
        {
            throw new ArgumentNullException(nameof(waveFormatPtr));
        }

        WaveFormatEx wf = Marshal.PtrToStructure<WaveFormatEx>(waveFormatPtr);
        bool isFloat = wf.wFormatTag == WasapiConstants.WaveFormatIeeeFloat;

        if (wf.wFormatTag == WasapiConstants.WaveFormatExtensibleTag && wf.cbSize >= 22)
        {
            WaveFormatExtensible ext = Marshal.PtrToStructure<WaveFormatExtensible>(waveFormatPtr);
            isFloat = ext.SubFormat == WasapiConstants.KsDataFormatSubtypeIeeeFloat;
        }

        return new AudioFormat(
            (int)wf.nSamplesPerSec,
            wf.nChannels,
            wf.wBitsPerSample,
            isFloat);
    }

    public static long ProfileToHnsDuration(BufferProfile profile)
    {
        int ms = profile switch
        {
            BufferProfile.LowLatency => 20,
            BufferProfile.Balanced => 40,
            BufferProfile.Stable => 80,
            _ => 40
        };

        return ms * 10_000L;
    }
}
