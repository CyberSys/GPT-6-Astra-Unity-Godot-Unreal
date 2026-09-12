using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astra
{
    public class Atmosphere : MonoBehaviour
    {
        Game game;
        Light sun;
        Transform sunSquare, moonSquare, clouds;
        Material skyBody;
        readonly List<Transform> stars = new List<Transform>();
        public bool Raining;
        float rainTick;
        public void Initialize(Game g)
        {
            game = g;
            RenderSettings.skybox = null;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            var go = new GameObject("Sunlight"); go.transform.SetParent(transform);
            sun = go.AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = .7f;
            sun.shadowBias = .035f; sun.shadowNormalBias = .4f;
            QualitySettings.shadowDistance = 65;
            sunSquare = Quad("Square Sun", new Color(1,.95f,.7f), 20);
            moonSquare = Quad("Square Moon", new Color(.78f,.85f,1), 15);
            var random = new System.Random(9183);
            for (int i = 0; i < 75; i++)
            {
                var star = Quad("Star", Color.white, .8f + (float)random.NextDouble());
                star.localPosition = new Vector3((float)random.NextDouble() * 2 - 1, (float)random.NextDouble(), (float)random.NextDouble() * 2 - 1).normalized * 180;
                stars.Add(star);
            }
            clouds = new GameObject("Block Clouds").transform; clouds.SetParent(transform);
            var cloudMat = VisualAssets.PixelMaterial("clouds", new Color(.96f,.97f,1));
            for (int i = 0; i < 32; i++)
            {
                var cloud = WorldSimulation.AddPart(clouds, "Cloud", new Vector3(random.Next(-160,160), 128 + random.Next(0,4), random.Next(-160,160)), new Vector3(random.Next(10,27),2,random.Next(6,18)), cloudMat);
                cloud.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Tick(0);
        }
        Transform Quad(string name, Color color, float scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad); go.name = name; go.transform.SetParent(transform);
            Destroy(go.GetComponent<Collider>()); go.transform.localScale = Vector3.one * scale;
            var material = new Material(VisualAssets.EffectMaterial); material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            go.GetComponent<Renderer>().sharedMaterial = material; go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }
        public void Tick(float dt)
        {
            var dimension = game.World.Dimension; var camera = game.Player.Camera;
            float day = Mathf.Clamp01(Mathf.Sin(game.DayTime * Mathf.PI * 2) * 1.8f + .1f);
            float ambient = Mathf.Lerp(.13f, .9f, day);
            Color sky;
            if (dimension == DimensionId.Nether) { sky = new Color(.27f,.095f,.07f); ambient = .57f; }
            else if (dimension == DimensionId.End) { sky = new Color(.055f,.04f,.09f); ambient = .65f; }
            else sky = Color.Lerp(new Color(.025f,.04f,.105f), new Color(.48f,.73f,.97f), day);
            if (Raining && dimension == DimensionId.Overworld) sky = Color.Lerp(sky, new Color(.32f,.38f,.43f), .55f);
            if (game.Player.Underwater) sky = new Color(.08f,.27f,.39f);
            if (game.Player.NightVisionEffect > 0) ambient = Mathf.Max(.8f, ambient);
            Shader.SetGlobalFloat("_AstraAmbient", ambient);
            RenderSettings.ambientSkyColor = Color.white * ambient;
            RenderSettings.ambientEquatorColor = new Color(.74f,.80f,.89f) * ambient;
            RenderSettings.ambientGroundColor = new Color(.53f,.55f,.61f) * ambient;
            RenderSettings.ambientIntensity = ambient;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = game.Player.Underwater ? 2 : dimension == DimensionId.Nether ? 22 : game.World.RenderDistance * 10;
            RenderSettings.fogEndDistance = game.Player.Underwater ? 22 : dimension == DimensionId.Nether ? game.World.RenderDistance * 16 : game.World.RenderDistance * 17 + 20;
            camera.backgroundColor = sky;
            sun.intensity = dimension == DimensionId.Overworld ? Mathf.Lerp(.1f, 1.05f, day) : .55f;
            sun.color = dimension == DimensionId.Nether ? new Color(1,.56f,.35f) : Color.Lerp(new Color(.5f,.65f,1), new Color(1,.97f,.9f), day);
            sun.transform.rotation = Quaternion.Euler(game.DayTime * 360 - 90, -35, 0);
            bool overworld = dimension == DimensionId.Overworld;
            sunSquare.gameObject.SetActive(overworld); moonSquare.gameObject.SetActive(overworld); clouds.gameObject.SetActive(overworld);
            Vector3 pos = camera.transform.position;
            float angle = game.DayTime * Mathf.PI * 2;
            Vector3 orbit = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), .2f).normalized * 190;
            sunSquare.position = pos + orbit; moonSquare.position = pos - orbit;
            sunSquare.LookAt(pos); moonSquare.LookAt(pos);
            clouds.position = new Vector3(Mathf.Floor(pos.x / 32) * 32 + Mathf.Repeat(Time.time * .5f,32), 0, Mathf.Floor(pos.z / 32) * 32);
            foreach (var star in stars)
            {
                star.gameObject.SetActive(overworld && day < .25f);
                if (day < .25f) { var direction = star.localPosition.normalized; star.position = pos + direction * 180; star.LookAt(pos); }
            }
            rainTick += dt;
            if (Raining && overworld && rainTick > .06f)
            {
                rainTick = 0;
                for (int i=0;i<4;i++)
                {
                    var rain = pos + new Vector3(UnityEngine.Random.Range(-12,12),UnityEngine.Random.Range(5,11),UnityEngine.Random.Range(-12,12));
                    Effects.Trail(rain, rain + Vector3.down * 3, new Color(.53f,.71f,.87f,.45f), .25f, .02f);
                }
            }
        }
    }

    public static class ProceduralAudio
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource source;
        public static void Play(string key, Vector3 position)
        {
            if (Game.I != null && Game.I.IsTestRun) return;
            if (source == null)
            {
                var go = new GameObject("Original Synthesized Audio"); source = go.AddComponent<AudioSource>(); source.spatialBlend = 0; source.volume = .25f;
            }
            if (!clips.TryGetValue(key, out var clip))
            {
                int seed = 37; foreach (char c in key) seed = unchecked(seed * 31 + c);
                var random = new System.Random(seed); int rate = 22050;
                float length = key == "explosion" ? .8f : key == "portal" ? .65f : key == "fuse" ? .8f : key == "step" ? .08f : .15f;
                int count = (int)(rate * length); var samples = new float[count];
                float hz = key == "pickup" ? 900 : key == "ui" ? 600 : key == "hurt" ? 180 : key == "bow" ? 340 : key == "portal" ? 130 : 95;
                bool noise = key == "break" || key == "step" || key == "explosion" || key == "place" || key == "fuse";
                float smooth = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = (float)i / rate, progress = (float)i / count;
                    smooth = Mathf.Lerp(smooth, (float)random.NextDouble() * 2 - 1, key == "explosion" ? .14f : .8f);
                    float tone = Mathf.Sin(t * hz * (key == "pickup" ? 1 + progress : 1 - progress * .4f) * Mathf.PI * 2);
                    samples[i] = (noise ? smooth * .9f : tone * .4f + smooth * .15f) * Mathf.Pow(1 - progress, 2) * Mathf.Min(1, t * 100);
                }
                clip = AudioClip.Create("Astra original " + key, count, 1, rate, false); clip.SetData(samples,0); clips[key] = clip;
            }
            source.PlayOneShot(clip, key == "explosion" ? .9f : key == "step" ? .23f : .5f);
        }
    }

    public static class Effects
    {
        public static void Burst(Vector3 p, Color color, int count = 12, float speed = 2)
        {
            var go = new GameObject("Pixel Particles"); go.transform.position = p;
            var ps = go.AddComponent<ParticleSystem>(); var main = ps.main; main.playOnAwake = false; main.loop = false;
            main.duration = .6f; main.startLifetime = new ParticleSystem.MinMaxCurve(.3f,.85f); main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f,speed);
            main.startSize = new ParticleSystem.MinMaxCurve(.04f,.14f); main.startColor = color; main.gravityModifier = 1.2f; main.maxParticles = 100;
            var emission = ps.emission; emission.rateOverTime = 0; emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)Mathf.Min(count,100)) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = .2f;
            var renderer = ps.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = VisualAssets.EffectMaterial; renderer.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play(); UnityEngine.Object.Destroy(go, 1.7f);
        }
        public static void Trail(Vector3 a, Vector3 b, Color color, float duration, float width = .06f)
        {
            var go = new GameObject("Effect Trail"); var line = go.AddComponent<LineRenderer>(); line.positionCount = 2;
            line.SetPosition(0,a); line.SetPosition(1,b); line.widthMultiplier = width; line.startColor = line.endColor = color;
            line.sharedMaterial = VisualAssets.EffectMaterial; line.shadowCastingMode = ShadowCastingMode.Off;
            UnityEngine.Object.Destroy(go, duration);
        }
    }
}
