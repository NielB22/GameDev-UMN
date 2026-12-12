using System.Collections;
using CyberWatch.Audio;
using CyberWatch.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace CyberWatch.UI
{
    /// <summary>
    /// Main menu buttons: start a new shift, quit.
    /// MULAI SHIFT first swaps the buttons for the difficulty choice (NORMAL / LEMBUR TERAKHIR /
    /// KEMBALI), deliberately without any description. The choice buttons are copies of the
    /// existing ones (made at runtime), so they share the menu's style.
    /// Scene changes go through <see cref="GameManager"/>.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;

        [Header("Difficulty choice")]
        [SerializeField] private string normalLabel = "NORMAL";
        [SerializeField] private string hardLabel = "LEMBUR TERAKHIR";
        [SerializeField] private string backLabel = "KEMBALI";

        [Header("iTween UI transition")]
        [SerializeField, Min(0.05f)] private float choiceTransitionSeconds = 0.24f;
        [SerializeField, Range(0f, 30f)] private float choiceSlideDistance = 12f;

        private const string ChoiceTweenName = "MainMenuChoiceTransition";
        private Button normalButton, hardButton, backButton;
        private CanvasGroup mainChoices, difficultyChoices, animatedChoices;
        private Vector2 choiceSlideOffset;
        private bool changingChoice;
        private bool starting;

        private void Awake()
        {
            // Coming back from gameplay: make sure the cursor and time are usable.
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            BuildDifficultyButtons();
            BuildChoiceGroups();
            ShowDifficultyChoice(false, animate: false);
        }

        private void OnEnable()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlay);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
            if (normalButton != null) normalButton.onClick.AddListener(OnNormal);
            if (hardButton != null) hardButton.onClick.AddListener(OnHard);
            if (backButton != null) backButton.onClick.AddListener(OnBack);
        }

        private void OnDisable()
        {
            if (changingChoice)
            {
                iTween.StopByName(gameObject, ChoiceTweenName);
                FinishChoiceTransition();
            }
            if (playButton != null) playButton.onClick.RemoveListener(OnPlay);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
            if (normalButton != null) normalButton.onClick.RemoveListener(OnNormal);
            if (hardButton != null) hardButton.onClick.RemoveListener(OnHard);
            if (backButton != null) backButton.onClick.RemoveListener(OnBack);
        }

        // The main screen has two buttons: MULAI SHIFT on top and KELUAR right under it (placed that way
        // in the prefab, so the editor view and Play mode look the same).
        // The difficulty screen has three slots, evenly spaced: NORMAL where MULAI SHIFT is,
        // LEMBUR TERAKHIR where KELUAR is, and KEMBALI one slot further down.
        private void BuildDifficultyButtons()
        {
            if (playButton == null || quitButton == null)
                return;

            Vector2 playPosition = ((RectTransform)playButton.transform).anchoredPosition;
            Vector2 quitPosition = ((RectTransform)quitButton.transform).anchoredPosition;
            Vector2 bottomSlot = quitPosition + (quitPosition - playPosition);

            normalButton = CloneButton(playButton, playButton, normalLabel);
            hardButton = CloneButton(playButton, quitButton, hardLabel);
            backButton = CloneButton(quitButton, quitButton, backLabel);
            ((RectTransform)backButton.transform).anchoredPosition = bottomSlot;
        }

        private static Button CloneButton(Button style, Button slot, string label)
        {
            Button copy = Instantiate(style, slot.transform.parent);
            copy.name = label + "Button";
            copy.interactable = true;
            var rt = (RectTransform)copy.transform;
            var slotRt = (RectTransform)slot.transform;
            rt.anchorMin = slotRt.anchorMin;
            rt.anchorMax = slotRt.anchorMax;
            rt.pivot = slotRt.pivot;
            rt.anchoredPosition = slotRt.anchoredPosition;
            rt.sizeDelta = slotRt.sizeDelta;
            rt.SetSiblingIndex(slotRt.GetSiblingIndex() + 1);
            TMP_Text text = copy.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
            return copy;
        }

        private void BuildChoiceGroups()
        {
            if (normalButton == null || backButton == null)
                return;
            Transform parent = playButton.transform.parent;
            mainChoices = CreateChoiceGroup(parent, "MainButtons", playButton, quitButton);
            difficultyChoices = CreateChoiceGroup(parent, "DifficultyButtons", normalButton, hardButton, backButton);
        }

        private static CanvasGroup CreateChoiceGroup(Transform parent, string name, params Button[] buttons)
        {
            var groupObject = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)groupObject.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            foreach (Button button in buttons)
            {
                if (button == null) continue;
                var buttonRect = (RectTransform)button.transform;
                Vector2 position = buttonRect.anchoredPosition;
                buttonRect.SetParent(rect, false);
                buttonRect.anchoredPosition = position;
            }
            return groupObject.GetComponent<CanvasGroup>();
        }

        private void ShowDifficultyChoice(bool show, bool animate = true)
        {
            if (changingChoice)
                return;
            if (playButton != null) playButton.gameObject.SetActive(!show);
            if (quitButton != null) quitButton.gameObject.SetActive(!show);
            if (normalButton != null) normalButton.gameObject.SetActive(show);
            if (hardButton != null) hardButton.gameObject.SetActive(show);
            if (backButton != null) backButton.gameObject.SetActive(show);

            if (mainChoices == null || difficultyChoices == null)
                return;
            mainChoices.gameObject.SetActive(!show);
            difficultyChoices.gameObject.SetActive(show);
            animatedChoices = show ? difficultyChoices : mainChoices;
            if (!animate)
                return;

            changingChoice = true;
            SetButtonsInteractable(false);
            choiceSlideOffset = Vector2.right * choiceSlideDistance * (show ? 1f : -1f);
            UpdateChoiceTransition(0f);
            // iTween owns the interpolation; callbacks apply it to uGUI alpha and anchored position.
            iTween.ValueTo(gameObject, iTween.Hash(
                "name", ChoiceTweenName,
                "from", 0f, "to", 1f,
                "time", choiceTransitionSeconds,
                "easetype", iTween.EaseType.easeOutQuad,
                "ignoretimescale", true,
                "onupdate", nameof(UpdateChoiceTransition),
                "oncomplete", nameof(FinishChoiceTransition)));
        }

        [Preserve] // iTween invokes these callbacks by name, including in player builds.
        private void UpdateChoiceTransition(float progress)
        {
            if (animatedChoices == null) return;
            float value = Mathf.Clamp01(progress);
            animatedChoices.alpha = value;
            ((RectTransform)animatedChoices.transform).anchoredPosition = choiceSlideOffset * (1f - value);
        }

        [Preserve]
        private void FinishChoiceTransition()
        {
            UpdateChoiceTransition(1f);
            changingChoice = false;
            SetButtonsInteractable(!starting);
        }

        private void OnPlay()
        {
            if (starting || changingChoice)
                return;
            if (normalButton == null)
            {
                Begin(GameDifficulty.Normal); // no choice buttons: start straight away
                return;
            }
            ShowDifficultyChoice(true);
        }

        private void OnNormal() => Begin(GameDifficulty.Normal);

        private void OnHard() => Begin(GameDifficulty.LemburTerakhir);

        private void OnBack()
        {
            if (!starting && !changingChoice) ShowDifficultyChoice(false);
        }

        private void Begin(GameDifficulty difficulty)
        {
            if (starting || changingChoice)
                return; // ignore double clicks while the scene loads
            starting = true;
            SetButtonsInteractable(false);
            GameManager.Instance.Difficulty = difficulty;
            StartCoroutine(LeaveMenu(startShift: true));
        }

        private void OnQuit()
        {
            if (starting || changingChoice)
                return;
            starting = true;
            SetButtonsInteractable(false);
            StartCoroutine(LeaveMenu(startShift: false));
        }

        private IEnumerator LeaveMenu(bool startShift)
        {
            MenuBackgroundMusic music = FindAnyObjectByType<MenuBackgroundMusic>();
            if (music != null && music.isActiveAndEnabled)
                yield return music.FadeOutAndStop();

            if (startShift) GameManager.Instance.StartIntro();
            else GameManager.Instance.QuitGame();
        }

        private void SetButtonsInteractable(bool value)
        {
            if (playButton != null) playButton.interactable = value;
            if (quitButton != null) quitButton.interactable = value;
            if (normalButton != null) normalButton.interactable = value;
            if (hardButton != null) hardButton.interactable = value;
            if (backButton != null) backButton.interactable = value;
        }
    }
}
