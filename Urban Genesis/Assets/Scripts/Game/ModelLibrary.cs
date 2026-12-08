using System.Collections.Generic;
using UnityEngine;
using UrbanGenesis.Simulation;
using UrbanGenesis.Simulation.Traffic;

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
            public string Diffuse;    // name of the colour texture in that folder

            public Entry(string fbx, string child, string textures, string diffuse = "MergedBake_Bake1_PBR_Diffuse")
            {
                Fbx = fbx;
                Child = child;
                Textures = textures;
                Diffuse = diffuse;
            }
        }

        /// <summary>How much of the footprint the model fills (the rest is a small margin to the neighbours).</summary>
        private const float FootprintFill = 0.92f;

        private const string ShopsFbx = "OBJECTS/Shops+Hospital+Police Station/Shops+Hospital+Police Station";
        private const string ShopsTex = "OBJECTS/Shops+Hospital+Police Station/Shops+Hospital+Police Station Textures/";
        private const string HomesFbx = "OBJECTS/New buildings/new buildings";
        private const string HomesTex = "OBJECTS/New buildings/new buildings Textures/";
        private const string UtilityFbx = "OBJECTS/New Models/Plant,Tower,Pipe";
        private const string UtilityTex = "OBJECTS/New Models/New models texture/";
        private const string FirstFbx = "OBJECTS/First buildings+Cars/Assets_1";
        private const string FirstTex = "OBJECTS/First buildings+Cars/Material_1/";
        private const string FirstDiffuse = "MergedBake_Bake1_PBR_Diffuse copy";
        private const string CarsFbx = "OBJECTS/new cars/new cars";
        private const string CarsTex = "OBJECTS/new cars/New Cars Textures/";

        // Models face the "wrong" way round when imported (their front is local +Z), buildings need it toward the road.
        private const float BuildingYaw = 180f;

        private static Entry Shop(int n) { return new Entry(ShopsFbx, "Shop " + n, ShopsTex); }
        private static Entry Home(string n) { return new Entry(HomesFbx, n, HomesTex); }
        private static Entry Factory(int n) { return new Entry(HomesFbx, "factory " + n, HomesTex); }
        private static Entry HighRise(string n) { return new Entry(FirstFbx, n, FirstTex, FirstDiffuse); }

        // Several entries for one shape: the building's id picks one, so neighbours differ. Buildings repeat; that is all the art we have.
        private static readonly Dictionary<BuildingShape, Entry[]> Entries = new Dictionary<BuildingShape, Entry[]>
        {
            { BuildingShape.Hospital, new[] { new Entry(ShopsFbx, "Hospital", ShopsTex) } },
            { BuildingShape.PoliceStation, new[] { new Entry(ShopsFbx, "Police Station", ShopsTex) } },
            { BuildingShape.FireStation, new[] { new Entry("OBJECTS/Fire Station/Fire Station", "Fire Station", "OBJECTS/Fire Station/Fire Station Textures/") } },
            { BuildingShape.PowerPlant, new[] { new Entry(UtilityFbx, "Power Plant", UtilityTex) } },
            { BuildingShape.WaterTower, new[] { new Entry(UtilityFbx, "Water Tower", UtilityTex) } },
            { BuildingShape.SewageOutlet, new[] { new Entry(UtilityFbx, "Sewage pipe", UtilityTex) } },

            { BuildingShape.Cottage, new[] { Home("1"), Home("2") } },
            { BuildingShape.Bungalow, new[] { Home("2"), Home("1") } },
            { BuildingShape.Chalet, new[] { Home("1") } },
            { BuildingShape.Villa, new[] { Home("2") } },
            { BuildingShape.Farmhouse, new[] { Home("2"), Home("1") } },
            { BuildingShape.RowHouses, new[] { Home("2"), Home("1") } },
            { BuildingShape.FourPlex, new[] { Home("1"), Home("2") } },

            { BuildingShape.Shop, new[] { Shop(1), Shop(2), Shop(3) } },
            { BuildingShape.OfficeSlab, new[] { Shop(2), Shop(3) } },
            { BuildingShape.Tower, new[] { Shop(2), Shop(3) } },
            { BuildingShape.PodiumTower, new[] { Shop(3), Shop(2) } },
            { BuildingShape.Mall, new[] { Shop(3), Shop(1) } },

            { BuildingShape.Shed, new[] { Factory(2) } },
            { BuildingShape.Warehouse, new[] { Factory(1) } },
            { BuildingShape.Factory, new[] { Factory(1), Factory(2) } },
            { BuildingShape.SiloYard, new[] { Factory(2), Factory(1) } },

            { BuildingShape.ApartmentBlock, new[] { HighRise("Cube"), HighRise("Cube.002") } },
            { BuildingShape.HighRise, new[] { HighRise("Cube.003"), HighRise("Cube.002"), HighRise("Cube") } },
        };

        private static readonly Dictionary<VehicleType, Entry[]> VehicleEntries = new Dictionary<VehicleType, Entry[]>
        {
            { VehicleType.Car, new[]
                {
                    new Entry(CarsFbx, "sedan", CarsTex),
                    new Entry(FirstFbx, "1_20 - Default_0.001", FirstTex, FirstDiffuse),
                    new Entry(FirstFbx, "2_Textures Body _0.001", FirstTex, FirstDiffuse),
                    new Entry(FirstFbx, "Body_Textures Body 1_0.001", FirstTex, FirstDiffuse),
                } },
            { VehicleType.ShortTruck, new[] { new Entry(CarsFbx, "small truck", CarsTex), new Entry(CarsFbx, "big van", CarsTex) } },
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
            Entry[] choices;
            if (!Entries.TryGetValue(building.Shape, out choices)) { return null; }
            Entry entry = choices[Pick(building.Id, choices.Length)];
            GameObject holder = Place(entry, root);
            if (holder == null) { return null; }

            Fit(holder.transform, (float)building.Width * CityMetrics.CellSize, (float)building.Depth * CityMetrics.CellSize, BuildingYaw);
            return holder;
        }

        /// <summary>Adds the model of a vehicle (front along +Z, as long as the vehicle) below <paramref name="root"/>, or returns null.</summary>
        public static GameObject TryCreateVehicle(Vehicle vehicle, Transform root)
        {
            Entry[] choices;
            if (!VehicleEntries.TryGetValue(vehicle.Type, out choices)) { return null; }
            Entry entry = choices[Pick(vehicle.Variant, choices.Length)];
            GameObject holder = Place(entry, root);
            if (holder == null) { return null; }

            Fit(holder.transform, 3f, (float)vehicle.Length, 0f);
            return holder;
        }

        private static int Pick(int number, int count)
        {
            return ((number % count) + count) % count;
        }

        // The model below a new holder object, textured; null when the FBX, the model or its texture is missing.
        private static GameObject Place(Entry entry, Transform root)
        {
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

            return holder;
        }

        // Scales the model (same scale on every axis) to fit inside the footprint, centres it and puts it on the ground.
        private static void Fit(Transform holder, float targetX, float targetZ, float yaw)
        {
            // The turn is fixed per kind of object (never "whatever fits"), so every model faces the same way.
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Bounds box = MeasureIn(holder);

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
            string key = entry.Textures + entry.Diffuse;
            if (Materials.TryGetValue(key, out material)) { return material; }

            Texture2D diffuse = Resources.Load<Texture2D>(entry.Textures + entry.Diffuse);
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

            Materials[key] = material;
            return material;
        }

        private static void Report(string key, string message)
        {
            if (Reported.Add(key)) { Debug.LogWarning(message); }
        }
    }
}
