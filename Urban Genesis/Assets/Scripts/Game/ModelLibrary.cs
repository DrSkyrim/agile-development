using System.Collections.Generic;
using UnityEngine;
using UrbanGenesis.Simulation;

namespace UrbanGenesis.Game
{
    /// <summary>
    /// Real 3D models (FBX files in Resources/OBJECTS) for the buildings that have one. A model is one named child
    /// of an FBX; it is scaled to fit the building's footprint, stands on the ground and gets the texture set that
    /// belongs to its FBX. <see cref="TryCreate"/> returns null when a model or texture is missing, so
    /// <see cref="BuildingModelFactory"/> falls back to the grey block model. Docs/Assets-Memory.md lists the assets.
    /// </summary>
    public static class ModelLibrary
    {
        private sealed class Entry
        {
            public string Fbx;        // Resources path of the FBX, without extension
            public string Child;      // name of the model object inside the FBX
            public string Textures;   // Resources folder with the MergedBake_Bake1_PBR_* textures

            public Entry(string fbx, string child, string textures)
            {
                Fbx = fbx;
                Child = child;
                Textures = textures;
            }
        }

        /// <summary>How much of the footprint the model fills (the rest is a small margin to the neighbours).</summary>
        private const float FootprintFill = 0.92f;

        private const string Shops = "OBJECTS/Shops+Hospital+Police Station/";

        private static readonly Dictionary<BuildingShape, Entry> Entries = new Dictionary<BuildingShape, Entry>
        {
            { BuildingShape.Hospital, new Entry(Shops + "Shops+Hospital+Police Station", "Hospital", Shops + "Shops+Hospital+Police Station Textures/") },
            { BuildingShape.PoliceStation, new Entry(Shops + "Shops+Hospital+Police Station", "Police Station", Shops + "Shops+Hospital+Police Station Textures/") },
            { BuildingShape.FireStation, new Entry("OBJECTS/Fire Station/Fire Station", "Fire Station", "OBJECTS/Fire Station/Fire Station Textures/") },
        };

        private static readonly Dictionary<string, GameObject> Prototypes = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly HashSet<string> Reported = new HashSet<string>();

        public static bool HasModel(BuildingShape shape)
        {
            return Entries.ContainsKey(shape);
        }

        /// <summary>Adds the model of the building as a child of <paramref name="root"/> (the building's centre, turned along its front), or returns null.</summary>
        public static GameObject TryCreate(Building building, Transform root)
        {
            Entry entry;
            if (!Entries.TryGetValue(building.Shape, out entry)) { return null; }

            GameObject prototype = GetPrototype(entry);
            Material material = GetMaterial(entry);
            if (prototype == null || material == null) { return null; }

            var holder = new GameObject("Model " + entry.Child);
            holder.transform.SetParent(root, false);
            GameObject model = UnityEngine.Object.Instantiate(prototype);
            model.name = entry.Child;
            model.SetActive(true);
            model.transform.SetParent(holder.transform, false);

            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = material;
            }

            foreach (Collider c in model.GetComponentsInChildren<Collider>())
            {
                UnityEngine.Object.Destroy(c);
            }

            Fit(holder.transform, (float)building.Width * CityMetrics.CellSize, (float)building.Depth * CityMetrics.CellSize);
            return holder;
        }

        // Scales and places the model: long side along the long side of the footprint, centred, standing on the ground.
        private static void Fit(Transform holder, float targetX, float targetZ)
        {
            Bounds box = MeasureIn(holder);
            if ((box.size.x > box.size.z) != (targetX > targetZ))
            {
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);
                box = MeasureIn(holder);
            }

            float scale = Mathf.Min(targetX * FootprintFill / Mathf.Max(0.001f, box.size.x), targetZ * FootprintFill / Mathf.Max(0.001f, box.size.z));
            holder.localScale = new Vector3(scale, scale, scale);
            box = MeasureIn(holder);
            holder.localPosition = new Vector3(-box.center.x, -box.min.y, -box.center.z);
        }

        // Bounds of all the meshes below the holder, in the space of the holder's parent.
        private static Bounds MeasureIn(Transform holder)
        {
            Matrix4x4 toParent = holder.parent.worldToLocalMatrix;
            bool any = false;
            Bounds total = new Bounds(Vector3.zero, Vector3.zero);
            foreach (MeshFilter filter in holder.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) { continue; }
                Bounds mesh = filter.sharedMesh.bounds;
                Matrix4x4 m = toParent * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mesh.center + new Vector3(
                        (i & 1) == 0 ? -mesh.extents.x : mesh.extents.x,
                        (i & 2) == 0 ? -mesh.extents.y : mesh.extents.y,
                        (i & 4) == 0 ? -mesh.extents.z : mesh.extents.z);
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { total = new Bounds(p, Vector3.zero); any = true; }
                    else { total.Encapsulate(p); }
                }
            }

            return total;
        }

        private static GameObject GetPrototype(Entry entry)
        {
            string key = entry.Fbx + "|" + entry.Child;
            GameObject prototype;
            if (Prototypes.TryGetValue(key, out prototype)) { return prototype; }

            GameObject fbx = Resources.Load<GameObject>(entry.Fbx);
            Transform child = fbx == null ? null : FindDeep(fbx.transform, entry.Child);
            if (child == null)
            {
                Report(key, "Model '" + entry.Child + "' not found in Resources/" + entry.Fbx + ". Using the block model.");
            }
            else
            {
                prototype = child.gameObject;
            }

            Prototypes[key] = prototype;
            return prototype;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            string wanted = name.Trim();
            foreach (Transform child in parent)
            {
                if (child.name.Trim() == wanted) { return child; }
                Transform deeper = FindDeep(child, name);
                if (deeper != null) { return deeper; }
            }

            return null;
        }

        private static Material GetMaterial(Entry entry)
        {
            Material material;
            if (Materials.TryGetValue(entry.Textures, out material)) { return material; }

            Texture2D diffuse = Resources.Load<Texture2D>(entry.Textures + "MergedBake_Bake1_PBR_Diffuse");
            if (diffuse == null)
            {
                Report(entry.Textures, "Texture not found in Resources/" + entry.Textures + ". Using the block model.");
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) { shader = Shader.Find("Standard"); }
                material = new Material(shader) { name = "Model " + entry.Textures };
                material.mainTexture = diffuse;
                if (material.HasProperty("_BaseMap")) { material.SetTexture("_BaseMap", diffuse); }
                if (material.HasProperty("_BaseColor")) { material.SetColor("_BaseColor", Color.white); }

                Texture2D normal = Resources.Load<Texture2D>(entry.Textures + "MergedBake_Bake1_PBR_Normal");
                if (normal != null && material.HasProperty("_BumpMap"))
                {
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                }

                if (material.HasProperty("_Smoothness")) { material.SetFloat("_Smoothness", 0.25f); }
                if (material.HasProperty("_Metallic")) { material.SetFloat("_Metallic", 0f); }
            }

            Materials[entry.Textures] = material;
            return material;
        }

        private static void Report(string key, string message)
        {
            if (Reported.Add(key)) { Debug.LogWarning(message); }
        }
    }
}
