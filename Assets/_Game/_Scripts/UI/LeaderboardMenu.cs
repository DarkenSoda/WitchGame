using UnityEngine;

public class LeaderboardMenu : MenuBase
{

    private async void OnEnable()
    {
        if (LeaderboardUIController.Instance != null)
        {
            LeaderboardUIController.Instance.Show();
        }
    }
}

