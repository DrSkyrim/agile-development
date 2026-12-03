using System.Collections.Generic;
using UnityEngine;
using UrbanGenesis.Simulation;

namespace UrbanGenesis.Game
{
    /// <summary>
    /// Small round icons floating above buildings that are missing power, water or sewage. They are real objects in the world
    /// (glued to their building, never lagging behind the camera) turned to face the camera and scaled to stay readable.
    /// </summary>
    public sealed class ServiceIcons : MonoBehaviour
    {
        private const int MaxMarkers = 60;
        private const float MaxDistance = 700f;
        private const float ListInterval = 0.4f;
        private static readonly string[] IconNames = { "zap", "droplets", "waves" };
        private static readonly Color[] Colours =
        {
            new Color(0.84f, 0.59f, 0.08f, 1f), new Color(0.18f, 0.50f, 0.84f, 1f), new Color(0.55f, 0.38f, 0.22f, 1f)
        };

        private sealed class Marker
        {
            public Transform Root;
            public Transform[] Badges = new Transform[3];
            public Vector3 Anchor;
            public bool[] Missing = new bool[3];
        }

        private CitySimulation sim;
        private CameraRig rig;
        private Mesh quad;
        private Material[] discMaterials = new Material[3];
        private Material[] iconMaterials = new Material[3];
        private readonly List<Marker> pool = new List<Marker>();
        private int active;
        private float nextList;
        private bool visible = true;

        public void Init(CitySimulation simulation, CameraRig cameraRig)
        {
            sim = simulation;
            rig = cameraRig;
            quad = new Mesh();
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            Texture2D disc = MakeDisc(64);
            for (int i = 0; i < 3; i++)
            {
                discMaterials[i] = MakeMaterial(disc, Colours[i]);
                Texture2D icon = Resources.Load<Texture2D>("UI/Icons/" + IconNames[i]);
                iconMaterials[i] = MakeMaterial(icon != null ? icon : disc, Color.white);
            }
        }

        public void SetVisible(bool value)
        {
            visible = value;
        }

        private static Material MakeMaterial(Texture texture, Color colour)
        {
            Material material = MaterialFactory.CreateVertexColorOverlay(3300);
            material.mainTexture = texture;
            material.color = colour;
            return material;
        }

        private static Texture2D MakeDisc(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                    float edge = Mathf.Clamp01((r - 1f - d) / 1.5f);
                    float ring = d > r - 5f ? 1f : 0f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, edge);
                    if (ring > 0f) { pixels[y * size + x] = new Color(1f, 1f, 1f, edge); }
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private Transform Quad(string name, Transform parent, Material material, float z)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.GetComponent<MeshFilter>().sharedMesh = quad;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        private Marker MarkerAt(int index)
        {
            while (pool.Count <= index)
            {
                var m = new Marker();
                m.Root = new GameObject("Service icons").transform;
                m.Root.SetParent(transform, false);
                for (int i = 0; i < 3; i++)
                {
                    Transform badge = new GameObject("Badge").transform;
                    badge.SetParent(m.Root, false);
                    Quad("Disc", badge, discMaterials[i], 0f);
                    Transform icon = Quad("Icon", badge, iconMaterials[i], -0.01f);
                    icon.localScale = new Vector3(0.62f, 0.62f, 1f);
                    m.Badges[i] = badge;
                }

                pool.Add(m);
            }

            return pool[index];
        }

        // Which buildings get an icon changes slowly, so it is worked out a few times a second.
        private void RebuildList(Camera cam)
        {
            Vector3 eye = cam.transform.position;
            var found = new List<KeyValuePair<float, Building>>();
            foreach (Building b in sim.Buildings)
            {
                if (b.IsCivic || b.Lots.Count == 0 || sim.IsServed(b)) { continue; }
                Vector3 at = CityMetrics.ToWorld(b.Center, 0f);
                float d = (at - eye).magnitude;
                if (d > MaxDistance) { continue; }
                found.Add(new KeyValuePair<float, Building>(d, b));
            }

            found.Sort((x, y) => x.Key.CompareTo(y.Key));
            active = Mathf.Min(found.Count, MaxMarkers);
            for (int k = 0; k < active; k++)
            {
                Building b = found[k].Value;
                Marker m = MarkerAt(k);
                int id = b.Lots[0].Key.SegmentId;
                m.Missing[0] = !sim.SegmentHasPower(id);
                m.Missing[1] = !sim.SegmentHasWater(id);
                m.Missing[2] = !sim.SegmentHasSewage(id);
                m.Anchor = CityMetrics.ToWorld(b.Center, b.Floors * CityMetrics.FloorHeight + 4f);
                m.Root.gameObject.SetActive(true);
            }

            for (int k = active; k < pool.Count; k++) { pool[k].Root.gameObject.SetActive(false); }
        }

        private void LateUpdate()
        {
            Camera cam = rig != null ? rig.Camera : null;
            if (sim == null || cam == null) { return; }
            if (!visible)
            {
                for (int k = 0; k < pool.Count; k++) { pool[k].Root.gameObject.SetActive(false); }
                active = 0;
                return;
            }

            if (Time.unscaledTime >= nextList)
            {
                nextList = Time.unscaledTime + ListInterval;
                RebuildList(cam);
            }

            Quaternion facing = cam.transform.rotation;
            Vector3 eye = cam.transform.position;
            for (int k = 0; k < active; k++)
            {
                Marker m = pool[k];
                float distance = (m.Anchor - eye).magnitude;
                float size = Mathf.Clamp(distance * 0.035f, 3.5f, 16f);
                m.Root.position = m.Anchor;
                m.Root.rotation = facing;
                int shown = 0;
                for (int i = 0; i < 3; i++) { if (m.Missing[i]) { shown++; } }
                float x = -(shown - 1) * 0.5f * 1.15f;
                for (int i = 0; i < 3; i++)
                {
                    m.Badges[i].gameObject.SetActive(m.Missing[i]);
                    if (!m.Missing[i]) { continue; }
                    m.Badges[i].localPosition = new Vector3(x * size, 0f, 0f);
                    m.Badges[i].localScale = new Vector3(size, size, 1f);
                    x += 1.15f;
                }
            }
        }
    }
}
