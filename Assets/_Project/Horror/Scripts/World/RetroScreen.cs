using FantaLandia.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FantaLandia.Horror.World
{
    /// <summary>
    /// Look retro stile PS1: la camera disegna su un'immagine a bassa risoluzione che viene ingrandita
    /// a pixel netti. F2 attiva/disattiva l'effetto.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class RetroScreen : MonoBehaviour
    {
        [Tooltip("Altezza in pixel dell'immagine (240 = PS1)")]
        public int verticalResolution = 300;
        [Tooltip("Acceso di serie; si toglie dalle impostazioni del taccuino (o con F2)")]
        public bool retroEnabled = true;

        Camera cam;
        RenderTexture rt;
        Camera clearCam;
        RawImage screen; // l'immagine piccola, ingrandita su una tela sotto a tutta l'interfaccia (taccuino compreso)

        void Awake()
        {
            cam = GetComponent<Camera>();
            // una camera vuota che pulisce lo schermo (la camera vera disegna nell'immagine piccola)
            var go = new GameObject("Pulizia schermo");
            go.transform.SetParent(transform, false);
            clearCam = go.AddComponent<Camera>();
            clearCam.cullingMask = 0;
            clearCam.clearFlags = CameraClearFlags.SolidColor;
            clearCam.backgroundColor = Color.black;
            clearCam.depth = cam.depth - 10;

            var canvasGo = new GameObject("Schermo retro", typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -1000;
            var img = new GameObject("Immagine", typeof(RectTransform), typeof(RawImage));
            img.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)img.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            screen = img.GetComponent<RawImage>();
            screen.raycastTarget = false;
            screen.enabled = false;
        }

        void Update()
        {
            if (GameInput.RetroToggle) { FantaLandia.Horror.UI.GameSettings.Retro = !FantaLandia.Horror.UI.GameSettings.Retro; FantaLandia.Horror.UI.GameSettings.Save(); }
            FantaLandia.Horror.UI.GameSettings.Load();
            // il taccuino sta su una tela sopra all'immagine retro: si legge bene anche con l'effetto acceso
            retroEnabled = FantaLandia.Horror.UI.GameSettings.Retro;

            if (!retroEnabled)
            {
                cam.targetTexture = null;
                if (screen != null) screen.enabled = false;
                return;
            }
            int h = Mathf.Max(120, verticalResolution);
            int w = Mathf.Max(160, Mathf.RoundToInt(h * Screen.width / (float)Mathf.Max(1, Screen.height)));
            if (rt == null || rt.width != w || rt.height != h)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = new RenderTexture(w, h, 24) { filterMode = FilterMode.Point, name = "Retro" };
            }
            cam.targetTexture = rt;
            if (screen != null) { screen.texture = rt; screen.enabled = true; }
        }

        void OnDisable()
        {
            if (cam != null) cam.targetTexture = null;
            if (screen != null) screen.enabled = false;
        }
    }
}
