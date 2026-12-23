using UnityEngine;

namespace Undertow
{
    public static class MaritimeWeather
    {
        public static float Gust(float time) =>
            Mathf.Clamp01(.25f + .63f * Mathf.PerlinNoise(time * .075f, 3.17f)
                + .19f * Mathf.Sin(time*.31f) + .11f * Mathf.Sin(time*.84f));

        // Deep-water dispersion: angular frequency = sqrt(g * wave number).
        public static Vector3 Swell(Vector3 p, float time, float amplitude, float wind, out float crest)
        {
            float a = .128f*p.x + .085f*p.z - 1.228f*time;
            float b = -.064f*p.x + .231f*p.z - 1.533f*time;
            float c = .337f*p.x + .274f*p.z - 2.064f*time;
            float h = .55f*Mathf.Sin(a)+.30f*Mathf.Sin(b)+.15f*Mathf.Sin(c);
            crest = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,.86f,h)) * wind;
            amplitude *= .85f + .26f*wind;
            return p + amplitude * new Vector3(.34f*Mathf.Cos(a)+.1f*Mathf.Cos(c),
                h + .14f*(h*h-.20f), .21f*Mathf.Cos(b)+.12f*Mathf.Cos(a));
        }
    }
}
