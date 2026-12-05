namespace Novolis.Audio.Core;

/// <inheritdoc cref="IWavDecoder" />
public sealed class WavDecoder : IWavDecoder
{
    /// <inheritdoc />
    public PcmBuffer Decode(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new BinaryReader(stream, System.Text.Encoding.ASCII, leaveOpen: true);
        WavRiffParse.ReadWaveContainer(reader, stream);
        var header = WavRiffParse.ReadChunks(stream, reader);
        var format = new PcmFormat((int)header.SampleRate, header.Channels, PcmSampleFormat.Int16);
        var frameCount = header.Data.Length / format.BytesPerFrame;
        return new PcmBuffer(format, header.Data, frameCount);
    }

    /// <inheritdoc />
    public PcmBuffer DecodeFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Decode(stream);
    }

}
