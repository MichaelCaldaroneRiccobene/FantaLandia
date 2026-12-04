using System.IO;
using FantaLandia.Characters;
using FantaLandia.Characters.Body;
using FantaLandia.Horror.Dialogue;
using FantaLandia.Horror.Story;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace FantaLandia.Messa
{
    /// <summary>
    /// La copertina del gioco: la foto di famiglia davanti alla casa. In Play mette in posa i personaggi (la mamma e il
    /// papà con una mano sulla spalla del figliolo, l'altra mano del papà dietro la schiena; il figliolo a braccia conserte
    /// con la testa china), disegna i sorrisi (quello della mamma sincero, quello del papà troppo largo, coi denti),
    /// mette il titolo nel cielo e l'aria da foto stampata (colori sbiaditi, grana, bordi scuri). Dopo qualche secondo
    /// scatta: salva il PNG col bordo chiaro della foto ed esce dal Play.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CoverShot : MonoBehaviour
    {
        public Camera cam;
        public CharacterMotor mom, dad, kid;
        public Transform dog;

        [Header("La foto")]
        public int width = 1600, height = 2000;
        [Tooltip("Il bordo chiaro della foto stampata (pixel)")]
        public int border = 80;
        public Color paper = new Color(0.945f, 0.925f, 0.878f);
        [Tooltip("Dopo quanti secondi di Play scatta")]
        public float shootAfter = 3f;
        [Tooltip("Dove salva il PNG (rispetto alla cartella del progetto)")]
        public string outputPath = "Copertina/copertina.png";
        public bool stopPlayAfter = true;

        [Header("L'icona (il ghigno del papà)")]
        public bool makeIcon = true;
        [Tooltip("Dove salva le icone (rispetto alla cartella del progetto): icona_1024.png, icona_512.png ... icona_16.png")]
        public string iconFolder = "Copertina/icona";
        [Tooltip("Quanto è lontana la camera dalla faccia del papà (m): meno = faccia più grande")]
        public float iconDistance = 1.05f;
        [Tooltip("Apertura della camera dell'icona (gradi)")]
        public float iconFov = 20f;
        [Tooltip("Quanto in basso (m) rispetto agli occhi sta il centro dell'icona: verso la bocca")]
        public float iconDown = 0.07f;
        [Tooltip("Il bordo chiaro della foto, in frazione del lato")]
        [Range(0f, 0.15f)] public float iconBorder = 0.045f;
        public static readonly int[] IconSizes = { 1024, 512, 256, 128, 64, 48, 32, 16 };
        /// <summary>Dove l'editor trova l'icona grande per metterla nelle impostazioni del gioco.</summary>
        public const string IconAsset = "Assets/_Project/Messa/Generated/Icona del gioco.png";

        [Header("Il titolo")]
        public string title = "FAMILY TIME";
        public string[] letterColors = { "#f07a3a", "#f3c23a", "#e85a6a", "#5aa8d8", "#7cc45a", "#f3c23a", "", "#e85a6a", "#5aa8d8", "#f07a3a", "#7cc45a" };
        [Tooltip("Altezza delle lettere (in pixel della foto)")]
        public int titleSize = 215;
        [Tooltip("Distanza del titolo dal bordo alto (in pixel della foto)")]
        public float titleTop = 120f;

        ProceduralBodyAnimator momAnim, dadAnim, kidAnim;
        BodyRig momRig, dadRig, kidRig;
        FaceAnimator momFace, dadFace, kidFace;
        Renderer momLid, dadLid;
        Transform kidGround;
        bool shot, iconShot;
        Camera iconCam;
        float iconReadyAt = -1f;

        void Start()
        {
            Prepare(mom, out momAnim, out momRig, out momFace, out momLid);
            Prepare(dad, out dadAnim, out dadRig, out dadFace, out dadLid);
            Prepare(kid, out kidAnim, out kidRig, out kidFace, out _);
            if (kidAnim != null) kidAnim.idleStyle = 1;          // braccia conserte
            if (momAnim != null) momAnim.idleStyle = 0;
            if (dadAnim != null) dadAnim.idleStyle = 0;
            if (dadFace != null) { dadFace.blinkMin = 999f; dadFace.blinkMax = 999f; }   // gli occhi fissi, sempre aperti
            kidGround = new GameObject("Dove guarda il figliolo (per terra)").transform;
            kidGround.position = kid.transform.position + kid.transform.forward * 0.7f;

            if (momRig != null) Smile(momRig, false);
            if (dadRig != null) Smile(dadRig, true);

            if (dog != null)
            {
                foreach (var mb in dog.GetComponentsInChildren<MonoBehaviour>()) mb.enabled = false;   // Leone sta fermo in posa
                var ag = dog.GetComponent<NavMeshAgent>();
                if (ag != null) ag.enabled = false;
            }
            PhotoLook();
            Title();
        }

        void Prepare(CharacterMotor m, out ProceduralBodyAnimator anim, out BodyRig rig, out FaceAnimator face, out Renderer lid)
        {
            anim = null; rig = null; face = null; lid = null;
            if (m == null) return;
            // niente vita propria: niente sguardi a caso, niente chiacchiere
            var actor = m.GetComponent<NpcActor>(); if (actor != null) actor.enabled = false;
            var speaker = m.GetComponent<NpcSpeaker>(); if (speaker != null) speaker.enabled = false;
            anim = m.GetComponentInChildren<ProceduralBodyAnimator>();
            rig = m.GetComponentInChildren<BodyRig>();
            face = m.GetComponentInChildren<FaceAnimator>();
            var fr = m.GetComponentInChildren<FaceRig>();
            if (fr != null && fr.lidL != null) lid = fr.lidL.GetComponent<Renderer>();
            if (face != null) face.turnBody = false;
        }

        void Update()
        {
            Pose();
            if (!shot && Time.timeSinceLevelLoad > shootAfter && EyesOpen())
            {
                Capture();
                if (makeIcon) StartIcon(); else Done();
            }
            if (shot && !iconShot && iconReadyAt > 0f && Time.time > iconReadyAt && EyesOpen()) CaptureIcon();
        }

        void LateUpdate()
        {
            if (momFace != null) momFace.lookTarget = cam.transform;
            if (dadFace != null) dadFace.lookTarget = iconCam != null ? iconCam.transform : cam.transform;
            if (kidFace != null) kidFace.lookTarget = kidGround;
        }

        bool EyesOpen() => (momLid == null || !momLid.enabled) && (dadLid == null || !dadLid.enabled);

        // ------------------------------------------------------------------ la posa

        void Pose()
        {
            if (kidRig == null) return;
            HandOnShoulder(mom, momAnim, momRig);
            int dadSide = HandOnShoulder(dad, dadAnim, dadRig);
            // l'altra mano del papà dietro la schiena
            if (dadAnim != null && dadRig != null && dadSide != 0)
            {
                int other = -dadSide;
                Transform pelvis = dadRig.Joint(BodyPart.Pelvis);
                Vector3 fwd = dad.transform.forward, right = dad.transform.right;
                Vector3 wrist = pelvis.position - fwd * 0.2f + right * (other * 0.05f) + Vector3.up * 0.04f;
                dadAnim.SetExternalHandIK(other, wrist, right * other - fwd * 0.5f + Vector3.down * 0.2f, 1f);
            }
        }

        /// <summary>Appoggia sulla spalla del figliolo la mano più vicina; restituisce quale (-1 sinistra, 1 destra).</summary>
        int HandOnShoulder(CharacterMotor parent, ProceduralBodyAnimator anim, BodyRig rig)
        {
            if (parent == null || anim == null || rig == null) return 0;
            Transform kl = kidRig.Joint(BodyPart.UpperArmL), kr = kidRig.Joint(BodyPart.UpperArmR);
            Transform pl = rig.Joint(BodyPart.UpperArmL), pr = rig.Joint(BodyPart.UpperArmR);
            if (kl == null || kr == null || pl == null || pr == null) return 0;
            Vector3 p = parent.transform.position;
            Transform shoulder = (kl.position - p).sqrMagnitude < (kr.position - p).sqrMagnitude ? kl : kr;
            int side = (pl.position - shoulder.position).sqrMagnitude < (pr.position - shoulder.position).sqrMagnitude ? -1 : 1;
            Vector3 kidFwd = kid.transform.forward;
            Vector3 outward = parent.transform.position - kid.transform.position; outward.y = 0f; outward.Normalize();
            // il polso appena sopra e dietro la spalla: la mano si appoggia e le dita scendono davanti
            Vector3 wrist = shoulder.position + Vector3.up * 0.075f - kidFwd * 0.03f + outward * 0.02f;
            Vector3 fingers = (kidFwd + Vector3.down * 0.6f).normalized;
            Vector3 pole = outward * 0.6f + Vector3.down * 0.8f - parent.transform.forward * 0.25f;
            anim.SetExternalHandIK(side, wrist, pole, 1f, ProceduralBodyAnimator.PalmDown(side, fingers));
            return side;
        }

        // ------------------------------------------------------------------ i sorrisi

        /// <summary>
        /// Il sorriso disegnato sulla faccia a blocchi, attorno al labbro: la mamma con gli angoli della bocca all'insù;
        /// il papà con un sorriso troppo largo e rigido, una striscia di denti bianchi bordata di scuro.
        /// </summary>
        static void Smile(BodyRig rig, bool grin)
        {
            var fr = rig.GetComponentInChildren<FaceRig>();
            if (fr == null || fr.lowerLip == null) return;
            Transform face = fr.lowerLip.parent;
            var mf = fr.lowerLip.GetComponent<MeshFilter>();
            var lipR = fr.lowerLip.GetComponent<Renderer>();
            Bounds b = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, new Vector3(0.05f, 0.012f, 0.01f));
            Transform root = rig.transform;
            // gli assi della faccia, nello spazio del pezzo a cui è attaccato il labbro
            Vector3 fwd = face.InverseTransformDirection(root.forward).normalized;
            Vector3 up = face.InverseTransformDirection(Vector3.up).normalized;
            Vector3 right = face.InverseTransformDirection(root.right).normalized;
            float w = Mathf.Abs(Vector3.Dot(b.size, right)), h = Mathf.Max(0.006f, Mathf.Abs(Vector3.Dot(b.size, up)));
            float front = Mathf.Abs(Vector3.Dot(b.extents, fwd));
            Vector3 c = fr.lowerLip.localPosition + fr.lowerLip.localRotation * b.center;
            Quaternion rot = Quaternion.LookRotation(fwd, up);
            Material lipMat = lipR != null ? lipR.sharedMaterial : null;
            if (!grin)
            {
                for (int s = -1; s <= 1; s += 2)
                    Block(face, "Sorriso (angolo)", c + right * (s * (w * 0.5f + h * 0.4f)) + up * (h * 0.9f) + fwd * 0.001f, rot, new Vector3(h * 0.95f, h * 1.1f, front * 2f), lipMat, new Color(0.55f, 0.18f, 0.18f));
                return;
            }
            // il ghigno: la bocca larga e scura, i denti dentro
            Block(face, "Ghigno", c + up * (h * 0.7f) + fwd * (front + 0.002f), rot, new Vector3(w * 1.75f, h * 2.6f, 0.004f), null, new Color(0.32f, 0.08f, 0.07f));
            Block(face, "Denti", c + up * (h * 1.15f) + fwd * (front + 0.005f), rot, new Vector3(w * 1.6f, h * 1.25f, 0.004f), null, new Color(0.96f, 0.94f, 0.88f));
        }

        static void Block(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 size, Material like, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            var m = like != null ? new Material(like) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ la foto

        /// <summary>L'aria da foto di famiglia stampata: colori un po' sbiaditi e caldi, grana, i bordi più scuri.</summary>
        void PhotoLook()
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            var go = new GameObject("La foto sbiadita (post-processing)");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 100f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = p;
            var ca = p.Add<ColorAdjustments>(true);
            ca.saturation.Override(-24f);
            ca.contrast.Override(-10f);
            ca.postExposure.Override(0.1f);
            ca.colorFilter.Override(new Color(1f, 0.94f, 0.83f));
            var grain = p.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.5f);
            grain.response.Override(0.6f);
            var vig = p.Add<Vignette>(true);
            vig.color.Override(new Color(0.17f, 0.1f, 0.04f));
            vig.intensity.Override(0.38f);
            vig.smoothness.Override(0.65f);
            var dof = p.Add<DepthOfField>(true);
            dof.mode.Override(DepthOfFieldMode.Off);
        }

        /// <summary>
        /// Il titolo nel cielo, allegro come una sitcom anni '90: lettere colorate col bordo scuro. È un canvas davanti
        /// alla camera (nel mondo), così nella foto viene uguale qualunque sia la finestra di gioco.
        /// </summary>
        void Title()
        {
            if (string.IsNullOrEmpty(title)) return;
            const float dist = 1.5f;
            float fh = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float scale = fh / height;
            var go = new GameObject("Il titolo");
            go.transform.SetParent(cam.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, dist);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, height);

            var t = new GameObject("FAMILY TIME").AddComponent<Text>();
            t.transform.SetParent(go.transform, false);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -titleTop);
            rt.sizeDelta = new Vector2(-80f, titleSize * 1.5f);
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontStyle = FontStyle.Bold;
            t.fontSize = titleSize;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 40;
            t.resizeTextMaxSize = titleSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.supportRichText = true;
            t.color = Color.white;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < title.Length; i++)
            {
                string col = i < letterColors.Length ? letterColors[i] : "";
                if (string.IsNullOrEmpty(col) || title[i] == ' ') sb.Append(title[i]);
                else sb.Append("<color=").Append(col).Append('>').Append(title[i]).Append("</color>");
            }
            t.text = sb.ToString();
            var brown = new Color(0.35f, 0.16f, 0.08f);
            var o1 = t.gameObject.AddComponent<Outline>(); o1.effectColor = brown; o1.effectDistance = new Vector2(9f, -9f);
            var o2 = t.gameObject.AddComponent<Outline>(); o2.effectColor = brown; o2.effectDistance = new Vector2(5f, 5f);
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.15f, 0.07f, 0.03f, 0.6f); sh.effectDistance = new Vector2(10f, -14f);
        }

        static Texture2D Render(Camera c, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            var prev = c.targetTexture;
            c.targetTexture = rt;
            c.aspect = w / (float)h;
            c.Render();
            var prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var img = new Texture2D(w, h, TextureFormat.RGB24, false);
            img.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            img.Apply();
            RenderTexture.active = prevActive;
            c.targetTexture = prev;
            c.ResetAspect();
            rt.Release();
            Destroy(rt);
            return img;
        }

        void Done()
        {
#if UNITY_EDITOR
            if (stopPlayAfter) UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void Capture()
        {
            shot = true;
            var img = Render(cam, width, height);

            // la foto stampata: il bordo chiaro tutto intorno
            int W = width + border * 2, H = height + border * 2;
            var photo = new Texture2D(W, H, TextureFormat.RGB24, false);
            var fill = new Color32[W * H];
            Color32 pc = paper;
            for (int i = 0; i < fill.Length; i++) fill[i] = pc;
            photo.SetPixels32(fill);
            photo.SetPixels(border, border, width, height, img.GetPixels());
            photo.Apply();

            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", outputPath));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, photo.EncodeToPNG());
            Debug.Log("[Copertina] Salvata: " + path);
        }

        // ------------------------------------------------------------------ l'icona

        /// <summary>
        /// La seconda camera, davanti alla faccia del papà (dritta, all'altezza della bocca). Il papà gira gli occhi e la
        /// testa verso di lei; quando ci è arrivato, si scatta.
        /// </summary>
        void StartIcon()
        {
            Transform head = dadRig != null ? dadRig.Joint(BodyPart.Head) : null;
            if (head == null) { Done(); return; }
            var go = new GameObject("Camera dell'icona");
            iconCam = go.AddComponent<Camera>();
            iconCam.CopyFrom(cam);
            iconCam.fieldOfView = iconFov;
            iconCam.nearClipPlane = 0.05f;
            iconCam.enabled = false;                                 // rende solo quando scattiamo
            var data = iconCam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = true;
            Vector3 eyes = dadFace != null ? dadFace.EyePoint : head.position + Vector3.up * 0.12f;
            Vector3 aim = eyes + Vector3.down * iconDown;
            Vector3 fwd = dad.transform.forward; fwd.y = 0f; fwd.Normalize();
            go.transform.position = aim + fwd * iconDistance;
            go.transform.rotation = Quaternion.LookRotation(aim - go.transform.position, Vector3.up);
            iconReadyAt = Time.time + 1.6f;                         // il tempo di girare gli occhi e la testa
        }

        void CaptureIcon()
        {
            iconShot = true;
            const int S = 1024;
            int b = Mathf.RoundToInt(S * iconBorder), inner = S - b * 2;
            var img = Render(iconCam, inner, inner);
            var icon = new Texture2D(S, S, TextureFormat.RGB24, false);
            var fill = new Color32[S * S];
            Color32 pc = paper;
            for (int i = 0; i < fill.Length; i++) fill[i] = pc;
            icon.SetPixels32(fill);
            icon.SetPixels(b, b, inner, inner, img.GetPixels());
            icon.Apply();

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", iconFolder));
            Directory.CreateDirectory(folder);
            // le misure più piccole: dimezzando (media di 2x2), così restano nitide; 48 viene dal 64
            var cur = icon;
            var bySize = new System.Collections.Generic.Dictionary<int, Texture2D> { [S] = icon };
            while (cur.width > 16) { cur = Half(cur); bySize[cur.width] = cur; }
            bySize[48] = Resize(bySize[64], 48);
            foreach (int size in IconSizes)
                if (bySize.TryGetValue(size, out var t)) File.WriteAllBytes(Path.Combine(folder, $"icona_{size}.png"), t.EncodeToPNG());
#if UNITY_EDITOR
            // l'icona grande anche dentro Assets: l'editor la mette nelle impostazioni del gioco quando esce dal Play
            string asset = Path.GetFullPath(Path.Combine(Application.dataPath, "..", IconAsset));
            Directory.CreateDirectory(Path.GetDirectoryName(asset));
            File.WriteAllBytes(asset, icon.EncodeToPNG());
#endif
            Debug.Log("[Copertina] Icona salvata in " + folder);
            Done();
        }

        static Texture2D Half(Texture2D src)
        {
            int w = src.width / 2, h = src.height / 2;
            var s = src.GetPixels();
            var d = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = (y * 2) * src.width + x * 2;
                    d[y * w + x] = (s[i] + s[i + 1] + s[i + src.width] + s[i + src.width + 1]) * 0.25f;
                }
            var t = new Texture2D(w, h, TextureFormat.RGB24, false);
            t.SetPixels(d);
            t.Apply();
            return t;
        }

        static Texture2D Resize(Texture2D src, int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGB24, false);
            var d = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    d[y * size + x] = src.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
            t.SetPixels(d);
            t.Apply();
            return t;
        }
    }
}
