using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RetrievalTest : MonoBehaviour
{
    [SerializeField] private ItemRetrieval itemRetrieval;
    [SerializeField] private LostAndFoundDatabase database;

    [SerializeField] private int customerIndex = 0;

    private IEnumerator Start()
    {
        yield return itemRetrieval.InitializeItems();

        if (!itemRetrieval.IsInitialized)
            yield break;

        CustomerData customer =
            database.customers[customerIndex];

        List<ItemRanking> firstRankings = null;
        List<ItemRanking> secondRankings = null;

        // Rank using only the first clue.
        yield return itemRetrieval.RankItems(
            customer.firstClue,
            result => firstRankings = result
        );

        if (firstRankings == null)
            yield break;

        PrintRankings("FIRST CLUE", firstRankings);

        // Combine both clues and rank again.
        string combinedClues = customer.firstClue +
            " " + customer.secondClue;

        yield return itemRetrieval.RankItems(
            combinedClues,
            result => secondRankings = result
        );

        if (secondRankings == null)
            yield break;

        PrintRankings("COMBINED CLUES", secondRankings);

        Debug.Log("Correct item ID: " +
            customer.correctItemID);
    }

    private void PrintRankings(
        string title,
        List<ItemRanking> rankings)
    {
        string output = title + "\n";

        for (int i = 0; i < rankings.Count; i++)
        {
            ItemRanking ranking = rankings[i];

            output += (i + 1) + ". " +
                ranking.item.itemName + " | " +
                ranking.similarity.ToString("F4") + "\n";
        }

        Debug.Log(output);
    }
}