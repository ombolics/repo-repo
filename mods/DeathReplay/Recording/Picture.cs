namespace DeathReplay.Recording;

/// <summary>One frame. The JPEG arrives a moment after the frame was taken, from another thread; null until then.</summary>
internal sealed class Picture
{
    private volatile byte[]? _jpeg;

    public byte[]? Jpeg
    {
        get => _jpeg;
        set => _jpeg = value;
    }
}
