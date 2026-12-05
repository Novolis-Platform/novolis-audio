using Novolis.Audio.Core;

namespace Novolis.Audio.Midi;

/// <summary>Higher-quality offline instrument renderer (additive / Karplus / filtered analog).</summary>
public static class MidiSynth
{
    public static float FrequencyFromMidi(int midiNumber) =>
        440f * MathF.Pow(2f, (midiNumber - 69) / 12f);

    public static PcmBuffer RenderNote(
        PcmFormat format,
        InstrumentPatch patch,
        int midiNumber,
        TimeSpan holdDuration,
        int velocity = 100)
    {
        ArgumentNullException.ThrowIfNull(patch);
        if (format.SampleFormat != PcmSampleFormat.Int16 || format.Channels != 1)
            throw new NotSupportedException("MidiSynth supports mono Int16 only.");
        if (midiNumber is < 0 or > 127)
            throw new ArgumentOutOfRangeException(nameof(midiNumber));

        velocity = Math.Clamp(velocity, 1, 127);
        holdDuration = TimeSpan.FromSeconds(Math.Max(0.03, holdDuration.TotalSeconds));

        if (SoundFontEngine.TryRenderNote(format, patch, midiNumber, holdDuration, velocity) is { } sf)
            return sf;

        var attack = Math.Max(0.002f, patch.AttackSeconds);
        var decay = Math.Max(0.01f, patch.DecaySeconds);
        var release = Math.Max(0.02f, patch.ReleaseSeconds);
        var hold = (float)holdDuration.TotalSeconds;
        var total = Math.Max(attack + decay + release, attack + Math.Max(0, hold - attack) + release);
        var frames = Math.Max(1, (int)(format.SampleRate * total));
        var samples = new float[frames];
        var freq = FrequencyFromMidi(midiNumber) * MathF.Pow(2f, patch.DetuneCents / 1200f);
        var vel = velocity / 127f;
        var bright = Math.Clamp(patch.Brightness * (0.55f + 0.45f * vel), 0.05f, 1f);
        var seed = HashCode.Combine(midiNumber, patch.Id.GetHashCode(StringComparison.Ordinal));

        MidiSynthPatchRender.RenderPatchSamples(
            samples,
            format.SampleRate,
            patch,
            freq,
            bright,
            vel * patch.Gain,
            seed,
            attack,
            decay,
            patch.SustainLevel,
            hold,
            release);

        MidiSynthWaveforms.ApplyDcBlockAndLimit(samples);
        return MidiSynthWaveforms.ToPcm(format, samples);
    }

    public static PcmBuffer RenderSequence(PcmFormat format, InstrumentPatch patch, MidiSequence sequence)
    {
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(sequence);
        if (format.SampleFormat != PcmSampleFormat.Int16 || format.Channels != 1)
            throw new NotSupportedException("MidiSynth supports mono Int16 only.");

        if (SoundFontEngine.EnsureInstalled())
        {
            var score = BuildScoreFromSequence(sequence, patch);
            var bank = InstrumentBank.CreateDefault();
            bank.Upsert(patch);
            if (SoundFontEngine.TryRenderScore(format, bank, score) is { } sf)
                return sf;
        }

        var duration = sequence.Duration + TimeSpan.FromSeconds(patch.ReleaseSeconds + 0.08);
        if (duration <= TimeSpan.Zero)
            return PcmBuffer.CreateSilence(format, TimeSpan.FromMilliseconds(50));

        var frames = Math.Max(1, (int)(format.SampleRate * duration.TotalSeconds));
        var mix = new float[frames];
        MidiSynthWaveforms.MixSequenceInto(format, patch, sequence, mix);
        for (var i = 0; i < mix.Length; i++)
            mix[i] = MathF.Tanh(mix[i] * 0.9f);
        return MidiSynthWaveforms.ToPcm(format, mix);
    }

    public static PcmBuffer RenderScore(PcmFormat format, InstrumentBank bank, MusicScore score)
    {
        ArgumentNullException.ThrowIfNull(bank);
        ArgumentNullException.ThrowIfNull(score);
        if (format.SampleFormat != PcmSampleFormat.Int16 || format.Channels != 1)
            throw new NotSupportedException("MidiSynth supports mono Int16 only.");

        score.EnsureDefaultTrack();
        if (SoundFontEngine.TryRenderScore(format, bank, score) is { } sfScore)
            return sfScore;

        var endBeat = Math.Max(score.TotalBeats, score.ContentEndBeat);
        var duration = TimeSpan.FromMinutes(endBeat / Math.Max(40, score.TempoBpm)) + TimeSpan.FromSeconds(0.8);
        var frames = Math.Max(1, (int)(format.SampleRate * duration.TotalSeconds));
        var mix = new float[frames];

        MixScoreTracks(format, bank, score, mix);
        for (var i = 0; i < mix.Length; i++)
            mix[i] = MathF.Tanh(mix[i] * 0.85f);
        return MidiSynthWaveforms.ToPcm(format, mix);
    }

    private static MusicScore BuildScoreFromSequence(MidiSequence sequence, InstrumentPatch patch)
    {
        var score = new MusicScore(sequence.Title, sequence.TempoBpm, barCount: 8)
        {
            InstrumentPatchId = patch.Id,
        };
        var track = score.AddTrack(new ScoreTrack(patch.Name, patch.Id));
        foreach (var n in sequence.Notes)
        {
            var start = sequence.TempoBpm * n.Start.TotalMinutes;
            var dur = Math.Max(0.05, sequence.TempoBpm * n.Duration.TotalMinutes);
            score.Add(new ScoreNote(n.MidiNumber, start, dur, n.Velocity, trackId: track.Id));
        }

        return score;
    }

    private static void MixScoreTracks(PcmFormat format, InstrumentBank bank, MusicScore score, float[] mix)
    {
        var anySolo = score.Tracks.Any(t => t.Solo);
        foreach (var track in score.Tracks)
        {
            if (track.Mute)
                continue;
            if (anySolo && !track.Solo)
                continue;
            var patch = bank.Find(track.PatchId) ?? bank.Patches[0];
            var seq = score.ToSequence(track.Id);
            if (seq.Notes.Count == 0)
                continue;
            MidiSynthWaveforms.MixSequenceInto(format, patch, seq, mix);
        }
    }
}