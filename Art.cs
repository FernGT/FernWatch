using System.IO;
using System.Reflection;
using UnityEngine;

namespace FernWatch
{
    internal static class Art
    {
        private static Texture2D atlas;
        public static Texture2D Atlas { get { return atlas != null ? atlas : atlas = LoadAtlas(); } }

        public static GameObject Primitive(Transform parent, PrimitiveType type, string name)
        {
            GameObject made = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(made.GetComponent<Collider>());
            made.name = name;
            made.transform.SetParent(parent, false);
            return made;
        }

        public static Material Unlit(Texture texture, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader);
            material.color = color;
            if (texture != null)
                material.mainTexture = texture;
            return material;
        }

        private static Texture2D LoadAtlas()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FernWatch.png"))
            using (MemoryStream bytes = new MemoryStream())
            {
                stream.CopyTo(bytes);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                texture.ignoreMipmapLimit = true;
                if (!ImageConversion.LoadImage(texture, bytes.ToArray()))
                    throw new InvalidDataException("FernWatch.png could not be read");
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Trilinear;
                texture.anisoLevel = 4;
                return texture;
            }
        }
    }
}
