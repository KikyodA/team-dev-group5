using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class KotobaTouchBlossoms : RawImage
{
    private const float Lifetime = .65f;
    private const float Turn = Mathf.PI * 2f;
    private const float HoldDelay = .22f;
    private const int MousePointer = int.MinValue;
    private static readonly Color Rose = new Color32(239, 94, 146, 255);
    private static readonly Color Blush = new Color32(255, 164, 198, 255);
    private static readonly Color Gold = new Color32(247, 173, 85, 255);

    private struct Blossom
    {
        public Vector2 ScreenPosition;
        public float Age;
        public float Angle;
    }

    private struct HeldContact
    {
        public Vector2 ScreenPosition;
        public float StartedAt;
    }

    private readonly Blossom[] blossoms = new Blossom[24];
    private readonly Dictionary<int, HeldContact> heldContacts = new Dictionary<int, HeldContact>();
    private int count;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        texture = PeachBlossomWind.CreatePetal();
    }

    protected override void OnDestroy()
    {
        if (texture != null) Destroy(texture);
        base.OnDestroy();
    }

    private void LateUpdate()
    {
        bool redraw = count > 0 || heldContacts.Count > 0;
        float delta = Mathf.Min(Time.unscaledDeltaTime, .1f);
        for (int i = count - 1; i >= 0; i--)
        {
            blossoms[i].Age += delta;
            if (blossoms[i].Age >= Lifetime) blossoms[i] = blossoms[--count];
        }

        int touches = Input.touchCount;
        for (int i = 0; i < touches; i++)
        {
            var touch = Input.GetTouch(i);
            UpdateContact(touch.fingerId, touch.position, touch.phase == TouchPhase.Began,
                touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled);
        }

        UpdateContact(MousePointer, Input.mousePosition, touches == 0 && Input.GetMouseButtonDown(0),
            touches == 0 && Input.GetMouseButton(0));
        if (redraw || count > 0 || heldContacts.Count > 0) SetVerticesDirty();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused) return;
        heldContacts.Clear();
        SetVerticesDirty();
    }

    private void UpdateContact(int id, Vector2 screenPosition, bool began, bool isHeld)
    {
        if (began && count < blossoms.Length)
            blossoms[count++] = new Blossom { ScreenPosition = screenPosition, Angle = Random.Range(0f, Turn) };

        if (!isHeld)
        {
            heldContacts.Remove(id);
            return;
        }

        if (began)
        {
            heldContacts[id] = new HeldContact { ScreenPosition = screenPosition, StartedAt = Time.unscaledTime };
        }
        else if (heldContacts.TryGetValue(id, out var contact))
        {
            contact.ScreenPosition = screenPosition;
            heldContacts[id] = contact;
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float scale = rectTransform.rect.height / 650f;
        for (int i = 0; i < count; i++)
        {
            var flower = blossoms[i];
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, flower.ScreenPosition,
                    null, out var origin)) continue;

            float progress = flower.Age / Lifetime;
            float opening = Mathf.SmoothStep(.55f, 1.2f, progress * 3f);
            float fade = 1f - Mathf.SmoothStep(.18f, .65f, progress);
            for (int petal = 0; petal < 5; petal++)
            {
                float angle = flower.Angle + petal * (Turn / 5f) + .3f * progress;
                Vector2 outward = Direction(angle);
                float radius = scale * opening;
                DrawPetal(mesh, origin + outward * (11f * radius), outward, 10f * radius, 15f * radius,
                    petal % 2 == 0 ? Rose : Blush, fade);
            }
            DrawPetal(mesh, origin, Vector2.up, 4f * scale, 4f * scale, Gold, fade);

            float spread = 1f - (1f - progress) * (1f - progress);
            float scatterFade = 1f - Mathf.SmoothStep(.30f, 1f, progress);
            for (int petal = 0; petal < 8; petal++)
            {
                float angle = flower.Angle + petal * (Turn / 8f);
                float distance = 14f + (40f + 9f * (petal % 3)) * spread;
                Vector2 center = origin + (Direction(angle) * distance + Vector2.down * (17f * progress * progress)) * scale;
                var axis = Direction(angle + (petal % 2 == 0 ? 2.6f : -2.6f) * progress);
                DrawPetal(mesh, center, axis, 5f * scale, 8f * scale,
                    petal % 2 == 0 ? Blush : Rose, scatterFade);
            }
        }

        foreach (var contact in heldContacts.Values)
        {
            float heldTime = Time.unscaledTime - contact.StartedAt - HoldDelay;
            if (heldTime <= 0f) continue;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, contact.ScreenPosition,
                    null, out var origin)) continue;

            float opacity = Mathf.SmoothStep(0f, 1f, heldTime / .16f);
            float radius = (32f + 3f * Mathf.Sin(heldTime * 5f)) * scale;
            for (int petal = 0; petal < 6; petal++)
            {
                float angle = petal * (Turn / 6f) - 2.4f * heldTime;
                Vector2 center = origin + Direction(angle) * radius;
                DrawPetal(mesh, center, Direction(angle - .85f), 5f * scale, 9f * scale,
                    petal % 2 == 0 ? Rose : Blush, opacity);
            }
        }
    }

    private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    private static void DrawPetal(VertexHelper mesh, Vector2 center, Vector2 up, float halfWidth, float halfHeight,
        Color tint, float opacity)
    {
        tint.a *= opacity;
        var right = new Vector2(up.y, -up.x);
        PeachBlossomWind.AddPetalQuad(mesh, center, right * halfWidth, up * halfHeight, tint);
    }
}
