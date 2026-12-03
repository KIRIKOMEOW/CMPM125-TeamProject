using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class PixelClip
{
    public string id;
    public float fps;
    public bool loop;
    public Sprite[] frames;
    public Sprite[] emissive;
    public Sprite[] legs;
    public int Count => frames.Length;
}

public sealed class PixelAnimationLibrary : ScriptableObject
{
    public PixelClip[] clips = Array.Empty<PixelClip>();
    public Material corpseLit, corpseEmission;

    private static PixelAnimationLibrary instance;
    private Dictionary<string, PixelClip> byId;

    public static PixelAnimationLibrary Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<PixelAnimationLibrary>("NightShiftAnimations");
            return instance;
        }
    }

    public PixelClip Find(string id)
    {
        if (byId == null)
        {
            byId = new Dictionary<string, PixelClip>();
            foreach (PixelClip clip in clips) byId.Add(clip.id, clip);
        }
        return byId.TryGetValue(id, out PixelClip result) ? result : null;
    }

    private void OnEnable() => byId = null;
}
