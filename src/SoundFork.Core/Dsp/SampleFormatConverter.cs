using System.Runtime.InteropServices;

namespace SoundFork.Core.Dsp;

/// <summary>
/// Zero-allocation sample format and channel layout conversions.
/// </summary>
public static class SampleFormatConverter
{
    public static void ConvertBytesToFloat(
        ReadOnlySpan<byte> sourceBytes,
        AudioFormat sourceFormat,
        Span<float> destinationFloat,
        int frameCount)
    {
        int sampleCount = frameCount * sourceFormat.Channels;
        if (sourceFormat.IsFloat && sourceFormat.BitsPerSample == 32)
        {
            ReadOnlySpan<float> srcFloats = MemoryMarshal.Cast<byte, float>(sourceBytes);
            srcFloats.Slice(0, sampleCount).CopyTo(destinationFloat);
            return;
        }

        if (!sourceFormat.IsFloat && sourceFormat.BitsPerSample == 16)
        {
            ReadOnlySpan<short> srcShorts = MemoryMarshal.Cast<byte, short>(sourceBytes);
            const float scale = 1.0f / 32768.0f;
            for (int i = 0; i < sampleCount; i++)
            {
                destinationFloat[i] = srcShorts[i] * scale;
            }

            return;
        }

        if (!sourceFormat.IsFloat && sourceFormat.BitsPerSample == 24)
        {
            const float scale = 1.0f / 8388608.0f;
            for (int i = 0; i < sampleCount; i++)
            {
                int offset = i * 3;
                int raw = sourceBytes[offset] | (sourceBytes[offset + 1] << 8) | ((sbyte)sourceBytes[offset + 2] << 16);
                destinationFloat[i] = raw * scale;
            }

            return;
        }

        if (!sourceFormat.IsFloat && sourceFormat.BitsPerSample == 32)
        {
            ReadOnlySpan<int> srcInts = MemoryMarshal.Cast<byte, int>(sourceBytes);
            const double scale = 1.0 / 2147483648.0;
            for (int i = 0; i < sampleCount; i++)
            {
                destinationFloat[i] = (float)(srcInts[i] * scale);
            }

            return;
        }

        throw new NotSupportedException($"Unsupported source format: {sourceFormat}");
    }

    public static void ConvertFloatToBytes(
        ReadOnlySpan<float> sourceFloat,
        Span<byte> destinationBytes,
        AudioFormat targetFormat,
        int frameCount)
    {
        int sampleCount = frameCount * targetFormat.Channels;
        if (targetFormat.IsFloat && targetFormat.BitsPerSample == 32)
        {
            Span<float> dstFloats = MemoryMarshal.Cast<byte, float>(destinationBytes);
            sourceFloat.Slice(0, sampleCount).CopyTo(dstFloats);
            return;
        }

        if (!targetFormat.IsFloat && targetFormat.BitsPerSample == 16)
        {
            Span<short> dstShorts = MemoryMarshal.Cast<byte, short>(destinationBytes);
            for (int i = 0; i < sampleCount; i++)
            {
                float clamped = Math.Clamp(sourceFloat[i], -1.0f, 1.0f);
                dstShorts[i] = (short)Math.Round(clamped * 32767.0f);
            }

            return;
        }

        if (!targetFormat.IsFloat && targetFormat.BitsPerSample == 24)
        {
            for (int i = 0; i < sampleCount; i++)
            {
                float clamped = Math.Clamp(sourceFloat[i], -1.0f, 1.0f);
                int sample = (int)Math.Round(clamped * 8388607.0f);
                int offset = i * 3;
                destinationBytes[offset] = (byte)(sample & 0xFF);
                destinationBytes[offset + 1] = (byte)((sample >> 8) & 0xFF);
                destinationBytes[offset + 2] = (byte)((sample >> 16) & 0xFF);
            }

            return;
        }

        if (!targetFormat.IsFloat && targetFormat.BitsPerSample == 32)
        {
            Span<int> dstInts = MemoryMarshal.Cast<byte, int>(destinationBytes);
            for (int i = 0; i < sampleCount; i++)
            {
                float clamped = Math.Clamp(sourceFloat[i], -1.0f, 1.0f);
                dstInts[i] = (int)Math.Round(clamped * 2147483647.0);
            }

            return;
        }

        throw new NotSupportedException($"Unsupported target format: {targetFormat}");
    }

    public static void RemapChannels(
        ReadOnlySpan<float> source,
        int sourceChannels,
        Span<float> destination,
        int destinationChannels,
        int frameCount)
    {
        if (sourceChannels == destinationChannels)
        {
            source.Slice(0, frameCount * sourceChannels).CopyTo(destination);
            return;
        }

        if (sourceChannels == 1 && destinationChannels >= 2)
        {
            for (int f = 0; f < frameCount; f++)
            {
                float s = source[f];
                int dstBase = f * destinationChannels;
                destination[dstBase] = s;
                destination[dstBase + 1] = s;
                for (int ch = 2; ch < destinationChannels; ch++)
                {
                    destination[dstBase + ch] = 0.0f;
                }
            }

            return;
        }

        if (sourceChannels >= 2 && destinationChannels == 1)
        {
            float inv = 1.0f / sourceChannels;
            for (int f = 0; f < frameCount; f++)
            {
                int srcBase = f * sourceChannels;
                float sum = 0.0f;
                for (int ch = 0; ch < sourceChannels; ch++)
                {
                    sum += source[srcBase + ch];
                }

                destination[f] = sum * inv;
            }

            return;
        }

        int copyChannels = Math.Min(sourceChannels, destinationChannels);
        for (int f = 0; f < frameCount; f++)
        {
            int srcBase = f * sourceChannels;
            int dstBase = f * destinationChannels;
            for (int ch = 0; ch < copyChannels; ch++)
            {
                destination[dstBase + ch] = source[srcBase + ch];
            }

            for (int ch = copyChannels; ch < destinationChannels; ch++)
            {
                destination[dstBase + ch] = 0.0f;
            }
        }
    }
}
