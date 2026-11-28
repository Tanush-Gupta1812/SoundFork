using SoundFork.Core.Dsp;
using Xunit;

namespace SoundFork.Core.Tests;

public sealed class SampleFormatConverterTests
{
    [Fact]
    public void Pcm16RoundTrip_PreservesSignalWithinQuantization()
    {
        AudioFormat fmt = new(48000, 2, 16, IsFloat: false);
        float[] input = [0.0f, 0.5f, -0.5f, 1.0f];
        byte[] bytes = new byte[input.Length * 2];
        float[] output = new float[input.Length];

        SampleFormatConverter.ConvertFloatToBytes(input, bytes, fmt, frameCount: 2);
        SampleFormatConverter.ConvertBytesToFloat(bytes, fmt, output, frameCount: 2);

        for (int i = 0; i < input.Length; i++)
        {
            Assert.InRange(output[i], input[i] - 0.001f, input[i] + 0.001f);
        }
    }

    [Fact]
    public void RemapChannels_MonoToStereoAndBack_WorksCorrectly()
    {
        float[] mono = [0.25f, -0.75f];
        float[] stereo = new float[4];
        SampleFormatConverter.RemapChannels(mono, 1, stereo, 2, frameCount: 2);
        Assert.Equal([0.25f, 0.25f, -0.75f, -0.75f], stereo);

        float[] downmixed = new float[2];
        SampleFormatConverter.RemapChannels(stereo, 2, downmixed, 1, frameCount: 2);
        Assert.Equal([0.25f, -0.75f], downmixed);
    }
}
