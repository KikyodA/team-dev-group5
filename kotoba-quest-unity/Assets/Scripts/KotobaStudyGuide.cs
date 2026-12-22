using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public sealed class KotobaStudyGuide : MonoBehaviour
{
    private enum Pose { Determined, Happy, Sad }

    private const float ReactionDuration = 2.4f;
    private const float WindupDuration = .09f;
    private const float BraceDuration = .30f;
    private const float FadeDuration = .18f;
    private const float LikeFrameFadeDuration = .065f;
    private const float RoomAspect = 1672f / 941f;
    private const float PortraitAspect = 636f / 700f;
    private const float DeskItemsBottom = .146f;
    private const float DeskBackEdge = .188f;
    private RawImage portrait, reaction;
    private RectMask2D tableMask;
    private Texture expressions, writing, deskLike;
    private Pose pose;
    private float reactionStartedAt;
    private Vector2Int screenSize;
    private float centerX = .5f;
    private float fixedHeight;

    private void Awake()
    {
        portrait = GetComponent<RawImage>();
        expressions = portrait.texture;
        writing = Resources.Load<Texture2D>("Brand/StudyWriting");
        deskLike = Resources.Load<Texture2D>("Brand/StudyDeskLike");
        ShowWriting();
        portrait.rectTransform.pivot = new Vector2(.5f, 0);

        var clipArea = new GameObject("Mép bàn che nhân vật", typeof(RectTransform), typeof(RectMask2D));
        tableMask = clipArea.GetComponent<RectMask2D>();
        StretchOver(tableMask.rectTransform, portrait.rectTransform);
        tableMask.enabled = false;

        var overlay = new GameObject("Biểu cảm", typeof(RectTransform), typeof(RawImage));
        reaction = overlay.GetComponent<RawImage>();
        StretchOver(reaction.rectTransform, tableMask.rectTransform);
        reaction.texture = expressions;
        reaction.raycastTarget = false;

        SetBlend(0f);
        FitAtDesk();
    }

    /// <summary>Used by the upright layout, where the room is only the top part of the screen.</summary>
    public void FitCompactRoom(float center, float height)
    {
        centerX = center;
        fixedHeight = height;
        screenSize = Vector2Int.zero;
        FitAtDesk();
    }

    public void ShowReaction(bool correct)
    {
        ShowWriting();
        reactionStartedAt = Time.unscaledTime;
        pose = correct ? Pose.Happy : Pose.Sad;
        tableMask.enabled = pose == Pose.Sad;
        SetBlend(0f);
    }

    private void Update()
    {
        FitAtDesk();
        float elapsed = Time.unscaledTime - reactionStartedAt;
        if (pose != Pose.Determined)
        {
            if (elapsed >= ReactionDuration)
            {
                pose = Pose.Determined;
                tableMask.enabled = false;
                SetBlend(0f);
            }
            else
            {
                bool brace = pose == Pose.Happy && deskLike != null;
                float expressionStart = brace ? BraceDuration : WindupDuration;

                if (brace && elapsed < expressionStart)
                {
                    SetDeskLikeFrame(reaction, 0);
                    SetBlend(Mathf.SmoothStep(0f, 1f, elapsed / .09f));
                }
                else
                {
                    if (brace) SetDeskLikeFrame(reaction, 1);
                    else SetFrame(reaction, expressions, (int)pose, atDesk: false);
                    float fadeDuration = brace ? LikeFrameFadeDuration : FadeDuration;
                    if (elapsed >= expressionStart + fadeDuration) ShowWriting();
                    else if (brace) SetDeskLikeFrame(portrait, 0);

                    float fadeIn = Mathf.SmoothStep(0f, 1f, (elapsed - expressionStart) / fadeDuration);
                    float fadeOut = Mathf.SmoothStep(1f, 0f, (elapsed - (ReactionDuration - .28f)) / .28f);
                    SetBlend(fadeIn * fadeOut);
                }
            }
        }
        if (pose == Pose.Determined) ShowWriting();
        if (tableMask.enabled)
        {
            var room = (RectTransform)portrait.rectTransform.parent;
            var padding = new Vector4(0f, (DeskBackEdge - DeskItemsBottom) * room.rect.height, 0f, 0f);
            if (tableMask.padding != padding) tableMask.padding = padding;
        }
    }

    private void ShowWriting()
    {
        bool hasWriting = writing != null;
        int stroke = hasWriting ? Mathf.FloorToInt(Time.unscaledTime * 3.2f) % 2 : 0;
        SetFrame(portrait, hasWriting ? writing : expressions, stroke, atDesk: hasWriting);
    }

    private void FitAtDesk()
    {
        var size = new Vector2Int(Screen.width, Screen.height);
        if (size == screenSize || size.y <= 0) return;
        screenSize = size;
        float visibleWidth = Mathf.Clamp01((float)size.x / size.y / RoomAspect);
        float height = Mathf.Min(.57f, visibleWidth * .94f * RoomAspect / PortraitAspect);
        if (fixedHeight > 0f) height = fixedHeight;
        float halfWidth = height * PortraitAspect / RoomAspect / 2f;
        var rect = portrait.rectTransform;
        rect.anchorMin = new Vector2(centerX - halfWidth, DeskItemsBottom);
        rect.anchorMax = new Vector2(centerX + halfWidth, DeskItemsBottom + height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void StretchOver(RectTransform layer, RectTransform parent)
    {
        layer.SetParent(parent, false);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
    }

    private void SetBlend(float amount)
    {
        portrait.color = new Color(1f, 1f, 1f, 1f - amount);
        reaction.color = new Color(1f, 1f, 1f, amount);
    }

    private static void SetFrame(RawImage image, Texture atlas, int cell, bool atDesk)
    {
        const float cellWidth = 1f / 3f;
        const float gutter = 44f / 2172f;
        image.texture = atlas;
        image.uvRect = new Rect(cell * cellWidth + gutter, atDesk ? 2f / 724f : 14f / 724f,
            cellWidth - 2 * gutter, atDesk ? 718f / 724f : 700f / 724f);
    }

    private void SetDeskLikeFrame(RawImage image, int cell)
    {
        const float cellWidth = .5f;
        const float gutter = .035f;
        image.texture = deskLike;
        image.uvRect = new Rect(cell * cellWidth + gutter, .002f, cellWidth - 2f * gutter, .998f);
    }
}
