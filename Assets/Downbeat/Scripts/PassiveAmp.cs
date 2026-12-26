using UnityEngine;
using UnityEngine.Rendering;

namespace Downbeat
{
    /// <summary>
    /// Placeholder for the tutorial's enemy: a bass amp made of primitives, 0.75 m tall. Its speaker jumps and
    /// glows on every beat the player hits.
    /// </summary>
    public sealed class PassiveAmp
    {
        const float ThumpSeconds = 0.15f;
        const float ThumpMetres = 0.06f;

        // CreatePrimitive fails in the stripped Quest build if no code names its components. AddPart names the others.
        static readonly System.Type KeepMeshFilter = typeof(MeshFilter);

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly Color Cabinet = new Color32(0x1f, 0x10, 0x36, 0xff);
        static readonly Color Dark = new Color32(0x0c, 0x05, 0x18, 0xff);
        static readonly Color ConeColor = new Color32(0x3a, 0x1f, 0x5c, 0xff);

        // Emission is switched on in the asset, so the Quest build has that shader variant.
        readonly Material material = Resources.Load<Material>("Materials/PassiveAmp");
        readonly MaterialPropertyBlock colors = new MaterialPropertyBlock();
        readonly Transform root, speaker;
        readonly Renderer cone, dustCap;
        float thumpAt = float.NegativeInfinity;

        public PassiveAmp(Transform parent)
        {
            root = new GameObject("Passive Amp").transform;
            root.SetParent(parent, false);

            // The front is at z = 0 and faces the player, who is on the -z side.
            Box(root, 0, 0.375f, 0.2f, 0.75f, 0.75f, 0.4f, Cabinet);
            Box(root, 0, 0.3f, 0, 0.67f, 0.54f, 0.01f, Dark);
            Box(root, 0, 0.65f, 0, 0.67f, 0.11f, 0.02f, ConeColor);
            for (int i = 0; i < 4; i++) Disc(root, -0.25f + 0.09f * i, 0.65f, -0.015f, 0.045f, 0.02f, TimingTestView.Dim);
            Color neon = TimingTestView.Violet;
            foreach (int side in new[] { -1, 1 })
            {
                Box(root, side * 0.365f, 0.375f, -0.005f, 0.02f, 0.75f, 0.02f, Color.black, neon);
                Box(root, 0, 0.375f + side * 0.365f, -0.005f, 0.75f, 0.02f, 0.02f, Color.black, neon);
            }

            Disc(root, 0, 0.3f, -0.01f, 0.5f, 0.02f, Color.black, neon);
            Disc(root, 0, 0.3f, -0.02f, 0.46f, 0.02f, Dark);
            speaker = new GameObject("Speaker").transform;
            speaker.SetParent(root, false);
            cone = Disc(speaker, 0, 0.3f, -0.03f, 0.39f, 0.02f, ConeColor);
            dustCap = AddPart<SphereCollider>(speaker, PrimitiveType.Sphere, new Vector3(0, 0.3f, -0.04f),
                new Vector3(0.15f, 0.15f, 0.06f), Dark, Color.black);
        }

        public bool Visible { set => root.gameObject.SetActive(value); }

        public void MoveTo(Vector3 position, Quaternion rotation) => root.SetPositionAndRotation(position, rotation);

        public void Thump() => thumpAt = Time.realtimeSinceStartup;

        /// <summary>Call every frame while visible.</summary>
        public void Animate()
        {
            float push = 1 - Mathf.Clamp01((Time.realtimeSinceStartup - thumpAt) / ThumpSeconds);
            speaker.localPosition = new Vector3(0, 0, -ThumpMetres * push);
            SetColor(cone, ConeColor, TimingTestView.Magenta * push);
            SetColor(dustCap, Dark, TimingTestView.White * push);
        }

        Renderer Box(Transform parent, float x, float y, float z, float width, float height, float depth, Color color,
            Color emission = default) =>
            AddPart<BoxCollider>(parent, PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(width, height, depth),
                color, emission);

        // A cylinder on its side. Its height is 2 units, so depth is halved.
        Renderer Disc(Transform parent, float x, float y, float z, float diameter, float depth, Color color,
            Color emission = default)
        {
            Renderer disc = AddPart<CapsuleCollider>(parent, PrimitiveType.Cylinder, new Vector3(x, y, z),
                new Vector3(diameter, depth / 2, diameter), color, emission);
            disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
            return disc;
        }

        // Naming the collider type here also keeps it in the stripped Quest build.
        Renderer AddPart<T>(Transform parent, PrimitiveType shape, Vector3 position, Vector3 scale, Color color,
            Color emission) where T : Collider
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.Destroy(part.GetComponent<T>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            SetColor(renderer, color, emission);
            return renderer;
        }

        void SetColor(Renderer renderer, Color color, Color emission)
        {
            colors.SetColor(BaseColor, color);
            colors.SetColor(EmissionColor, emission);
            renderer.SetPropertyBlock(colors);
        }
    }
}
