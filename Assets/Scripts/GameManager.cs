using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    [Header("AI References")]
    [SerializeField] private ItemRetrieval itemRetrieval;
    [SerializeField] private LostAndFoundDatabase database;

    [Header("Header UI")]
    [SerializeField] private TMP_Text customerNumberText;
    [SerializeField] private TMP_Text scoreText;

    [Header("Customer UI")]
    [SerializeField] private TMP_Text customerNameText;
    [SerializeField] private TMP_Text firstClueText;
    [SerializeField] private TMP_Text secondClueText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button requestClueButton;

    [Header("Shelf UI")]
    [SerializeField] private ItemButton itemButtonPrefab;
    [SerializeField] private Transform itemList;

    [Header("Inspection UI")]
    [SerializeField] private TMP_Text selectedItemNameText;
    [SerializeField] private TMP_Text selectedItemDescriptionText;
    [SerializeField] private Button returnItemButton;

    [Header("Results UI")]
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text rankingComparisonText;
    [SerializeField] private Button nextCustomerButton;

    [Header("End Game UI")]
    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private TMP_Text finalScoreText;
    [SerializeField] private Button restartButton;

    [Header("Score Settings")]
    [SerializeField] private int pointsWithoutClue = 100;
    [SerializeField] private int pointsWithClue = 75;

    private int customerIndex;
    private int score;
    private int correctReturns;
    private int cluesRequested;

    private bool secondClueUsed;
    private bool isBusy;
    private bool customerCompleted;

    private CustomerData currentCustomer;
    private ItemRanking selectedItem;

    private List<ItemRanking> firstRankings;
    private List<ItemRanking> currentRankings;

    private void Start()
    {
        // Register button events.
        requestClueButton.onClick.AddListener(RequestSecondClue);
        returnItemButton.onClick.AddListener(ReturnItem);
        nextCustomerButton.onClick.AddListener(NextCustomer);
        restartButton.onClick.AddListener(RestartGame);

        RestartGame();
    }

    private IEnumerator InitializeGame()
    {
        isBusy = true;
        UpdateButtons();

        statusText.text = "Generating item embeddings...";

        yield return itemRetrieval.InitializeItems();

        if (!itemRetrieval.IsInitialized)
        {
            statusText.text =
                "Failed to connect to Ollama.";

            isBusy = false;
            UpdateButtons();
            yield break;
        }

        yield return LoadCustomer();
    }

    private IEnumerator LoadCustomer()
    {
        isBusy = true;
        customerCompleted = false;
        secondClueUsed = false;

        firstRankings = null;
        currentRankings = null;

        resultsPanel.SetActive(false);

        ClearShelf();
        ClearSelection();
        UpdateButtons();

        if (customerIndex >= database.customers.Length)
        {
            EndGame();
            yield break;
        }

        currentCustomer = database.customers[customerIndex];

        customerNameText.text =
            currentCustomer.customerName;

        firstClueText.text =
            currentCustomer.firstClue;

        secondClueText.text =
            "No additional clue requested.";

        statusText.text = "Finding matching items...";

        UpdateHeader();

        List<ItemRanking> rankings = null;

        yield return itemRetrieval.RankItems(
            currentCustomer.firstClue,
            result => rankings = result
        );

        if (rankings == null)
        {
            statusText.text = "Failed to rank items.";
            isBusy = false;
            UpdateButtons();
            yield break;
        }

        // Preserve the original rankings for comparison.
        firstRankings = new List<ItemRanking>(rankings);
        currentRankings = rankings;

        DisplayRankings(currentRankings);

        statusText.text = "Select an item to investigate.";

        isBusy = false;
        UpdateButtons();
    }

    private void DisplayRankings(List<ItemRanking> rankings)
    {
        ClearShelf();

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

    private void ClearShelf()
    {
        foreach (Transform child in itemList)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    private void SelectItem(ItemRanking ranking)
    {
        if (isBusy || customerCompleted)
            return;

        selectedItem = ranking;

        selectedItemNameText.text =
            ranking.item.itemName;

        selectedItemDescriptionText.text =
            ranking.item.description;

        UpdateButtons();
    }

    private void ClearSelection()
    {
        selectedItem = null;

        selectedItemNameText.text =
            "No item selected";

        selectedItemDescriptionText.text =
            "Select an item to inspect it.";
    }

    public void RequestSecondClue()
    {
        if (isBusy || secondClueUsed ||
            customerCompleted || firstRankings == null)
        {
            return;
        }

        StartCoroutine(ProcessSecondClue());
    }

    private IEnumerator ProcessSecondClue()
    {
        isBusy = true;
        UpdateButtons();

        statusText.text = "Recalculating rankings...";

        string combinedClues =
            currentCustomer.firstClue + " " +
            currentCustomer.secondClue;

        List<ItemRanking> updatedRankings = null;

        yield return itemRetrieval.RankItems(
            combinedClues,
            result => updatedRankings = result
        );

        if (updatedRankings == null)
        {
            statusText.text =
                "Ranking failed. Please try again.";

            isBusy = false;
            UpdateButtons();
            yield break;
        }

        secondClueUsed = true;
        cluesRequested++;

        secondClueText.text =
            currentCustomer.secondClue;

        currentRankings = updatedRankings;

        ClearSelection();
        DisplayRankings(currentRankings);

        statusText.text =
            "Rankings updated using both clues.";

        isBusy = false;
        UpdateButtons();
    }

    public void ReturnItem()
    {
        if (isBusy || customerCompleted ||
            selectedItem == null)
        {
            return;
        }

        customerCompleted = true;

        bool isCorrect =
            selectedItem.item.itemID ==
            currentCustomer.correctItemID;

        int earnedPoints = 0;

        if (isCorrect)
        {
            correctReturns++;

            earnedPoints = secondClueUsed
                ? pointsWithClue
                : pointsWithoutClue;

            score += earnedPoints;

            feedbackText.text =
                "Correct item returned!\n" +
                currentCustomer.customerName +
                " received their " +
                selectedItem.item.itemName +
                ".\n+" + earnedPoints + " Points";
        }
        else
        {
            string correctItemName = GetCorrectItemName();

            feedbackText.text =
                "Incorrect item returned!\n" +
                "You returned: " +
                selectedItem.item.itemName +
                "\nCorrect item: " +
                correctItemName +
                "\n+0 Points";
        }

        rankingComparisonText.text =
            GenerateRankingComparison();

        statusText.text = "Customer completed.";

        UpdateHeader();
        UpdateButtons();

        resultsPanel.SetActive(true);
    }

    private string GetCorrectItemName()
    {
        foreach (ItemData item in database.items)
        {
            if (item.itemID == currentCustomer.correctItemID)
                return item.itemName;
        }

        return "Unknown Item";
    }

    private string GenerateRankingComparison()
    {
        StringBuilder output = new StringBuilder();

        if (!secondClueUsed)
        {
            output.AppendLine(
                "No additional clue requested.");

            output.AppendLine("Original rankings:\n");

            for (int i = 0; i < firstRankings.Count; i++)
            {
                ItemRanking ranking = firstRankings[i];

                output.AppendLine(
                    "#" + (i + 1) + " " +
                    ranking.item.itemName + ": " +
                    ranking.similarity.ToString("F4")
                );
            }

            return output.ToString();
        }

        output.AppendLine(
            "First clue -> Combined clues\n");

        for (int i = 0; i < currentRankings.Count; i++)
        {
            ItemRanking updated = currentRankings[i];

            int previousIndex = firstRankings.FindIndex(
                ranking => ranking.item.itemID ==
                updated.item.itemID
            );

            if (previousIndex == -1)
                continue;

            ItemRanking previous =
                firstRankings[previousIndex];

            float difference =
                updated.similarity - previous.similarity;

            string differenceText =
                difference.ToString("+0.0000;-0.0000;0.0000");

            output.AppendLine(
                updated.item.itemName +
                ": #" + (previousIndex + 1) +
                " -> #" + (i + 1) +
                " | " + previous.similarity.ToString("F4") +
                " -> " + updated.similarity.ToString("F4") +
                " (" + differenceText + ")"
            );
        }

        return output.ToString();
    }

    public void NextCustomer()
    {
        if (isBusy || !customerCompleted ||
            !resultsPanel.activeSelf)
        {
            return;
        }

        resultsPanel.SetActive(false);

        customerIndex++;

        if (customerIndex >= database.customers.Length)
        {
            EndGame();
        }
        else
        {
            StartCoroutine(LoadCustomer());
        }
    }

    private void EndGame()
    {
        customerCompleted = true;
        isBusy = false;

        resultsPanel.SetActive(false);

        int maximumScore =
            database.customers.Length * pointsWithoutClue;

        finalScoreText.text =
            "Final Score: " + score +
            " / " + maximumScore +
            "\n\nCorrect Returns: " + correctReturns +
            " / " + database.customers.Length +
            "\nAdditional Clues Requested: " +
            cluesRequested;

        statusText.text = "Shift complete!";

        UpdateButtons();

        endGamePanel.SetActive(true);
    }

    public void RestartGame()
    {
        if (isBusy)
            return;

        customerIndex = 0;
        score = 0;
        correctReturns = 0;
        cluesRequested = 0;

        secondClueUsed = false;
        customerCompleted = false;

        currentCustomer = null;
        firstRankings = null;
        currentRankings = null;

        resultsPanel.SetActive(false);
        endGamePanel.SetActive(false);

        ClearShelf();
        ClearSelection();
        UpdateHeader();

        StartCoroutine(InitializeGame());
    }

    private void UpdateHeader()
    {
        customerNumberText.text =
            "Customer: " + (customerIndex + 1) +
            "/" + database.customers.Length;

        scoreText.text = "Score: " + score;
    }

    private void UpdateButtons()
    {
        bool canInteract =
            !isBusy &&
            !customerCompleted &&
            currentRankings != null;

        requestClueButton.interactable =
            canInteract && !secondClueUsed;

        returnItemButton.interactable =
            canInteract && selectedItem != null;
    }

    private void OnDestroy()
    {
        requestClueButton.onClick.RemoveListener(RequestSecondClue);
        returnItemButton.onClick.RemoveListener(ReturnItem);
        nextCustomerButton.onClick.RemoveListener(NextCustomer);
        restartButton.onClick.RemoveListener(RestartGame);
    }
}