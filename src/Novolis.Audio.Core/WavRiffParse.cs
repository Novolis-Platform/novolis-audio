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
        WavFmtChunkFields? fmt = null;
        ReadOnlyMemory<byte> data = default;

        while (stream.Position < stream.Length)
        {
            var chunkId = ReadFourCC(reader);
            var chunkSize = reader.ReadUInt32();
            if (chunkId == "fmt ")
                fmt = WavFmtChunk.Read(reader, stream, chunkSize);
            else if (chunkId == "data")
                data = reader.ReadBytes((int)chunkSize);
            else
                stream.Position += chunkSize;
        }

        if (fmt is null)
            throw new InvalidDataException("WAV file has no fmt chunk.");

        var fields = fmt.Value;
        WavFmtChunk.ValidatePcm(fields.AudioFormat, fields.BitsPerSample);
        return new WavPcmHeader(fields.Channels, fields.SampleRate, data);
    }

    private static string ReadFourCC(BinaryReader reader)
    {
        var bytes = reader.ReadBytes(4);
        return System.Text.Encoding.ASCII.GetString(bytes);
    }
}