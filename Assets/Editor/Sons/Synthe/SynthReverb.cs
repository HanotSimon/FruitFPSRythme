using System;

/// <summary>
/// Réverbération : huit lignes de retard qui se renvoient le son les unes aux autres, comme huit murs.
/// </summary>
public static class SynthReverb
{
    static readonly int[] Delays = { 1103, 1259, 1427, 1613, 1811, 2027, 2269, 2539 };
    static readonly int[] Diffusers = { 142, 107, 379, 277 };

    // Signes différents à gauche et à droite : la queue devient large.
    static readonly float[] LeftSigns = { 1, 1, -1, 1, -1, -1, 1, -1 };
    static readonly float[] RightSigns = { 1, -1, 1, 1, -1, 1, -1, -1 };

    public static float[][] Render(SynthSound sound, float seconds, float size, float brightness, float preDelay)
    {
        int n = sound.Length;
        int channels = sound.Channels.Length;

        float[][] output = new float[channels][];
        for (int c = 0; c < channels; c++)
            output[c] = new float[n];

        // Entrée : un peu en retard, et diffusée pour que les premiers échos ne s'entendent pas un par un.
        float[][] input = new float[channels][];
        int wait = Math.Max(0, (int)(preDelay * SynthSound.Rate));
        for (int c = 0; c < channels; c++)
        {
            input[c] = new float[n];
            Array.Copy(sound.Channels[c], 0, input[c], Math.Min(wait, n), Math.Max(0, n - wait));
            foreach (int d in Diffusers)
                Diffuse(input[c], Math.Max(1, (int)(d * (0.5f + 0.5f * size)) + c * 7));
        }

        float[][] lines = new float[8][];
        int[] heads = new int[8];
        float[] gains = new float[8];
        float[] damped = new float[8];
        float[] outs = new float[8];
        for (int k = 0; k < 8; k++)
        {
            int length = Math.Max(16, (int)(Delays[k] * size) | 1);
            lines[k] = new float[length];
            gains[k] = (float)Math.Pow(10, -3.0 * length / (Math.Max(0.02f, seconds) * SynthSound.Rate));
        }

        float open = 0.12f + 0.85f * SynthCurve.Clamp(brightness, 0f, 1f);

        for (int i = 0; i < n; i++)
        {
            float sum = 0f;
            for (int k = 0; k < 8; k++)
            {
                damped[k] += (lines[k][heads[k]] - damped[k]) * open;
                outs[k] = damped[k] * gains[k];
                sum += outs[k];
            }

            float left = input[0][i];
            float right = input[channels - 1][i];
            float feedback = sum * 0.25f;

            for (int k = 0; k < 8; k++)
            {
                lines[k][heads[k]] = outs[k] - feedback + ((k & 1) == 0 ? left : right) * 0.5f;
                if (++heads[k] >= lines[k].Length)
                    heads[k] = 0;

                output[0][i] += outs[k] * LeftSigns[k] * 0.5f;
                if (channels == 2)
                    output[1][i] += outs[k] * RightSigns[k] * 0.5f;
            }
        }

        return output;
    }

    static void Diffuse(float[] x, int delay)
    {
        const float g = 0.6f;
        float[] line = new float[delay];
        int head = 0;
        for (int i = 0; i < x.Length; i++)
        {
            float late = line[head];
            float v = x[i] - late * g;
            line[head] = v;
            x[i] = late + v * g;
            if (++head >= delay)
                head = 0;
        }
    }
}
