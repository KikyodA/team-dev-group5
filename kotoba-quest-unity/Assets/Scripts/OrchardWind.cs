using UnityEngine;
using UnityEngine.UI;

/// <summary>Moves loose leaves in the Home background.</summary>
public sealed class OrchardWind : MonoBehaviour
{
    private const int LeafCount = 7;
    private static readonly Color[] LeafColors =
    {
        new Color32(110, 119, 51, 255),
        new Color32(155, 144, 66, 255),
        new Color32(123, 136, 71, 255),
        new Color32(194, 153, 65, 255)
    };

    private sealed class Particle
    {
        public Image Image;
        public Vector2 Origin;
        public float Age;
        public float Lifetime;
        public float Delay;
        public float Phase;
        public float Spin;
        public float Size;
        public float Drift;
        public float Fall;
        public Color Color;
    }

    private readonly Particle[] particles = new Particle[LeafCount];
    private readonly System.Random random = new System.Random();
    private Sprite leafSprite;
    private RectTransform layer;

    private void Start()
    {
        layer = (RectTransform)transform;
        leafSprite = MakeLeaf();
        for (int i = 0; i < particles.Length; i++)
        {
            var obj = new GameObject("Windblown leaf",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            obj.transform.SetParent(layer, false);
            var image = obj.GetComponent<Image>();
            image.sprite = leafSprite;
            image.raycastTarget = false;
            var particle = new Particle { Image = image };
            ResetParticle(particle, i * .66f);
            if (i < 3)
            {
                particle.Delay = 0f;
                particle.Age = Range(.14f, .86f) * particle.Lifetime;
            }
            particles[i] = particle;
        }
    }

    private void OnDestroy()
    {
        if (leafSprite != null)
        {
            Destroy(leafSprite.texture);
            Destroy(leafSprite);
        }
    }

    private void LateUpdate()
    {
        if (layer == null) return;
        float delta = Time.unscaledDeltaTime;
        var bounds = layer.rect;
        foreach (var particle in particles)
        {
            if (particle.Delay > 0f)
            {
                particle.Delay -= delta;
                continue;
            }

            particle.Age += delta;
            float progress = particle.Age / particle.Lifetime;
            if (progress >= 1f)
            {
                ResetParticle(particle, Range(.15f, 2f));
                continue;
            }

            float flutter = particle.Age * 4.35f + particle.Phase;
            float sway = .03f * (Mathf.Sin(flutter * .55f) - Mathf.Sin(particle.Phase * .55f));
            Vector2 uv = particle.Origin + new Vector2(particle.Drift * progress + sway,
                -particle.Fall * progress + .017f * Mathf.Sin(flutter));
            var rect = particle.Image.rectTransform;
            rect.anchoredPosition = new Vector2((uv.x - .5f) * bounds.width, (uv.y - .5f) * bounds.height);
            rect.localRotation = Quaternion.Euler(0, 0, particle.Phase * 55f + particle.Spin * particle.Age + 23f * Mathf.Sin(flutter));
            rect.localScale = new Vector3(Mathf.Lerp(.21f, 1f, Mathf.Abs(Mathf.Cos(flutter * .83f))), 1f, 1f);
            rect.sizeDelta = new Vector2(particle.Size, particle.Size);
            Color shade = particle.Color;
            shade.a = .91f * Ease(0f, .1f, progress) * (1f - Ease(.75f, 1f, progress));
            particle.Image.color = shade;
        }
    }

    private void ResetParticle(Particle particle, float delay)
    {
        particle.Origin = new Vector2(Range(.66f, .98f), Range(.55f, .96f));
        particle.Age = 0f;
        particle.Lifetime = Range(5.5f, 9f);
        particle.Delay = delay;
        particle.Phase = Range(0f, 6.28f);
        particle.Spin = Range(-55f, 65f);
        particle.Size = Range(14f, 29f);
        particle.Drift = Range(-.57f, -.29f);
        particle.Fall = .34f;
        particle.Color = LeafColors[random.Next(LeafColors.Length)];
        particle.Image.color = Color.clear;
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    private static float Ease(float from, float to, float value)
        => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

    private static Sprite MakeLeaf()
    {
        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Orchard leaf",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float along = (x + .5f) / size;
            float cross = (y + .5f) / size;
            float spine = .43f + .15f * along;
            float halfWidth = .19f * Mathf.Pow(Mathf.Sin(along * Mathf.PI), .78f);
            float alpha = Mathf.Clamp01((halfWidth - Mathf.Abs(cross - spine)) * size);
            float color = Mathf.Abs(cross - spine) < .022f ? 1f : cross < spine ? .73f : .92f;
            pixels[y * size + x] = new Color(color, color, color, alpha);
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
    }
}
