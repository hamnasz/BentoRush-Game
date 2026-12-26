using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SakuraSlice
{
    public sealed class ArtPalette
    {
        public static readonly Dictionary<string, string> Colors = new Dictionary<string, string>
        {
            { "Cream", "#FFF0D9" }, { "Paper", "#FFFAED" }, { "Blush", "#F7B4C4" },
            { "Rose", "#DE6683" }, { "Berry", "#BC4769" }, { "Ink", "#583448" },
            { "Wood", "#BE885F" }, { "WoodLight", "#DCA87B" }, { "WoodHoney", "#D89B6B" },
            { "WoodWarm", "#E4B98F" }, { "WoodRose", "#CE916F" }, { "WoodSoft", "#E9C19C" },
            { "Mint", "#A0CDB6" }, { "Leaf", "#73A78F" }, { "DarkLeaf", "#4C8D78" },
            { "Sky", "#C9E3E0" }, { "Garden", "#D6E6D3" }, { "GardenDark", "#B7D3BB" },
            { "Lavender", "#C6B6DB" }, { "Plum", "#8F698E" }, { "Gold", "#FBC064" },
            { "Peach", "#FFD4A5" }, { "Tomato", "#CF5255" }, { "Crust", "#C5844F" },
            { "Cheese", "#FFE0A0" }, { "Pepperoni", "#BC444A" }, { "OvenDark", "#533346" },
            { "OvenBrick", "#C76A69" }, { "Glowing", "#FF985C" }, { "LightGlow", "#FFE2A2" },
            { "White", "#FFFAF1" }, { "PinkHair", "#F08DB4" }, { "PinkShadow", "#D96C9C" },
            { "Skin", "#FFD6C4" }, { "Skin2", "#E8B590" }, { "Skin3", "#C98D73" },
            { "Shoe", "#E67A97" }, { "Apron", "#F398B0" }, { "EyeBrown", "#6F4658" },
            { "EyeDark", "#39243B" }, { "EyeLight", "#AC6B78" }, { "HairChestnut", "#936457" },
            { "HairNavy", "#53617D" }, { "HairHoney", "#D8A762" }, { "HairLilac", "#9D90BE" },
            { "HairTeal", "#599F9F" }, { "HairCocoa", "#684850" }, { "Window", "#CAEBE6" },
            { "Slate", "#60758A" }, { "Petal", "#FEB6CE" }, { "PetalLight", "#FFDFE8" },
            { "Dirt", "#AF695F" }, { "Wall", "#FCE3D8" }
        };

        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private readonly Shader toon, overlay;
        private Material shadowMaterial;
        private Font regular, bold;

        public ArtPalette()
        {
            toon = Resources.Load<Shader>("SakuraSlice/SakuraToon");
            if (toon == null) toon = Shader.Find("Sakura Slice/Soft Toon");
            overlay = Resources.Load<Shader>("SakuraSlice/SakuraOverlay");
            if (overlay == null) overlay = Shader.Find("Sakura Slice/Overlay");
        }

        public static Color ColorOf(string key)
        {
            string hex;
            if (!Colors.TryGetValue(key, out hex)) hex = key;
            Color color;
            return ColorUtility.TryParseHtmlString(hex, out color) ? color : UnityEngine.Color.white;
        }

        public Font Regular
        {
            get
            {
                if (regular == null) regular = Resources.Load<Font>("SakuraSlice/Fonts/ZenMaruGothic-Regular");
                if (regular == null) regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return regular;
            }
        }

        public Font Bold
        {
            get
            {
                if (bold == null) bold = Resources.Load<Font>("SakuraSlice/Fonts/ZenMaruGothic-Bold");
                return bold == null ? Regular : bold;
            }
        }

        public Material Mat(string name)
        {
            Material material;
            if (materials.TryGetValue(name, out material)) return material;
            material = Resources.Load<Material>("SakuraSlice/Materials/" + name);
            if (material == null)
            {
                Shader shader = toon != null ? toon : Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader) { name = "Sakura · " + name, enableInstancing = true };
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", ColorOf(name));
                else material.color = ColorOf(name);
                if (material.HasProperty("_Emission"))
                    material.SetFloat("_Emission", name == "Glowing" ? 0.75f : name == "LightGlow" ? 0.5f : 0f);
            }
            materials[name] = material;
            return material;
        }

        public Material Flat(Color tint)
        {
            string key = "Flat:" + ColorUtility.ToHtmlStringRGBA(tint);
            Material material;
            if (materials.TryGetValue(key, out material)) return material;
            material = new Material(overlay != null ? overlay : Shader.Find("Sprites/Default")) { name = key, color = tint };
            materials[key] = material;
            return material;
        }

        public Material Textured(string texture, Color tint)
        {
            string key = "Texture:" + texture + ":" + ColorUtility.ToHtmlStringRGBA(tint);
            Material material;
            if (materials.TryGetValue(key, out material)) return material;
            material = new Material(overlay != null ? overlay : Shader.Find("Sprites/Default")) { name = key, color = tint };
            material.mainTexture = Resources.Load<Texture2D>("SakuraSlice/UI/" + texture);
            materials[key] = material;
            return material;
        }

        public Material Shadow
        {
            get
            {
                if (shadowMaterial != null) return shadowMaterial;
                shadowMaterial = new Material(overlay != null ? overlay : Shader.Find("Sprites/Default"));
                shadowMaterial.name = "Soft contact shadow";
                shadowMaterial.mainTexture = Resources.Load<Texture2D>("SakuraSlice/UI/Shadow");
                shadowMaterial.color = new Color(1f, 1f, 1f, .64f);
                return shadowMaterial;
            }
        }

        public Mesh Mesh(string name)
        {
            Mesh mesh;
            if (meshes.TryGetValue(name, out mesh)) return mesh;
            GameObject model = Resources.Load<GameObject>("SakuraSlice/Meshes/" + name);
            MeshFilter imported = model == null ? null : model.GetComponentInChildren<MeshFilter>();
            if (imported != null) mesh = imported.sharedMesh;
            else
            {
                PrimitiveType type = name == "Quad" ? PrimitiveType.Quad : name == "RoundBox" || name == "Cube" ? PrimitiveType.Cube :
                    name == "BevelDisc" || name == "PizzaCrust" ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
                GameObject fallback = GameObject.CreatePrimitive(type);
                mesh = fallback.GetComponent<MeshFilter>().sharedMesh;
                if (type == PrimitiveType.Cylinder)
                {
                    mesh = UnityEngine.Object.Instantiate(mesh);
                    Vector3[] vertices = mesh.vertices;
                    for (int i = 0; i < vertices.Length; i++) vertices[i].y *= 0.5f;
                    mesh.vertices = vertices;
                    mesh.RecalculateBounds();
                }
                if (Application.isPlaying) UnityEngine.Object.Destroy(fallback);
                else UnityEngine.Object.DestroyImmediate(fallback);
            }
            meshes[name] = mesh;
            return mesh;
        }

        public Transform Group(string name, Transform parent, Vector3 position)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        public Transform Shape(string name, string mesh, string materialName, Transform parent,
            Vector3 position, Vector3 scale, Vector3 rotation = default(Vector3))
        {
            return Shape(name, Mesh(mesh), Mat(materialName), parent, position, scale, rotation);
        }

        public Transform Shape(string name, Mesh mesh, Material material, Transform parent,
            Vector3 position, Vector3 scale, Vector3 rotation = default(Vector3))
        {
            Transform t = Group(name, parent, position);
            t.localScale = scale;
            t.localRotation = Quaternion.Euler(rotation);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            return t;
        }

        public Transform Block(string name, string material, Transform parent, Vector3 p, Vector3 size)
        {
            return Shape(name, "RoundBox", material, parent, p, size);
        }

        public Transform Ball(string name, string material, Transform parent, Vector3 p, Vector3 size)
        {
            return Shape(name, "RoundBall", material, parent, p, size);
        }

        public Transform Disc(string name, string material, Transform parent, Vector3 p, Vector3 size)
        {
            return Shape(name, "BevelDisc", material, parent, p, size);
        }

        public void Contact(Transform parent, Vector3 p, float width, float depth)
        {
            Transform t = Shape("Soft contact", Mesh("Quad"), Shadow, parent, p, new Vector3(width, depth, 1), new Vector3(90, 0, 0));
            MeshRenderer r = t.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public TextMesh Text(string name, Transform parent, Vector3 p, string text, float size, Color color,
            bool strong = true)
        {
            Transform t = Group(name, parent, p);
            TextMesh label = t.gameObject.AddComponent<TextMesh>();
            Font font = strong ? Bold : Regular;
            label.font = font;
            label.fontSize = 64;
            label.characterSize = size;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            label.text = text;
            if (font != null) t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            return label;
        }

        public static Vector3 World(FloorPoint point) { return new Vector3(point.X, 0, point.Z); }
    }
}
