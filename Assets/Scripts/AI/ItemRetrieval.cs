using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ItemRetrieval : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private OllamaManager ollamaManager;
    [SerializeField] private LostAndFoundDatabase database;

    public bool IsInitialized { get; private set; }

    // Generate and cache all item embeddings.
    public IEnumerator InitializeItems()
    {
        if (IsInitialized)
            yield break;

        Debug.Log("Generating shelf item embeddings...");

        string[] descriptions =
            new string[database.items.Length];

        for (int i = 0; i < database.items.Length; i++)
        {
            ItemData item = database.items[i];

            descriptions[i] = "search_document: " +
                item.itemName + ". " + item.description;
        }

        float[][] embeddings = null;

        yield return ollamaManager.GetEmbeddings(
            descriptions,
            result => embeddings = result
        );

        if (embeddings == null ||
            embeddings.Length != database.items.Length)
        {
            Debug.LogError("Failed to generate item embeddings.");
            yield break;
        }

        for (int i = 0; i < database.items.Length; i++)
        {
            database.items[i].embedding = embeddings[i];
        }

        IsInitialized = true;

        Debug.Log("All " + database.items.Length +
            " item embeddings successfully generated.");
    }

    // Rank all items based on a customer clue.
    public IEnumerator RankItems(
        string clue,
        Action<List<ItemRanking>> callback)
    {
        if (!IsInitialized)
        {
            Debug.LogError("Item embeddings are not initialized.");
            callback?.Invoke(null);
            yield break;
        }

        float[][] queryEmbedding = null;

        yield return ollamaManager.GetEmbeddings(
            new string[] { "search_query: " + clue },
            result => queryEmbedding = result
        );

        if (queryEmbedding == null ||
            queryEmbedding.Length == 0 ||
            queryEmbedding[0] == null)
        {
            Debug.LogError("Failed to generate clue embedding.");
            callback?.Invoke(null);
            yield break;
        }

        List<ItemRanking> rankings =
            new List<ItemRanking>();

        foreach (ItemData item in database.items)
        {
            float similarity = OllamaManager.CosineSimilarity(
                item.embedding,
                queryEmbedding[0]
            );

            rankings.Add(new ItemRanking(item, similarity));
        }

        // Sort highest similarity to lowest.
        rankings.Sort(
            (a, b) => b.similarity.CompareTo(a.similarity)
        );

        callback?.Invoke(rankings);
    }
}