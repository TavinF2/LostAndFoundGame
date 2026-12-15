using System;
using UnityEngine;

[Serializable]
public class ItemData
{
    public int itemID;

    public string itemName;

    [TextArea(2, 4)]
    public string description;

    [NonSerialized]
    public float[] embedding;
}

[Serializable]
public class CustomerData
{
    public string customerName;

    [TextArea(2, 4)]
    public string firstClue;

    [TextArea(2, 4)]
    public string secondClue;

    public int correctItemID;
}