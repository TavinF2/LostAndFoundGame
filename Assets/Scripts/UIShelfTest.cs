
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShelfUITest : MonoBehaviour
{
    [Header("AI References")]
    [SerializeField] private ItemRetrieval itemRetrieval;
    [SerializeField] private LostAndFoundDatabase database;

    [Header("Shelf References")]
    [SerializeField] private ItemButton itemButtonPrefab;
    [SerializeField] private Transform itemList;

    [Header("Customer UI")]
    [SerializeField] private TMP_Text customerNameText;
    [SerializeField] private TMP_Text firstClueText;

    [Header("Inspection UI")]
    [SerializeField] private TMP_Text selectedItemNameText;
    [SerializeField] private TMP_Text selectedItemDescriptionText;

    private IEnumerator Start()
    {
        yield return itemRetrieval.InitializeItems();

        if (!itemRetrieval.IsInitialized)
            yield break;

        CustomerData customer = database.customers[0];

        customerNameText.text = customer.customerName;
        firstClueText.text = customer.firstClue;

        List<ItemRanking> rankings = null;

        yield return itemRetrieval.RankItems(
            customer.firstClue,
            result => rankings = result
        );

        if (rankings == null)
            yield break;

        DisplayRankings(rankings);
    }

    private void DisplayRankings(
        List<ItemRanking> rankings)
    {
        foreach (Transform child in itemList)
        {
            Destroy(child.gameObject);
        }

        for (int i = 0; i < rankings.Count; i++)
        {
            ItemButton newButton = Instantiate(
                itemButtonPrefab,
                itemList
            );

            newButton.Setup(
                rankings[i],
                i + 1,
                SelectItem
            );
        }
    }

    private void SelectItem(ItemRanking ranking)
    {
        selectedItemNameText.text =
            ranking.item.itemName;

        selectedItemDescriptionText.text =
            ranking.item.description;

        Debug.Log("Selected: " + ranking.item.itemName);
    }
}
