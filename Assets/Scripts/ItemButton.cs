using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemButton : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text rankText;
    [SerializeField] private TMP_Text itemNameText;
    [SerializeField] private TMP_Text similarityText;
    [SerializeField] private Button button;

    private ItemRanking currentRanking;

    private Action<ItemRanking> onSelected;

    public void Setup(
        ItemRanking ranking,
        int rank,
        Action<ItemRanking> selectionCallback)
    {
        currentRanking = ranking;
        onSelected = selectionCallback;

        rankText.text = "#" + rank;

        itemNameText.text = ranking.item.itemName;

        similarityText.text =
            ranking.similarity.ToString("F4");

        button.onClick.RemoveListener(SelectItem);
        button.onClick.AddListener(SelectItem);
    }

    private void SelectItem()
    {
        Debug.Log("Button clicked detected: " + currentRanking.item.itemName);
        onSelected?.Invoke(currentRanking);
    }
}