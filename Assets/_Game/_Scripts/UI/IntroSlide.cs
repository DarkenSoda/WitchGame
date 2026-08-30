using System;
using UnityEngine;

namespace UI
{
    [Serializable]
    public class IntroSlide
    {
        [Header("Slide Content")]
        [SerializeField] private Sprite image;
        [SerializeField] private AudioClip voiceLine;
        [SerializeField] [TextArea(2, 4)] private string subtitle;

        [Header("Timing")]
        [SerializeField] private float displayDuration = 3.5f;
        [SerializeField] private bool matchVoiceLineDuration = true;

        public Sprite Image => image;
        public AudioClip VoiceLine => voiceLine;
        public string Subtitle => subtitle;
        public float DisplayDuration => displayDuration;
        public bool MatchVoiceLineDuration => matchVoiceLineDuration;
    }
}
