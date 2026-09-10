using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class TestScoreSubmit : MonoBehaviour
{
    [SerializeField] private Button updateScoreButton;
    [SerializeField] private LeaderboardUIController leaderboardUIController;
    void Start()
    {
        updateScoreButton.onClick.AddListener(OnUpdateScoreButtonClicked);
    }

    private void OnUpdateScoreButtonClicked()
    {
        int score = UnityEngine.Random.Range(0, 100);
        leaderboardUIController.SubmitScoreAsync(score);
    }
}
