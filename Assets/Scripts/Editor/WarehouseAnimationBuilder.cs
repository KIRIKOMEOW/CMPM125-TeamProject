using UnityEditor;

public static class WarehouseAnimationBuilder
{
    [MenuItem("Night Shift/Animate Environmental Lighting")]
    public static void AnimateLighting()
    {
        WarehouseLightingBuilder.GenerateLighting();
    }
}
