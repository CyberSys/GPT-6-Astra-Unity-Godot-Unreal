using UnityEngine;

namespace Astra
{
    // Integer hashing keeps terrain independent of Random's global state and chunk visit order.
    public static class WorldNoise
    {
        public static uint Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed ^ (uint)x * 374761393u ^ (uint)y * 668265263u ^ (uint)z * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }
        public static float Random(int x, int y, int z, int seed) => (Hash(x, y, z, seed) & 0xffffff) / 16777215f;
        static float Smooth(float t) => t * t * (3 - 2 * t);
        public static float Noise(float x, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float u = Smooth(x - ix), v = Smooth(z - iz);
            return Mathf.Lerp(Mathf.Lerp(Random(ix, 0, iz, seed), Random(ix + 1, 0, iz, seed), u),
                Mathf.Lerp(Random(ix, 0, iz + 1, seed), Random(ix + 1, 0, iz + 1, seed), u), v);
        }
        public static float Noise3(float x, float y, float z, int seed)
        {
            int iy = Mathf.FloorToInt(y);
            return Mathf.Lerp(Noise(x, z, seed + iy * 7919), Noise(x, z, seed + (iy + 1) * 7919), Smooth(y - iy));
        }
        public static float Fractal(float x, float z, int seed, int octaves = 4)
        {
            float result = 0, weight = .5f, total = 0;
            for (int i = 0; i < octaves; i++)
            {
                result += (Noise(x, z, seed + i * 1013) * 2 - 1) * weight;
                total += weight;
                x = x * 2.03f + 13.1f; z = z * 2.03f - 7.9f; weight *= .5f;
            }
            return result / total;
        }
    }
}
