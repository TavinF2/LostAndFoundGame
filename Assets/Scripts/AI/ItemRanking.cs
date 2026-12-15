using UnityEngine;

public class ItemRanking
{
    public ItemData item;
    public float similarity;

    public ItemRanking(ItemData item, float similarity)
    {
        this.item = item;
        this.similarity = similarity;
    }
}