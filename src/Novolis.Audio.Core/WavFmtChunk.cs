namespace Novolis.Audio.Core;

internal readonly record struct WavFmtChunkFields(
    ushort AudioFormat,
    ushort Channels,
    uint SampleRate,
    ushort BitsPerSample);

internal static class WavFmtChunk
{
    internal static WavFmtChunkFields Read(BinaryReader reader, Stream stream, uint chunkSize)
    {
        var audioFormat = reader.ReadUInt16();
        var channels = reader.ReadUInt16();
        var sampleRate = reader.ReadUInt32();
        _ = reader.ReadUInt32();
        _ = reader.ReadUInt16();
        var bitsPerSample = reader.ReadUInt16();
        if (chunkSize > 16)
            stream.Position += chunkSize - 16;

        return new WavFmtChunkFields(audioFormat, channels, sampleRate, bitsPerSample);
    }

    internal static void ValidatePcm(ushort audioFormat, ushort bitsPerSample)
    {
        if (audioFormat != 1)
            throw new NotSupportedException($"WAV format {audioFormat} is not supported (PCM only).");
        if (bitsPerSample != 16)
            throw new NotSupportedException($"Only 16-bit PCM is supported (got {bitsPerSample}).");
    }
}