using System;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Was Spielende im Menü „Einstellungen“ selbst einstellen können. Gilt nur für die laufende Sitzung und wird
    /// nicht gespeichert (Titelbildschirm: „Es werden keine Daten gespeichert“).
    /// </summary>
    public static class Settings
    {
        /// <summary>Stufen des Lautstärkereglers (10 % je Stufe).</summary>
        public const int VolumeSteps = 10;

        private static float _volume = 1f;
        private static bool _highQuality = true;
        private static bool _techButtons = true;

        /// <summary>Nach jeder Änderung – wer davon abhängt (Knöpfe „Blick unter die Haube“), richtet sich danach.</summary>
        public static event Action Changed;

        /// <summary>Lautstärke von 0 bis 1.</summary>
        public static float Volume
        {
            get => _volume;
            set { _volume = Mathf.Clamp01(value); AudioListener.volume = _volume; Changed?.Invoke(); }
        }

        public static bool HighQuality
        {
            get => _highQuality;
            set { _highQuality = value; RenderQuality.Reapply(); Changed?.Invoke(); }
        }

        public static bool TechButtons
        {
            get => _techButtons;
            set { _techButtons = value; Changed?.Invoke(); }
        }

        public static bool Muted
        {
            get => Sfx.Muted;
            set { Sfx.SetMuted(value); Changed?.Invoke(); }
        }

        /// <summary>Im Editor wirkungslos, darum dort nicht angeboten.</summary>
        public static bool FullscreenAvailable => !Application.isEditor;

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set { Screen.fullScreen = value; Changed?.Invoke(); }
        }
    }
}
