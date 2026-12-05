using System.Diagnostics.CodeAnalysis;
using Novolis.Audio.Voice.EdgeTts;

namespace Novolis.Manuscript.Export.Audio;

/// <summary><see cref="ISynthesizer"/> backed by <see cref="EdgeTtsClient"/>.</summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Edge TTS network I/O.")]
public sealed class EdgeTtsSynthesizer : ISynthesizer, IDisposable
{
    readonly EdgeTtsClient _client;
    readonly bool _ownsClient;

    /// <summary>Creates a synthesizer with a dedicated <see cref="EdgeTtsClient"/>.</summary>
    public EdgeTtsSynthesizer()
        : this(new EdgeTtsClient(), ownsClient: true)
    {
    }

    /// <summary>Creates a synthesizer that uses the provided client (not disposed).</summary>
    public EdgeTtsSynthesizer(EdgeTtsClient client)
        : this(client, ownsClient: false)
    {
    }

    EdgeTtsSynthesizer(EdgeTtsClient client, bool ownsClient)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _ownsClient = ownsClient;
    }

    /// <inheritdoc />
    public Task<byte[]> SynthesizeToMp3Async(
        string text,
        VoiceSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentNullException.ThrowIfNull(settings);
        return _client.SynthesizeToMp3Async(text, ToEdgeTtsOptions(settings), cancellationToken);
    }

    /// <inheritdoc />
    public Task SaveMp3Async(
        string text,
        string path,
        VoiceSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(settings);
        return _client.SaveMp3Async(text, path, ToEdgeTtsOptions(settings), cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsClient)
            _client.Dispose();
    }

    static EdgeTtsSynthesisOptions ToEdgeTtsOptions(VoiceSettings settings) => new()
    {
        Voice = ResolveEdgeVoice(settings.Voice),
        Rate = new ProsodyPercent(settings.RatePercent),
        Pitch = new ProsodyHertz(settings.PitchHertz),
        Volume = new ProsodyPercent(settings.VolumePercent),
    };

    static EdgeVoice ResolveEdgeVoice(string? shortName)
    {
        if (EdgeVoiceCatalog.TryParse(shortName, out var voice))
            return voice;

        if (!string.IsNullOrWhiteSpace(shortName)
            && shortName.Contains("Multilingual", StringComparison.OrdinalIgnoreCase))
        {
            var trimmed = shortName.Replace("Multilingual", string.Empty, StringComparison.OrdinalIgnoreCase);
            if (EdgeVoiceCatalog.TryParse(trimmed, out voice))
                return voice;
        }

        return EdgeVoice.EnUsAva;
    }
}
