// The offscreen review renderer is included only in editor and development players.
#pragma warning disable UAC0009
#if UNITY_EDITOR || DEVELOPMENT_BUILD
#pragma warning restore UAC0009
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public sealed class ArtReviewFrame : IDisposable
{
    public int Width { get; }
    public int Height { get; }
    private readonly string directory;
    private readonly Camera uiCamera;
    private readonly RenderTexture world;
    private readonly RenderTexture composite;
    private readonly Texture2D pixels;
    private readonly RectTransform canvasRect;

    public ArtReviewFrame(Canvas canvas, string directory, int width, int height)
    {
        this.directory = directory;
        Width = width;
        Height = height;
        float pixelScale = height / 540f;
        // A batch GameView can have an unrelated aspect ratio. A world canvas exactly
        // matching this second camera preserves the shipping overlay's native coordinates.
        int uiLayer = LayerMask.NameToLayer("UI");
        foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true))
            child.gameObject.layer = uiLayer;
        canvas.GetComponent<CanvasScaler>().enabled = false;
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.scaleFactor = pixelScale;
        canvasRect = (RectTransform)canvas.transform;
        canvasRect.pivot = new Vector2(.5f, .5f);
        canvasRect.sizeDelta = new Vector2(Width, Height) / pixelScale;
        canvasRect.localScale = Vector3.one;
        canvasRect.SetPositionAndRotation(new Vector3(10000, 10000, 0), Quaternion.identity);

        world = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        composite = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        world.filterMode = composite.filterMode = FilterMode.Point;
        pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        uiCamera = new GameObject("Review Overlay Camera").AddComponent<Camera>();
        uiCamera.enabled = false;
        uiCamera.transform.position = canvasRect.position + Vector3.back * 10;
        uiCamera.orthographic = true;
        uiCamera.orthographicSize = canvasRect.sizeDelta.y * .5f;
        uiCamera.aspect = (float)Width / Height;
        uiCamera.clearFlags = CameraClearFlags.SolidColor;
        uiCamera.backgroundColor = Color.black;
        uiCamera.cullingMask = 1 << uiLayer;
        uiCamera.allowHDR = false;
        uiCamera.allowMSAA = false;
        uiCamera.targetTexture = composite;
        uiCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        canvas.worldCamera = uiCamera;

        var background = new GameObject("Resolved World", typeof(RectTransform), typeof(RawImage));
        background.layer = uiLayer;
        var rect = (RectTransform)background.transform;
        rect.SetParent(canvasRect, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = background.GetComponent<RawImage>();
        image.texture = world;
        image.raycastTarget = false;
    }

    public void Frame(Camera camera, string name, Vector3? playerCenter = null, Vector3? bossCenter = null)
    {
        RenderTexture previous = RenderTexture.active;
        RenderTexture originalTarget = camera.targetTexture;
        try
        {
            camera.targetTexture = world;
            camera.Render();
            string playerViewport = CheckSubject(camera, name, "player", playerCenter);
            string bossViewport = CheckSubject(camera, name, "boss", bossCenter);
            if (playerCenter.HasValue) Debug.Log($"ART_REVIEW VIEW {name} {playerViewport} {bossViewport}");
            canvasRect.ForceUpdateRectTransforms();
            Canvas.ForceUpdateCanvases();
            uiCamera.Render();
            RenderTexture.active = composite;
            pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            pixels.Apply();
            ValidateFrame(name);
            File.WriteAllBytes(Path.Combine(directory, name + ".png"), pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = originalTarget;
            RenderTexture.active = previous;
        }
    }

    private static string CheckSubject(Camera camera, string name, string label, Vector3? point)
    {
        if (!point.HasValue) return "";
        Vector3 viewport = camera.WorldToViewportPoint(point.Value);
        string coordinates = FormattableString.Invariant($"{label}=({viewport.x:F4},{viewport.y:F4})");
        if (viewport.z <= 0 || viewport.x < .08f || viewport.x > .92f || viewport.y < .1f || viewport.y > .9f)
            throw new InvalidOperationException($"{name} subject is outside the safe frame: {coordinates}");
        return coordinates;
    }

    private void ValidateFrame(string name)
    {
        // The same UI transform must land on every output corner at any capture scale.
        var corners = new Vector3[4];
        canvasRect.GetWorldCorners(corners);
        for (int i = 0; i < 4; i++)
        {
            Vector2 expected = new Vector2(i >= 2 ? 1f : 0f, i == 1 || i == 2 ? 1f : 0f);
            Vector2 actual = uiCamera.WorldToViewportPoint(corners[i]);
            if ((actual - expected).sqrMagnitude > 0.00001f)
                throw new InvalidOperationException("Capture canvas does not fill the image: " + name);
        }
        var samples = new System.Collections.Generic.HashSet<Color32>();
        for (int y = Height / 32; y < Height; y += Mathf.Max(1, Height / 16))
        for (int x = Width / 48; x < Width; x += Mathf.Max(1, Width / 24))
            samples.Add(pixels.GetPixel(x, y));
        if (samples.Count < 4) throw new InvalidOperationException("Blank captured frame: " + name);
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(uiCamera.gameObject);
        UnityEngine.Object.Destroy(pixels);
        RenderTexture.ReleaseTemporary(composite);
        RenderTexture.ReleaseTemporary(world);
    }
}
#endif
