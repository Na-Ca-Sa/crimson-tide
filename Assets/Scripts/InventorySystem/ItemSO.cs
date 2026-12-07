using UnityEngine;

[CreateAssetMenu(fileName = "Item", menuName = "NewItem")]
public class ItemSO : ScriptableObject
{
    public string itemName;
    public string description;
    public Sprite icon;
    public GameObject itemPrefab;
    public GameObject handItemPrefab;
    public int maxStackSize = 5;
}