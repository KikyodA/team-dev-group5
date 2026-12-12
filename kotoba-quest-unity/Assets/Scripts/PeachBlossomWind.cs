using UnityEngine;
using UnityEngine.UI;

/// <summary>Spawns new petals for as long as the Home screen is open.</summary>
public sealed class PeachBlossomWind : RawImage
{
    private const int Capacity = 220;
    private static readonly Color[] Palette =
    {
        new Color32(255, 165, 186, 255),
        new Color32(255, 193, 210, 255),
        new Color32(244, 131, 162, 255),
        new Color32(255, 211, 223, 255),
        new Color32(250, 154, 179, 255)
    };

    private struct Petal
    {
        public Vector2 Position;
        public Vector2 Speed;
        public float Angle, Spin, Phase, Flutter, Size, Depth, Age, Lifetime;
        public Color Tint;
    }

    private readonly Petal[] petals = new Petal[Capacity];
    private readonly System.Random random = new System.Random();
    private int count;
    private float time, emission;

    protected override void Start()
    {
        base.Start();
        texture = CreatePetal();
        raycastTarget = false;

        // Build a little wind history so there are petals on the first visible frame.
        for (int i = 0; i < 64; i++) Advance(.125f);
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        Advance(Mathf.Min(Time.unscaledDeltaTime, .1f));
        SetVerticesDirty();
    }

    protected override void OnDestroy()
    {
        if (texture != null) Destroy(texture);
        base.OnDestroy();
    }

    private void Advance(float delta)
    {
        time += delta;
        float gust = Mathf.PerlinNoise(time * .18f, 1.83f);
        emission += Mathf.Lerp(21f, 36f, gust) * delta;
        while (emission >= 1f)
        {
            if (count < Capacity) petals[count++] = Spawn();
            emission -= 1f;
        }

        for (int i = count - 1; i >= 0; i--)
        {
            ref Petal petal = ref petals[i];
            petal.Age += delta;
            float flutter = petal.Age * petal.Flutter + petal.Phase;
            petal.Position.x += (petal.Speed.x - .06f * gust + .034f * Mathf.Sin(flutter)) * delta;
            petal.Position.y += (petal.Speed.y + .028f * Mathf.Cos(flutter * .75f)) * delta;
            petal.Angle += petal.Spin * delta;
            if (petal.Age >= petal.Lifetime || petal.Position.x < -.07f || petal.Position.y < -.08f)
                petals[i] = petals[--count];
        }
    }

    private Petal Spawn()
    {
        float depth = Mathf.Pow(Pick(), 1.8f);
        float depthSpeed = Mathf.Lerp(.65f, 1.5f, depth);
        bool fromTree = Pick() < .31f;
        return new Petal
        {
            Position = new Vector2(fromTree ? Range(.63f, 1.1f) : Range(-.09f, 1.22f),
                fromTree ? Range(.70f, 1.06f) : Range(1.01f, 1.13f)),
            Speed = new Vector2(Range(-.074f, .045f), Range(-.149f, -.079f)) * depthSpeed,
            Angle = Range(0f, Mathf.PI * 2),
            Spin = Range(-2.2f, 2f),
            Phase = Range(0f, Mathf.PI * 2),
            Flutter = Range(2.8f, 7f),
            Size = Mathf.Lerp(5f, 40f, depth) * Range(.79f, 1.32f),
            Depth = depth,
            Age = 0f,
            Lifetime = Range(9f, 14f),
            Tint = Palette[random.Next(Palette.Length)]
        };
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (texture == null) return;
        var bounds = GetPixelAdjustedRect();

        for (int i = 0; i < count; i++)
        {
            ref readonly Petal petal = ref petals[i];
            Vector2 center = new Vector2(bounds.xMin + bounds.width * petal.Position.x,
                bounds.yMin + bounds.height * petal.Position.y);
            if (center.x < bounds.xMin - petal.Size || center.x > bounds.xMax + petal.Size
                || center.y < bounds.yMin - petal.Size || center.y > bounds.yMax + petal.Size)
                continue;

            float flutter = petal.Age * petal.Flutter + petal.Phase;
            float angle = petal.Angle + .34f * Mathf.Sin(flutter);
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float fold = Mathf.Lerp(.18f, 1f, Mathf.Abs(Mathf.Cos(flutter * .79f)));
            Vector2 right = axis * (.5f * petal.Size * fold);
            Vector2 up = new Vector2(-axis.y, axis.x) * (.55f * petal.Size);

            Color tint = petal.Tint;
            float spawnFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .4f, petal.Age));
            tint.a = spawnFade * Mathf.Lerp(.52f, .95f, petal.Depth);
            AddPetalQuad(mesh, center, right, up, tint);
        }
    }

    internal static void AddPetalQuad(VertexHelper mesh, Vector2 center, Vector2 right, Vector2 up, Color tint)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(center - right - up, tint, Vector2.zero);
        mesh.AddVert(center - right + up, tint, Vector2.up);
        mesh.AddVert(center + right + up, tint, Vector2.one);
        mesh.AddVert(center + right - up, tint, Vector2.right);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }

    private float Pick() => (float)random.NextDouble();
    private float Range(float min, float max) => Mathf.Lerp(min, max, Pick());

    internal static Texture2D CreatePetal()
    {
        const int size = 64;
        var petal = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Painted peach blossom petal",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size;
            float v = (y + .5f) / size;
            float height = Mathf.InverseLerp(.087f, .91f, v);
            float mid = .49f + .15f * (height - .5f);
            float span = .36f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * height)), .52f)
                * Mathf.Lerp(.55f, 1.22f, height);
            float edge = span - Mathf.Abs(u - mid);
            float notch = Vector2.Distance(new Vector2(u, v), new Vector2(.57f, .916f)) - .069f;
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(edge, notch) * 29f));
            float sideLight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(u - mid) * 3.7f);
            float shade = Mathf.Lerp(.64f, 1f, .69f * height + .31f * sideLight);
            pixels[y * size + x] = new Color(1f, shade, shade * .99f, alpha);
        }
        petal.SetPixels(pixels);
        petal.Apply(false, true);
        return petal;
    }
}
