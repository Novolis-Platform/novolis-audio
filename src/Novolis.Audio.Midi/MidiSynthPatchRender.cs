namespace Novolis.Audio.Midi;

internal static class MidiSynthPatchRender
{
    internal static void RenderPatchSamples(
        float[] samples,
        int sampleRate,
        InstrumentPatch patch,
        float freq,
        float bright,
        float velGain,
        int seed,
        float attack,
        float decay,
        float sustain,
        float hold,
        float release)
    {
        var usePiano = patch.Id.StartsWith("keys.", StringComparison.OrdinalIgnoreCase)
                       && !patch.Id.Contains("organ", StringComparison.OrdinalIgnoreCase)
                       && !patch.Id.Contains("accordion", StringComparison.OrdinalIgnoreCase)
                       && !patch.Id.Contains("clav", StringComparison.OrdinalIgnoreCase)
                       && !patch.Id.Contains("harpsi", StringComparison.OrdinalIgnoreCase);
        var usePluck = patch.Waveform is SynthWaveform.Pluck
                       || patch.Id.StartsWith("pluck.", StringComparison.OrdinalIgnoreCase);

        if (usePluck)
        {
            MidiSynthWaveforms.RenderKarplus(samples, sampleRate, freq, bright, velGain, seed);
            MidiSynthWaveforms.ApplyEnvelope(samples, sampleRate, attack, decay, sustain, hold, release);
            return;
        }

        if (usePiano)
        {
            MidiSynthWaveforms.RenderPiano(samples, sampleRate, freq, bright, velGain, seed);
            MidiSynthWaveforms.ApplyEnvelope(samples, sampleRate, attack * 0.6f, decay, sustain, hold, release);
            MidiSynthWaveforms.SoftLowpass(samples, sampleRate, freq * (3.2f + bright * 5f));
            return;
        }

        RenderWaveformBranch(
            samples,
            sampleRate,
            patch,
            freq,
            bright,
            velGain,
            seed,
            attack,
            decay,
            sustain,
            hold,
            release);
    }

    private static void RenderWaveformBranch(
        float[] samples,
        int sampleRate,
        InstrumentPatch patch,
        float freq,
        float bright,
        float velGain,
        int seed,
        float attack,
        float decay,
        float sustain,
        float hold,
        float release)
    {
        switch (patch.Waveform)
        {
            case SynthWaveform.Bell:
                MidiSynthWaveforms.RenderFmBell(samples, sampleRate, freq, bright, velGain);
                MidiSynthWaveforms.ApplyEnvelope(samples, sampleRate, attack, decay, 0.05f, hold, release);
                break;
            case SynthWaveform.Organ:
                MidiSynthWaveforms.RenderOrgan(samples, sampleRate, freq, bright, velGain, patch.DetuneCents);
                MidiSynthWaveforms.ApplyEnvelope(samples, sampleRate, attack, decay, sustain, hold, release);
                break;
            case SynthWaveform.Kick:
                MidiSynthWaveforms.RenderKick(samples, sampleRate, freq, velGain);
                break;
            case SynthWaveform.Snare:
                MidiSynthWaveforms.RenderNoiseHit(samples, sampleRate, bright, velGain, seed, patch.Id);
                break;
            case SynthWaveform.Noise:
                MidiSynthWaveforms.RenderNoiseHit(samples, sampleRate, bright, velGain, seed, patch.Id);
                MidiSynthWaveforms.ApplyEnvelope(samples, sampleRate, attack, decay, sustain, hold, release);
                break;
            default:
                MidiSynthWaveforms.RenderAnalog(
                    samples,
                    sampleRate,
                    patch.Waveform,
                    freq,
                    bright,
                    velGain,
                    patch.DetuneCents,
                    seed);
                MidiSynthWaveforms.ApplyEnvelope(samples, sampleRate, attack, decay, sustain, hold, release);
                MidiSynthWaveforms.SoftLowpass(samples, sampleRate, freq * (2.5f + bright * 6f));
                break;
        }
    }
}