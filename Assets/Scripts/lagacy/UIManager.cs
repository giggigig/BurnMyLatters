using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;

namespace BurnMyLetter
{
    public class UIManager : MonoBehaviour
    {
        #region Events
        [Header("Events")]
        public UnityEvent<int, EmotionType> OnLetterSelected;
        public UnityEvent<string> OnWritingComplete;
        public UnityEvent OnBurnRequested;
        public UnityEvent OnReturnToMenu;
        #endregion

        #region UI Panel References
        [Header("UI Panels")]
        [SerializeField] private GameObject introPanel;
        [SerializeField] private GameObject letterSelectionPanel;
        [SerializeField] private GameObject writingPanel;
        [SerializeField] private GameObject burningPanel;
        [SerializeField] private GameObject endingPanel;
        [SerializeField] private GameObject menuPanel;
        #endregion

        #region Intro UI
        [Header("Intro UI")]
        [SerializeField] private TMP_Text introTitle;
        [SerializeField] private TMP_Text introSubtitle;
        [SerializeField] private Button skipIntroButton;
        [SerializeField] private CanvasGroup introCanvasGroup;
        #endregion

        #region Letter Selection UI
        [Header("Letter Selection UI")]
        [SerializeField] private Button[] letterButtons = new Button[4];
        [SerializeField] private Image[] letterPreviews = new Image[4];
        [SerializeField] private TMP_Text[] letterLabels = new TMP_Text[4];
        [SerializeField] private TMP_Text selectionGuideText;
        [SerializeField] private GameObject letterSelectionContainer;
        #endregion

        #region Writing UI
        [Header("Writing UI")]
        [SerializeField] private TMP_InputField letterInputField;
        [SerializeField] private TMP_Text charCountText;
        [SerializeField] private TMP_Text writingGuideText;
        [SerializeField] private Button burnButton;
        [SerializeField] private Button backButton;
        [SerializeField] private GameObject writingContainer;
        [SerializeField] private int maxCharacters = 500;
        #endregion

        #region Burning UI
        [Header("Burning UI")]
        [SerializeField] private TMP_Text burningStatusText;
        [SerializeField] private Slider burnProgressSlider;
        [SerializeField] private GameObject burningEffectContainer;
        [SerializeField] private CanvasGroup burningCanvasGroup;
        #endregion

        #region Ending UI
        [Header("Ending UI")]
        [SerializeField] private TMP_Text endingMessageText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private CanvasGroup endingCanvasGroup;
        [SerializeField] private ParticleSystem celebrationParticles;
        #endregion

        #region Menu UI
        [Header("Menu UI")]
        [SerializeField] private Button newLetterButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject menuContainer;
        #endregion

        #region Animation Settings
        [Header("Animation Settings")]
        [SerializeField] private float fadeInDuration = 0.5f;
        [SerializeField] private float fadeOutDuration = 0.3f;
        [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        #endregion

        #region Private Fields
        private Dictionary<GameState, GameObject> panelDictionary;
        private string currentLetterContent = "";
        private int selectedLetterIndex = -1;
        private EmotionType selectedEmotionType = EmotionType.General;
        private Coroutine currentFadeCoroutine;
        private bool isInitialized = false;
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            InitializePanelDictionary();
            SetupEventListeners();
        }

        void Start()
        {
            InitializeUI();
        }

        void OnDestroy()
        {
            RemoveEventListeners();
        }
        #endregion

        #region Initialization
        void InitializePanelDictionary()
        {
            panelDictionary = new Dictionary<GameState, GameObject>
            {
                { GameState.Intro, introPanel },
                { GameState.LetterSelection, letterSelectionPanel },
                { GameState.Writing, writingPanel },
                { GameState.Burning, burningPanel },
                { GameState.Ending, endingPanel },
                { GameState.Menu, menuPanel }
            };
        }

        void SetupEventListeners()
        {
            // Letter Selection 버튼들
            for (int i = 0; i < letterButtons.Length; i++)
            {
                int index = i; // 클로저 캡처
                if (letterButtons[i] != null)
                {
                    letterButtons[i].onClick.AddListener(() => SelectLetter(index));
                }
            }

            // Writing UI
            if (letterInputField != null)
            {
                letterInputField.onValueChanged.AddListener(OnInputFieldChanged);
            }

            if (burnButton != null)
                burnButton.onClick.AddListener(OnBurnButtonClicked);

            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClicked);

            // Intro UI
            if (skipIntroButton != null)
                skipIntroButton.onClick.AddListener(SkipIntro);

            // Ending UI
            if (continueButton != null)
                continueButton.onClick.AddListener(OnContinueButtonClicked);

            if (restartButton != null)
                restartButton.onClick.AddListener(OnRestartButtonClicked);

            // Menu UI
            if (newLetterButton != null)
                newLetterButton.onClick.AddListener(StartNewLetter);

            if (settingsButton != null)
                settingsButton.onClick.AddListener(OpenSettings);

            if (quitButton != null)
                quitButton.onClick.AddListener(QuitApplication);
        }

        void RemoveEventListeners()
        {
            for (int i = 0; i < letterButtons.Length; i++)
            {
                if (letterButtons[i] != null)
                    letterButtons[i].onClick.RemoveAllListeners();
            }

            if (letterInputField != null)
                letterInputField.onValueChanged.RemoveAllListeners();

            if (burnButton != null)
                burnButton.onClick.RemoveAllListeners();

            if (backButton != null)
                backButton.onClick.RemoveAllListeners();

            if (skipIntroButton != null)
                skipIntroButton.onClick.RemoveAllListeners();

            if (continueButton != null)
                continueButton.onClick.RemoveAllListeners();

            if (restartButton != null)
                restartButton.onClick.RemoveAllListeners();

            if (newLetterButton != null)
                newLetterButton.onClick.RemoveAllListeners();

            if (settingsButton != null)
                settingsButton.onClick.RemoveAllListeners();

            if (quitButton != null)
                quitButton.onClick.RemoveAllListeners();
        }

        void InitializeUI()
        {
            // 모든 패널 비활성화
            HideAllPanels();

            // 초기 UI 설정
            SetupLetterSelectionUI();
            SetupWritingUI();
            SetupBurningUI();
            SetupEndingUI();

            isInitialized = true;
            Debug.Log("[UIManager] UI initialized successfully");
        }
        #endregion

        #region Panel Management
        public void ShowPanel(GameState state)
        {
            if (!isInitialized) return;

            if (panelDictionary.TryGetValue(state, out GameObject panel) && panel != null)
            {
                if (currentFadeCoroutine != null)
                    StopCoroutine(currentFadeCoroutine);

                currentFadeCoroutine = StartCoroutine(FadeInPanel(panel));
                Debug.Log($"[UIManager] Showing panel: {state}");
            }
            else
            {
                Debug.LogWarning($"[UIManager] Panel not found for state: {state}");
            }
        }

        public void HidePanel(GameState state)
        {
            if (!isInitialized) return;

            if (panelDictionary.TryGetValue(state, out GameObject panel) && panel != null)
            {
                if (currentFadeCoroutine != null)
                    StopCoroutine(currentFadeCoroutine);

                currentFadeCoroutine = StartCoroutine(FadeOutPanel(panel));
                Debug.Log($"[UIManager] Hiding panel: {state}");
            }
        }

        public void HideAllPanels()
        {
            foreach (var panel in panelDictionary.Values)
            {
                if (panel != null)
                    panel.SetActive(false);
            }
        }

        IEnumerator FadeInPanel(GameObject panel)
        {
            panel.SetActive(true);
            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                float timer = 0f;
                float startAlpha = canvasGroup.alpha;

                while (timer < fadeInDuration)
                {
                    timer += Time.deltaTime;
                    float progress = timer / fadeInDuration;
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 1f, fadeCurve.Evaluate(progress));
                    yield return null;
                }

                canvasGroup.alpha = 1f;
            }
        }

        IEnumerator FadeOutPanel(GameObject panel)
        {
            CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

            if (canvasGroup != null)
            {
                float timer = 0f;
                float startAlpha = canvasGroup.alpha;

                while (timer < fadeOutDuration)
                {
                    timer += Time.deltaTime;
                    float progress = timer / fadeOutDuration;
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, fadeCurve.Evaluate(progress));
                    yield return null;
                }

                canvasGroup.alpha = 0f;
            }

            panel.SetActive(false);
        }
        #endregion

        #region UI Setup Methods
        void SetupLetterSelectionUI()
        {
            if (selectionGuideText != null)
                selectionGuideText.text = "마음에 드는 편지지를 선택해주세요";

            // 편지지 라벨 설정
            string[] emotionLabels = { "슬픔", "분노", "불안", "일반" };
            Color[] emotionColors = { Color.blue, Color.red, Color.gray, Color.yellow };

            for (int i = 0; i < letterLabels.Length && i < emotionLabels.Length; i++)
            {
                if (letterLabels[i] != null)
                {
                    letterLabels[i].text = emotionLabels[i];
                    letterLabels[i].color = emotionColors[i];
                }

                if (letterPreviews[i] != null)
                {
                    letterPreviews[i].color = emotionColors[i];
                }
            }
        }

        void SetupWritingUI()
        {
            if (writingGuideText != null)
                writingGuideText.text = "마음속 이야기를 자유롭게 써보세요";

            if (burnButton != null)
                burnButton.gameObject.SetActive(false);

            if (letterInputField != null)
            {
                letterInputField.text = "";
                letterInputField.characterLimit = maxCharacters;
            }

            UpdateCharCount(0);
        }

        void SetupBurningUI()
        {
            if (burningStatusText != null)
                burningStatusText.text = "편지가 타오르고 있습니다...";

            if (burnProgressSlider != null)
            {
                burnProgressSlider.value = 0f;
                burnProgressSlider.gameObject.SetActive(false);
            }
        }

        void SetupEndingUI()
        {
            if (endingMessageText != null)
                endingMessageText.text = "";

            if (celebrationParticles != null)
                celebrationParticles.Stop();
        }
        #endregion

        #region Event Handlers
        void SelectLetter(int index)
        {
            if (index >= 0 && index < 4)
            {
                selectedLetterIndex = index;
                selectedEmotionType = (EmotionType)index;

                Debug.Log($"[UIManager] Letter selected: {index}, Emotion: {selectedEmotionType}");
                OnLetterSelected?.Invoke(selectedLetterIndex, selectedEmotionType);
            }
        }

        void OnInputFieldChanged(string content)
        {
            currentLetterContent = content;
            UpdateCharCount(content.Length);

            // 글자가 있으면 태우기 버튼 활성화
            bool hasContent = !string.IsNullOrEmpty(content.Trim());
            if (burnButton != null)
                burnButton.gameObject.SetActive(hasContent);

            if (hasContent)
            {
                OnWritingComplete?.Invoke(currentLetterContent);
            }
        }

        void OnBurnButtonClicked()
        {
            if (!string.IsNullOrEmpty(currentLetterContent.Trim()))
            {
                Debug.Log($"[UIManager] Burn requested, content length: {currentLetterContent.Length}");
                OnBurnRequested?.Invoke();
            }
        }

        void OnBackButtonClicked()
        {
            GameManager.Instance?.ChangeState(GameState.LetterSelection);
        }

        void SkipIntro()
        {
            GameManager.Instance?.ChangeState(GameState.LetterSelection, true);
        }

        void OnContinueButtonClicked()
        {
            GameManager.Instance?.ChangeState(GameState.LetterSelection);
        }

        void OnRestartButtonClicked()
        {
            GameManager.Instance?.RestartGame();
        }

        void StartNewLetter()
        {
            GameManager.Instance?.ChangeState(GameState.LetterSelection);
        }

        void OpenSettings()
        {
            // TODO: 설정 창 구현
            Debug.Log("[UIManager] Settings button clicked");
        }

        void QuitApplication()
        {
            GameManager.Instance?.QuitGame();
        }
        #endregion

        #region Public API
        public void ShowBurnButton()
        {
            if (burnButton != null)
                burnButton.gameObject.SetActive(true);
        }

        public void ShowEndingMessage(string message)
        {
            if (endingMessageText != null)
            {
                endingMessageText.text = message;
                StartCoroutine(AnimateEndingMessage());
            }
        }

        public void UpdateBurnProgress(float progress)
        {
            if (burnProgressSlider != null)
            {
                burnProgressSlider.value = progress;
                if (!burnProgressSlider.gameObject.activeInHierarchy && progress > 0)
                {
                    burnProgressSlider.gameObject.SetActive(true);
                }
            }

            if (burningStatusText != null)
            {
                int percentage = Mathf.RoundToInt(progress * 100);
                burningStatusText.text = $"편지가 타오르고 있습니다... {percentage}%";
            }
        }

        public void ResetUI()
        {
            currentLetterContent = "";
            selectedLetterIndex = -1;
            selectedEmotionType = EmotionType.General;

            if (letterInputField != null)
                letterInputField.text = "";

            if (burnButton != null)
                burnButton.gameObject.SetActive(false);

            UpdateCharCount(0);
        }

        public string GetCurrentLetterContent() => currentLetterContent;
        public int GetSelectedLetterIndex() => selectedLetterIndex;
        public EmotionType GetSelectedEmotionType() => selectedEmotionType;
        #endregion

        #region Private Methods
        void UpdateCharCount(int count)
        {
            if (charCountText != null)
            {
                charCountText.text = $"{count} / {maxCharacters}";

                // 글자 수에 따른 색상 변경
                if (count > maxCharacters * 0.9f)
                    charCountText.color = Color.red;
                else if (count > maxCharacters * 0.7f)
                    charCountText.color = Color.yellow;
                else
                    charCountText.color = Color.white;
            }
        }

        IEnumerator AnimateEndingMessage()
        {
            if (endingCanvasGroup != null)
            {
                endingCanvasGroup.alpha = 0f;
                float timer = 0f;

                while (timer < 1f)
                {
                    timer += Time.deltaTime;
                    endingCanvasGroup.alpha = timer;
                    yield return null;
                }

                endingCanvasGroup.alpha = 1f;
            }

            // 축하 파티클 재생
            if (celebrationParticles != null)
            {
                celebrationParticles.Play();
            }

            yield return new WaitForSeconds(0.5f);

            // 버튼들 활성화
            if (continueButton != null)
                continueButton.gameObject.SetActive(true);
            if (restartButton != null)
                restartButton.gameObject.SetActive(true);
        }
        #endregion
    }
}