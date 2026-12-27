using System;
using UnityEngine;
using DeadSignal.Audio;
using DeadSignal.Core;

namespace DeadSignal.Gameplay
{
    /// <summary>
    /// Readable lore note sheet that opens the diegetic Note Reader overlay in GameHUD.
    /// </summary>
    public class LoreNotePickup : MonoBehaviour, IInteractable
    {
        public static event Action<string, string> OnLoreNoteOpened;

        [SerializeField, Tooltip("Title shown at the top of the note reader panel.")]
        private string noteTitle = "Relay Log";

        [SerializeField, TextArea(3, 6), Tooltip("Short body text displayed when reading the note.")]
        private string noteBody = "";

        [SerializeField, Tooltip("Optional voiced audio log clip played via AudioManager when opened.")]
        private AudioClip voiceLogClip;

        public string NoteTitle => noteTitle;
        public string NoteBody => noteBody;
        public AudioClip VoiceLogClip => voiceLogClip;

        public string GetPrompt()
        {
            return $"[E] Read Note: {noteTitle}";
        }

        public void Interact(GameObject interactor)
        {
            if (GameStateManager.Instance != null && GameStateManager.Instance.IsPlaying)
            {
                AudioManager.Instance?.PlayFlashlightClick(0.35f);
                if (voiceLogClip != null)
                {
                    AudioManager.Instance?.PlayVoiceLog(voiceLogClip);
                }
                RunStatsTracker.Instance?.RecordNoteRead();
                GameStateManager.Instance.SetReadingNote(true);
                OnLoreNoteOpened?.Invoke(noteTitle, noteBody);
            }
        }
    }
}
