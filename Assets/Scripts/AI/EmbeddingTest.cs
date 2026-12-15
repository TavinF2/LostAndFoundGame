using System.Collections;
using System.Linq;
using UnityEngine;

public class EmbeddingTest : MonoBehaviour
{
    [SerializeField] private OllamaManager ollamaManager;

    private string[] itemNames =
    {
        "Headphones",
        "Wireless Earbuds",
        "Wallet",
        "Umbrella"
    };

    private string[] itemDescriptions =
    {
        "search_document: Black over-ear headphones " +
        "with padded ear cups.",

        "search_document: Small black wireless earbuds " +
        "inside a charging case.",

        "search_document: Brown leather wallet " +
        "containing money and bank cards.",

        "search_document: Blue collapsible umbrella " +
        "used for protection from rain."
    };

    private string firstClue =
        "I lost something black that I use to listen to music.";

    private string secondClue =
        "It fits inside a small charging case.";

    private float[][] itemEmbeddings;

    private IEnumerator Start()
    {
        Debug.Log("Generating item embeddings...");

        yield return ollamaManager.GetEmbeddings(
            itemDescriptions,
            result => itemEmbeddings = result);

        if (itemEmbeddings == null ||
            itemEmbeddings.Length != itemNames.Length)
        {
            Debug.LogError("Failed to generate item embeddings.");
            yield break;
        }

        Debug.Log("Item embeddings successfully generated!");

        yield return RankItems(firstClue);

        yield return RankItems(firstClue + " " + secondClue);
    }

    private IEnumerator RankItems(string clue)
    {
        float[][] queryEmbedding = null;

        yield return ollamaManager.GetEmbeddings(
            new string[] { "search_query: " + clue },
            result => queryEmbedding = result);

        if (queryEmbedding == null || queryEmbedding.Length == 0)
        {
            Debug.LogError("Failed to generate clue embedding.");
            yield break;
        }

        float[] scores = new float[itemNames.Length];

        for (int i = 0; i < itemNames.Length; i++)
        {
            scores[i] = OllamaManager.CosineSimilarity(
                itemEmbeddings[i],
                queryEmbedding[0]);
        }

        int[] rankings = Enumerable
            .Range(0, itemNames.Length)
            .OrderByDescending(i => scores[i])
            .ToArray();

        string output = "Clue: " + clue + "\n\n";

        for (int i = 0; i < rankings.Length; i++)
        {
            int index = rankings[i];

            output += (i + 1) + ". " +
                itemNames[index] + " - " +
                scores[index].ToString("F4") + "\n";
        }

        Debug.Log(output);
    }
}