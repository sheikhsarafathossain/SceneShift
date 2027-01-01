namespace SceneShift.Api.Services;

public static class TrailerAudioSynthesizer
{
    private const int SampleRate = 44100;
    private const short Channels = 2;
    private const short BitsPerSample = 16;

    private static readonly double[] RootNotesHz = [49.00, 55.00, 61.74, 65.41, 73.42, 82.41];
    private static readonly int[][] MinorProgressions =
    [
        [0, 5, 3, 7],
        [0, 3, 8, 7],
        [0, 7, 5, 3],
        [0, 1, 5, 7]
    ];

    public static byte[] SynthesizeTrailerWav(ulong trailerSeed, int durationSeconds)
    {
        var rng = new SeededSequence(trailerSeed ^ 0xA24BAED4963EE407UL);
        var totalSamples = SampleRate * durationSeconds;
        var left = new float[totalSamples];
        var right = new float[totalSamples];

        var rootHz = rng.Pick(RootNotesHz);
        var progression = rng.Pick(MinorProgressions);
        var pulseRateHz = rng.NextRange(2.6f, 4.0f);
        var hasThunder = rng.NextDouble() > 0.2;

        // Normalized beat cues aligned with TrailerSceneComposer
        double tShot0 = 0.03 * durationSeconds;
        double tShot1 = 0.25 * durationSeconds;
        double tShot2 = 0.49 * durationSeconds;
        double tMontage1 = 0.65 * durationSeconds;
        double tMontage2 = 0.69 * durationSeconds;
        double tMontage3 = 0.73 * durationSeconds;
        double tSilenceStart = 0.77 * durationSeconds;
        double tTitleDrop = 0.80 * durationSeconds;

        var phaseL = new double[3];
        var phaseR = new double[3];
        for (var i = 0; i < totalSamples; i++)
        {
            var t = (double)i / SampleRate;
            var n = t / durationSeconds;

            // Dramatic blackout dip right before Title Drop (0.77 - 0.80)
            var silenceGate = (n >= 0.77 && n < 0.80) ? 0.06 : 1.0;

            var chordIdx = n < 0.25 ? 0 : (n < 0.49 ? 1 : (n < 0.77 ? 2 : 3));
            var baseFreq = rootHz * 2.0 * Math.Pow(2.0, progression[chordIdx] / 12.0);
            double[] chordRatios = [1.0, 1.1892, 1.4983];

            var padL = 0.0;
            var padR = 0.0;
            for (var v = 0; v < 3; v++)
            {
                var f = baseFreq * chordRatios[v];
                phaseL[v] += (2.0 * Math.PI * f * 0.997) / SampleRate;
                phaseR[v] += (2.0 * Math.PI * f * 1.003) / SampleRate;
                padL += Math.Sin(phaseL[v]) * 0.14 + Math.Sin(phaseL[v] * 2.0) * 0.04;
                padR += Math.Sin(phaseR[v]) * 0.14 + Math.Sin(phaseR[v] * 2.0) * 0.04;
            }

            var pulseAccel = n < 0.77 ? 1.0 + n * 0.85 : 0.4;
            var pulseEnv = Math.Pow(0.5 + 0.5 * Math.Sin(2.0 * Math.PI * pulseRateHz * pulseAccel * t), 4.0);
            var subPulse = Math.Sin(2.0 * Math.PI * rootHz * t) * pulseEnv * 0.22;

            var env = Math.Min(1.0, t / 0.25) * Math.Min(1.0, Math.Max(0.0, (durationSeconds - t) / 0.55)) * silenceGate;
            left[i] = (float)((padL + subPulse) * env);
            right[i] = (float)((padR + subPulse) * env);
        }

        // Major cinematic BRAAAMs & heartbeat thuds
        AddBraamImpact(left, right, tShot0, rootHz, 0.42f, rng);
        AddBraamImpact(left, right, tShot1, rootHz, 0.48f, rng);
        AddBraamImpact(left, right, tShot2, rootHz, 0.52f, rng);

        // Rapid-fire Hollywood montage taiko/percussion hits
        AddDrumHit(left, right, tMontage1, rootHz * 1.5, 0.45f, rng);
        AddDrumHit(left, right, tMontage2, rootHz * 1.5, 0.52f, rng);
        AddDrumHit(left, right, tMontage3, rootHz * 1.5, 0.60f, rng);

        // Riser into the blackout pause
        AddRiserWhoosh(left, right, tShot2, tSilenceStart, rng);

        // Massive Title Drop boom + thunder blast
        AddBraamImpact(left, right, tTitleDrop, rootHz, 0.75f, rng);
        if (hasThunder)
        {
            AddThunderBlast(left, right, tShot1, 0.30f, rng);
            AddThunderBlast(left, right, tTitleDrop, 0.65f, rng);
        }

        return EncodeStereoPcmWav(left, right);
    }

    private static void AddDrumHit(float[] left, float[] right, double startTime, double freq, float gain, SeededSequence rng)
    {
        var startIdx = (int)(startTime * SampleRate);
        var lengthSamples = (int)(0.28 * SampleRate);
        double phase = 0;

        for (var n = 0; n < lengthSamples && startIdx + n < left.Length; n++)
        {
            var localT = (double)n / SampleRate;
            var env = Math.Exp(-localT * 14.0);
            var f = freq * (1.0 + 1.8 * Math.Exp(-localT * 30.0));
            phase += 2.0 * Math.PI * f / SampleRate;
            var snap = (rng.NextFloat() * 2f - 1f) * Math.Exp(-localT * 45.0) * 0.45;
            var sample = (float)((Math.Sin(phase) + snap) * env * gain);
            left[startIdx + n] += sample;
            right[startIdx + n] += sample;
        }
    }

    private static void AddBraamImpact(float[] left, float[] right, double startTime, double rootHz, float gain, SeededSequence rng)
    {
        var startIdx = (int)(startTime * SampleRate);
        var lengthSamples = (int)(1.4 * SampleRate);
        var detune = rng.NextRange(0.992f, 1.008f);
        double pL = 0, pR = 0;

        for (var n = 0; n < lengthSamples && startIdx + n < left.Length; n++)
        {
            var localT = (double)n / SampleRate;
            var env = Math.Exp(-localT * 2.5) * Math.Min(1.0, localT / 0.02);
            var pitchDrop = rootHz * (1.0 + 0.38 * Math.Exp(-localT * 12.0));

            pL += 2.0 * Math.PI * pitchDrop / SampleRate;
            pR += 2.0 * Math.PI * (pitchDrop * detune) / SampleRate;

            var brassL = Math.Tanh((Math.Sin(pL) + 0.55 * Math.Sin(2.0 * pL) + 0.25 * Math.Sin(3.0 * pL)) * 1.9);
            var brassR = Math.Tanh((Math.Sin(pR) + 0.55 * Math.Sin(2.0 * pR) + 0.25 * Math.Sin(3.0 * pR)) * 1.9);

            left[startIdx + n] += (float)(brassL * env * gain);
            right[startIdx + n] += (float)(brassR * env * gain);
        }
    }

    private static void AddThunderBlast(float[] left, float[] right, double startTime, float gain, SeededSequence rng)
    {
        var startIdx = (int)(startTime * SampleRate);
        var lengthSamples = (int)(1.5 * SampleRate);
        double lpL = 0, lpR = 0;

        for (var n = 0; n < lengthSamples && startIdx + n < left.Length; n++)
        {
            var localT = (double)n / SampleRate;
            var env = Math.Exp(-localT * 3.0) * Math.Min(1.0, localT / 0.01);
            var whiteL = rng.NextFloat() * 2f - 1f;
            var whiteR = rng.NextFloat() * 2f - 1f;

            var alpha = 0.02 + 0.16 * Math.Exp(-localT * 5.0);
            lpL += alpha * (whiteL - lpL);
            lpR += alpha * (whiteR - lpR);

            left[startIdx + n] += (float)(lpL * env * gain * 2.2);
            right[startIdx + n] += (float)(lpR * env * gain * 2.2);
        }
    }

    private static void AddRiserWhoosh(float[] left, float[] right, double startTime, double endTime, SeededSequence rng)
    {
        var startIdx = (int)(startTime * SampleRate);
        var lengthSamples = (int)((endTime - startTime) * SampleRate);
        if (lengthSamples <= 0) return;

        double hpL = 0, hpR = 0;
        double prevL = 0, prevR = 0;
        double sweepPhase = 0;

        for (var n = 0; n < lengthSamples && startIdx + n < left.Length; n++)
        {
            var progress = (double)n / lengthSamples;
            var env = Math.Pow(progress, 2.2) * 0.38;
            var whiteL = rng.NextFloat() * 2f - 1f;
            var whiteR = rng.NextFloat() * 2f - 1f;

            hpL = 0.92 * (hpL + whiteL - prevL);
            hpR = 0.92 * (hpR + whiteR - prevR);
            prevL = whiteL;
            prevR = whiteR;

            var sweepFreq = 120.0 + progress * progress * 980.0;
            sweepPhase += 2.0 * Math.PI * sweepFreq / SampleRate;
            var tone = Math.Sin(sweepPhase) * 0.35;

            left[startIdx + n] += (float)((hpL * 0.45 + tone) * env);
            right[startIdx + n] += (float)((hpR * 0.45 + tone) * env);
        }
    }

    private static byte[] EncodeStereoPcmWav(float[] left, float[] right)
    {
        var sampleCount = left.Length;
        var dataBytes = sampleCount * Channels * (BitsPerSample / 8);
        using var ms = new MemoryStream(44 + dataBytes);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataBytes);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);
        bw.Write((short)1);
        bw.Write(Channels);
        bw.Write(SampleRate);
        bw.Write(SampleRate * Channels * (BitsPerSample / 8));
        bw.Write((short)(Channels * (BitsPerSample / 8)));
        bw.Write(BitsPerSample);
        bw.Write("data"u8);
        bw.Write(dataBytes);

        for (var i = 0; i < sampleCount; i++)
        {
            var sL = (short)(Math.Tanh(left[i]) * 32700.0);
            var sR = (short)(Math.Tanh(right[i]) * 32700.0);
            bw.Write(sL);
            bw.Write(sR);
        }

        return ms.ToArray();
    }
}
