using System;
using UnityEngine;

namespace FantaLandia.Horror.UI
{
    /// <summary>
    /// Le impostazioni del giocatore (volumi, mouse, luminosità, qualità, sottotitoli) e l'ultimo punto di salvataggio
    /// della storia. Si salvano da sole (PlayerPrefs) e avvisano chi le usa quando cambiano.
    /// </summary>
    public static class GameSettings
    {
        public static float Master = 1f, Voices = 1f, Music = 1f, Effects = 1f;
        public static float Sensitivity = 1f;      // moltiplica la sensibilità del mouse (0.3 .. 2)
        public static int Brightness;              // -5 .. +5
        public static int Quality = 2;             // 0 bassa, 1 media, 2 alta, 3 ultra
        public static bool Subtitles = true;
        public static bool SpokenVoices = true;    // voci parlate vere; spente = borbottio
        public static int TextSize = 1;            // 0 piccolo, 1 medio, 2 grande
        public static string Language = "en";      // "en" inglese (predefinita), "it" italiano
        public static bool Retro = true;           // look retrò a pixel grossi (attivo di serie)
        // menu principale (capitolo 1 in poi)
        public static float Ambient = 1f;          // uccelli, vento, suoni di fuori
        public static bool BackgroundAudio;        // il suono continua quando la finestra non è attiva
        public static int ResW, ResH;              // 0 = quella dello schermo
        public static int ScreenMode = 2;          // 0 finestra, 1 senza bordi, 2 schermo intero
        public static bool VSync = true;
        public static int FpsLimit = 1;            // 0 = 30, 1 = 60, 2 = 120, 3 = senza limite
        public static int Shadows = 1;             // 0 basse, 1 medie, 2 alte
        public static int Grass = 1;               // 0 poca, 1 media, 2 tanta
        public static int Clouds = 2;              // 0 spente, 1 leggere, 2 piene
        public static int Fov = 75;                // gradi verticali della camera (60..100)
        public static bool MotionBlur;
        public static bool HeadBob = true;         // la camera che ondeggia
        public static bool InvertMouse, InvertStick;
        public static float StickSensitivity = 1f; // 0.3 .. 2
        public static float DeadZone = 0.15f;      // 0.05 .. 0.5
        public static bool Vibration = true;

        public static event Action Changed;

        public static float TextScale => TextSize == 0 ? 0.85f : TextSize == 2 ? 1.25f : 1f;

        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Master = PlayerPrefs.GetFloat("fl_master", 1f);
            Voices = PlayerPrefs.GetFloat("fl_voices", 1f);
            Music = PlayerPrefs.GetFloat("fl_music", 1f);
            Effects = PlayerPrefs.GetFloat("fl_effects", 1f);
            Sensitivity = PlayerPrefs.GetFloat("fl_sens", 1f);
            Brightness = PlayerPrefs.GetInt("fl_bright", 0);
            Quality = PlayerPrefs.GetInt("fl_quality", 2);
            Subtitles = PlayerPrefs.GetInt("fl_subs", 1) == 1;
            SpokenVoices = PlayerPrefs.GetInt("fl_spoken", 1) == 1;
            TextSize = PlayerPrefs.GetInt("fl_text", 1);
            Language = PlayerPrefs.GetString("fl_lang", Application.systemLanguage == SystemLanguage.Italian ? "it" : "en");   // la prima volta: la lingua del computer
            Retro = PlayerPrefs.GetInt("fl_retro", 1) == 1;
            Ambient = PlayerPrefs.GetFloat("fl_ambient", 1f);
            BackgroundAudio = PlayerPrefs.GetInt("fl_bgaudio", 0) == 1;
            ResW = PlayerPrefs.GetInt("fl_resw", 0);
            ResH = PlayerPrefs.GetInt("fl_resh", 0);
            ScreenMode = PlayerPrefs.GetInt("fl_screen", 2);
            VSync = PlayerPrefs.GetInt("fl_vsync", 1) == 1;
            FpsLimit = PlayerPrefs.GetInt("fl_fps", 1);
            Shadows = PlayerPrefs.GetInt("fl_shadows", 1);
            Grass = PlayerPrefs.GetInt("fl_grass", 1);
            Clouds = PlayerPrefs.GetInt("fl_clouds", 2);
            Fov = PlayerPrefs.GetInt("fl_fov", 75);
            MotionBlur = PlayerPrefs.GetInt("fl_mblur", 0) == 1;
            HeadBob = PlayerPrefs.GetInt("fl_bob", 1) == 1;
            InvertMouse = PlayerPrefs.GetInt("fl_invm", 0) == 1;
            InvertStick = PlayerPrefs.GetInt("fl_invp", 0) == 1;
            StickSensitivity = PlayerPrefs.GetFloat("fl_sticksens", 1f);
            DeadZone = PlayerPrefs.GetFloat("fl_deadzone", 0.15f);
            Vibration = PlayerPrefs.GetInt("fl_vib", 1) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("fl_master", Master);
            PlayerPrefs.SetFloat("fl_voices", Voices);
            PlayerPrefs.SetFloat("fl_music", Music);
            PlayerPrefs.SetFloat("fl_effects", Effects);
            PlayerPrefs.SetFloat("fl_sens", Sensitivity);
            PlayerPrefs.SetInt("fl_bright", Brightness);
            PlayerPrefs.SetInt("fl_quality", Quality);
            PlayerPrefs.SetInt("fl_subs", Subtitles ? 1 : 0);
            PlayerPrefs.SetInt("fl_spoken", SpokenVoices ? 1 : 0);
            PlayerPrefs.SetInt("fl_text", TextSize);
            PlayerPrefs.SetString("fl_lang", Language);
            PlayerPrefs.SetInt("fl_retro", Retro ? 1 : 0);
            PlayerPrefs.SetFloat("fl_ambient", Ambient);
            PlayerPrefs.SetInt("fl_bgaudio", BackgroundAudio ? 1 : 0);
            PlayerPrefs.SetInt("fl_resw", ResW);
            PlayerPrefs.SetInt("fl_resh", ResH);
            PlayerPrefs.SetInt("fl_screen", ScreenMode);
            PlayerPrefs.SetInt("fl_vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("fl_fps", FpsLimit);
            PlayerPrefs.SetInt("fl_shadows", Shadows);
            PlayerPrefs.SetInt("fl_grass", Grass);
            PlayerPrefs.SetInt("fl_clouds", Clouds);
            PlayerPrefs.SetInt("fl_fov", Fov);
            PlayerPrefs.SetInt("fl_mblur", MotionBlur ? 1 : 0);
            PlayerPrefs.SetInt("fl_bob", HeadBob ? 1 : 0);
            PlayerPrefs.SetInt("fl_invm", InvertMouse ? 1 : 0);
            PlayerPrefs.SetInt("fl_invp", InvertStick ? 1 : 0);
            PlayerPrefs.SetFloat("fl_sticksens", StickSensitivity);
            PlayerPrefs.SetFloat("fl_deadzone", DeadZone);
            PlayerPrefs.SetInt("fl_vib", Vibration ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>L'ultimo punto della storia raggiunto (0 = inizio).</summary>
        public static int Checkpoint
        {
            get => PlayerPrefs.GetInt("fl_checkpoint", 0);
            set { PlayerPrefs.SetInt("fl_checkpoint", value); PlayerPrefs.Save(); }
        }
    }
}
