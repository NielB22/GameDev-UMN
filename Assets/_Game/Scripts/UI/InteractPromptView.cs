using CyberWatch.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CyberWatch.UI
{
    /// <summary>
    /// HUD interaksi: titik crosshair di tengah layar, prompt "[E] ..." saat menatap objek yang bisa
    /// dipakai, dan pesan singkat setelah dipakai.
    ///
    /// UI dibangun otomatis saat Play (Canvas sendiri), jadi prefab UI_HUD tidak perlu diubah.
    /// Hanya tampil saat mode Jalan.
    /// </summary>
    public class InteractPromptView : MonoBehaviour
    {
        [Header("Referensi (dicari otomatis kalau kosong)")]
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private PlayerModeController modes;
        [Tooltip("Font TMP. Kosong = font bawaan TMP.")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private int sortingOrder = 5;

        [Header("Crosshair")]
        [SerializeField, Min(2f)] private float dotSize = 6f;
        [SerializeField, Range(0f, 1f)] private float dotIdleAlpha = 0.35f;

        [Header("Prompt")]
        [SerializeField] private Vector2 promptOffset = new Vector2(0f, -110f);
        [SerializeField, Min(10f)] private float promptFontSize = 34f;
        [SerializeField] private Color promptColor = new Color(0.93f, 0.95f, 0.97f);

        [Header("Pesan")]
        [SerializeField] private Vector2 messageOffset = new Vector2(0f, 190f);
        [SerializeField, Min(10f)] private float messageFontSize = 30f;
        [SerializeField] private Color messageColor = new Color(0.85f, 0.88f, 0.92f);

        private Canvas canvas;
        private Image dot;
        private TMP_Text promptText;
        private TMP_Text messageText;
        private CanvasGroup messageGroup;
        private float messageUntil;

        private void Awake()
        {
            if (interactor == null) interactor = FindAnyObjectByType<PlayerInteractor>();
            if (modes == null) modes = FindAnyObjectByType<PlayerModeController>();
            BuildUi();
        }

        private void OnEnable()
        {
            if (interactor == null)
                return;
            interactor.MessageRequested += OnMessage;
        }

        private void OnDisable()
        {
            if (interactor != null)
                interactor.MessageRequested -= OnMessage;
        }

        private void OnMessage(string text, float seconds)
        {
            if (messageText == null)
                return;
            messageText.text = text;
            messageUntil = Time.time + seconds;
        }

        private void Update()
        {
            if (canvas == null)
                return;

            bool walking = modes == null || modes.Mode == PlayerMode.Walk;
            if (canvas.enabled != walking)
                canvas.enabled = walking;
            if (!walking)
                return;

            IInteractable target = interactor != null ? interactor.Target : null;

            // Crosshair: lebih terang dan sedikit membesar saat ada objek yang bisa dipakai.
            float size = target != null ? dotSize * 1.7f : dotSize;
            dot.rectTransform.sizeDelta = new Vector2(size, size);
            Color c = dot.color;
            c.a = target != null ? 0.95f : dotIdleAlpha;
            dot.color = c;

            string prompt = target != null ? target.Prompt : string.Empty;
            if (promptText.text != prompt)
                promptText.text = prompt;

            // Pesan: muncul cepat, memudar pelan.
            float goal = Time.time < messageUntil ? 1f : 0f;
            float speed = goal > messageGroup.alpha ? 6f : 1.6f;
            messageGroup.alpha = Mathf.MoveTowards(messageGroup.alpha, goal, Time.unscaledDeltaTime * speed);
        }

        // ---------- membangun UI ----------

        private void BuildUi()
        {
            var canvasGo = new GameObject("InteractCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // crosshair
            var dotGo = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(canvasGo.transform, false);
            dot = dotGo.GetComponent<Image>();
            dot.color = new Color(1f, 1f, 1f, dotIdleAlpha);
            dot.raycastTarget = false;
            RectTransform dotRt = dot.rectTransform;
            dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.anchoredPosition = Vector2.zero;
            dotRt.sizeDelta = new Vector2(dotSize, dotSize);

            // prompt
            promptText = NewText("Prompt", canvasGo.transform, promptFontSize, promptColor);
            RectTransform promptRt = promptText.rectTransform;
            promptRt.anchorMin = promptRt.anchorMax = new Vector2(0.5f, 0.5f);
            promptRt.anchoredPosition = promptOffset;
            promptRt.sizeDelta = new Vector2(1000f, 60f);

            // pesan
            messageText = NewText("Message", canvasGo.transform, messageFontSize, messageColor);
            messageGroup = messageText.gameObject.AddComponent<CanvasGroup>();
            messageGroup.alpha = 0f;
            messageGroup.blocksRaycasts = false;
            messageGroup.interactable = false;
            RectTransform messageRt = messageText.rectTransform;
            messageRt.anchorMin = messageRt.anchorMax = new Vector2(0.5f, 0f);
            messageRt.anchoredPosition = messageOffset;
            messageRt.sizeDelta = new Vector2(1300f, 120f);
        }

        private TMP_Text NewText(string name, Transform parent, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
            if (font != null)
                t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            t.text = string.Empty;
            return t;
        }
    }
}
