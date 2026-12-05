namespace Novolis.Audio.Core;

internal static class WavRiffParse
{
    internal readonly record struct WavPcmHeader(ushort Channels, uint SampleRate, ReadOnlyMemory<byte> Data);

    public static void ReadWaveContainer(BinaryReader reader, Stream stream)
    {
        if (ReadFourCC(reader) != "RIFF")
            throw new InvalidDataException("Not a RIFF WAV file.");
        _ = reader.ReadUInt32();
        if (ReadFourCC(reader) != "WAVE")
            throw new InvalidDataException("Not a WAVE file.");
    }

    public static WavPcmHeader ReadChunks(Stream stream, BinaryReader reader)
    {
        var state = new ChunkParseState();
        while (stream.Position < stream.Length)
        {
            var chunkId = ReadFourCC(reader);
            var chunkSize = reader.ReadUInt32();
            if (chunkId == "fmt ")
                WavFmtChunk.Read(reader, stream, chunkSize, state);
            else if (chunkId == "data")
                state.Data = reader.ReadBytes((int)chunkSize);
            else
                stream.Position += chunkSize;
        }

        WavFmtChunk.ValidatePcm(state.AudioFormat, state.BitsPerSample);
        return new WavPcmHeader(state.Channels, state.SampleRate, state.Data);
    }

    internal sealed class ChunkParseState
    {
        public ushort AudioFormat { get; set; }
        public ushort Channels { get; set; }
        public uint SampleRate { get; set; }
        public ushort BitsPerSample { get; set; }
        public ReadOnlyMemory<byte> Data { get; set; }
    }

    private static string ReadFourCC(BinaryReader reader)
    {
        var bytes = reader.ReadBytes(4);
        return System.Text.Encoding.ASCII.GetString(bytes);
    }
}

internal static class WavFmtChunk
{
    internal static void Read(BinaryReader reader, Stream stream, uint chunkSize, WavRiffParse.ChunkParseState state)
    {
        state.AudioFormat = reader.ReadUInt16();
        state.Channels = reader.ReadUInt16();
        state.SampleRate = reader.ReadUInt32();
        _ = reader.ReadUInt32();
        _ = reader.ReadUInt16();
        state.BitsPerSample = reader.ReadUInt16();
        if (chunkSize > 16)
            stream.Position += chunkSize - 16;
    }

    internal static void ValidatePcm(ushort audioFormat, ushort bitsPerSample)
    {
        if (audioFormat != 1)
            throw new NotSupportedException($"WAV format {audioFormat} is not supported (PCM only).");
        if (bitsPerSample != 16)
            throw new NotSupportedException($"Only 16-bit PCM is supported (got {bitsPerSample}).");
    }
}