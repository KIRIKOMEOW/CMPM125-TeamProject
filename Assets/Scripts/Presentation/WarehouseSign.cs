using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class WarehouseSign : MonoBehaviour
{
    [SerializeField] private Sprite english;
    [SerializeField] private Sprite chinese;

    private void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => Loc.Changed -= Refresh;
    private void Refresh() => GetComponent<SpriteRenderer>().sprite = Loc.Current == Language.Chinese ? chinese : english;
}
