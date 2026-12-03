using UnityEngine;
using UnityEngine.UI;

public class HudShade : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect rect = GetPixelAdjustedRect();
        Color32 top = color;
        Color32 bottom = new Color32(top.r, top.g, top.b, 0);
        mesh.Clear();
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin), bottom, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMin, rect.yMax), top, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax), top, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMin), bottom, Vector2.zero);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }
}
