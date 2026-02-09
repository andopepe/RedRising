using System.Collections.Generic;
using UnityEngine;
using Alchemy.Inspector;

[ExecuteAlways]
public class ScoreTester : MonoBehaviour
{
    [Title("Card to score")]
    public CardDefinition cardUnderTest;

    [Title("Card synergy summaries")]
    [ReadOnly]
    [ListViewSettings(ShowFoldoutHeader = false)]
    [SerializeField]
    private List<string> synergySummaries = new();

    [Title("Zones (drag cards here)")]
    public List<CardDefinition> hand = new();
    public List<CardDefinition> mars = new();
    public List<CardDefinition> luna = new();
    public List<CardDefinition> jupiter = new();
    public List<CardDefinition> institute = new();
    public List<CardDefinition> banished = new();

    [Title("Players (Player 0 is you by default)")]
    [Min(0)]
    public int currentPlayerIndex = 0;

    public List<CardScoringEngine.PlayerState> players = new()
    {
        new CardScoringEngine.PlayerState()
    };

    [Title("Options")]
    public bool includeCoreValue = true;

    

    void OnValidate()
    {
        if (players == null) players = new List<CardScoringEngine.PlayerState>();
        if (players.Count == 0) players.Add(new CardScoringEngine.PlayerState());

        bool foundToken = false;
        for (int i = 0; i < players.Count; i++)
        {
            if (!players[i].hasSovereignToken) continue;

            if (!foundToken) foundToken = true;
            else players[i].hasSovereignToken = false;
        }

        currentPlayerIndex = Mathf.Clamp(currentPlayerIndex, 0, players.Count - 1);

        RefreshSynergySummaries();
    }

    private void RefreshSynergySummaries()
    {
        if (synergySummaries == null)
            synergySummaries = new List<string>();
        else
            synergySummaries.Clear();

        if (cardUnderTest == null)
        {
            synergySummaries.Add("(No card selected)");
            return;
        }

        // Core value first
        synergySummaries.Add($"Core value: {cardUnderTest.coreValue}");

        if (cardUnderTest.synergies == null || cardUnderTest.synergies.Count == 0)
        {
            synergySummaries.Add("(No synergies)");
            return;
        }

        foreach (var s in cardUnderTest.synergies)
        {
            if (s == null) continue;

            string line = string.IsNullOrWhiteSpace(s.summary)
                ? "(no summary)"
                : s.summary;

            synergySummaries.Add(line);
        }
    }


    [Button]
    [LabelText("Run test")]
    public void RunTest()
    {
        if (cardUnderTest == null)
        {
            Debug.LogWarning("ScoreTester: No cardUnderTest assigned.");
            return;
        }

        var ctx = new CardScoringEngine.ScoreContext
        {
            hand = hand,
            mars = mars,
            luna = luna,
            jupiter = jupiter,
            institute = institute,
            banished = banished,
            players = players,
            currentPlayerIndex = currentPlayerIndex
        };

        int score = CardScoringEngine.ScoreCard(cardUnderTest, ctx, includeCoreValue);
        Debug.Log($"Score for {cardUnderTest.cardName} (P{ctx.currentPlayerIndex}) = {score}");
    }
}
