using System;

public static class CombatSfx
{
    public const int Rate = 44100;
    private const double Tau = 2.0 * Math.PI;

    public static float[] Explosion()
    {
        var data = new float[Rate * 4 / 5];
        var random = new Random(684);
        double rumble = 0, phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            double t = (double)i / Rate;
            phase += Tau * (44 + 68 * Math.Exp(-19 * t)) / Rate;
            double noise = 2 * random.NextDouble() - 1;
            rumble += (0.035 + 0.15 * Math.Exp(-14 * t)) * (noise - rumble);
            double body = 0.39 * Math.Sin(phase) * Math.Exp(-6.5 * t);
            double debris = 0.60 * rumble * Math.Exp(-4.8 * t);
            data[i] = (float)((body + debris) * Edge(i, data.Length, 0.009, 0.07));
        }
        return data;
    }

    public static float[] HoverCue(bool release)
    {
        double duration = release ? 0.34 : 0.27;
        var samples = new float[(int)(Rate * duration)];
        var noise = new Random(release ? 77 : 61);
        double filteredAir = 0, phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double t = (double)i / Rate;
            double u = t / duration;
            double white = noise.NextDouble() * 2 - 1;
            filteredAir += (0.12 + u * 0.18) * (white - filteredAir);
            double frequency = release ? 1550 * Math.Exp(-5 * u) + 330 : 210 + 880 * u * u;
            phase += Tau * frequency / Rate;
            double feather = release ? 0.32 + 0.68 * Math.Pow(Math.Cos(Tau * 10 * u), 4) : 0.6 + 0.4 * u;
            double envelope = Math.Sin(Math.PI * Math.Pow(u, release ? 0.45 : 0.9));
            samples[i] = (float)((0.16 * Math.Sin(phase) + 0.6 * filteredAir) * feather * envelope
                * Edge(i, samples.Length, 0.004, 0.025));
        }
        return samples;
    }

    public static float[] BossCue(SfxId id)
    {
        double seconds, startHz, endHz, decay, modulation;
        switch (id)
        {
            case SfxId.BossLaserCharge:
                seconds = 0.57; startHz = 180; endHz = 780; decay = 0.7; modulation = 9;
                break;
            case SfxId.BossLaserPulse:
                seconds = 0.20; startHz = 480; endHz = 285; decay = 3.5; modulation = 44;
                break;
            case SfxId.BossDash:
                seconds = 0.25; startHz = 230; endHz = 54; decay = 6; modulation = 23;
                break;
            case SfxId.BossVolley:
                seconds = 0.15; startHz = 680; endHz = 150; decay = 12; modulation = 32;
                break;
            case SfxId.BossTargetLock:
                seconds = 0.27; startHz = 570; endHz = 810; decay = 1.5; modulation = 7;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }

        var data = new float[(int)Math.Ceiling(Rate * seconds)];
        double phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            double t = (double)i / Rate;
            phase += Tau * (startHz + (endHz - startHz) * t / seconds) / Rate;
            double carrier = Math.Sin(phase + 0.48 * Math.Sin(phase * 2));
            double pulse = 0.65 + 0.35 * Math.Cos(Tau * modulation * t);
            data[i] = (float)(0.30 * carrier * pulse * Math.Exp(-decay * t)
                * Edge(i, data.Length, 0.008, 0.035));
        }
        return data;
    }

    private static double Edge(int i, int count, double attack, double release)
    {
        return Math.Min(1, Math.Min(i / (attack * Rate), (count - 1 - i) / (release * Rate)));
    }
}
