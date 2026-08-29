using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class DisplayMenu : MenuBase
{
    [Header("Display Settings")]
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle fullScreenToggle;

    protected override void Awake()
    {
        base.Awake();
        SetupDisplaySettings();
    }

    private void SetupDisplaySettings()
    {
        if (resolutionDropdown != null)
        {
            resolutionDropdown.ClearOptions();

            var resolutions = Screen.resolutions;
            var options = new List<string>();
            int currentResolutionIndex = 0;

            for (int i = 0; i < resolutions.Length; i++)
            {
                string option = $"{resolutions[i].width} x {resolutions[i].height}";
                options.Add(option);

                if (resolutions[i].width == Screen.currentResolution.width &&
                    resolutions[i].height == Screen.currentResolution.height)
                {
                    currentResolutionIndex = i;
                }
            }

            resolutionDropdown.AddOptions(options);
            resolutionDropdown.value = currentResolutionIndex;
            resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
        }

        if (fullScreenToggle != null)
        {
            fullScreenToggle.isOn = Screen.fullScreen;
            fullScreenToggle.onValueChanged.AddListener(OnFullScreenChanged);
        }
    }

    private void OnResolutionChanged(int index)
    {
        var resolution = Screen.resolutions[index];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
    }

    private void OnFullScreenChanged(bool isFullScreen)
    {
        Screen.fullScreen = isFullScreen;
    }
}
