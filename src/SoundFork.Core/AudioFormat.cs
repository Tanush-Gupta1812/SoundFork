namespace SoundFork.Core;

public readonly record struct AudioFormat(
    int SampleRate,
    int Channels,
    int BitsPerSample,
    bool IsFloat)
{
    public int BytesPerSample => BitsPerSample / 8;

    public int BlockAlign => Channels * BytesPerSample;
}
