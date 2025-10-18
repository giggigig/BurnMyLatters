using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace BurnMyLetter
{
    public class GameManager : MonoBehaviour
    {
        #region Singleton
        public static GameManager Instance { get; private set; }

        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                Initialize();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        #endregion

        #region Public Fields
        [Header("Game State")]
        [SerializeField] private GameState _currentState = GameState.Intro;
        [SerializeField] private GameState _previousState = GameState.Intro;

        [Header("System References")]
        [SerializeField] private CameraController cameraController;
        [SerializeField] private UIManager uiManager;
        [SerializeField] private LetterSystem letterSystem;
        [SerializeField] private AudioManager audioManager;

        [Header("Game Settings")]
        [SerializeField] private float stateTransitionDelay = 0.5f;
        [SerializeField] private bool debugMode = true;

        [Header("Events")]
        public UnityEvent<GameState, GameState> OnStateChanged;
        public UnityEvent<GameState> OnStateEntered;
        public UnityEvent<GameState> OnStateExited;
        #endregion

        #region Properties
        public GameState CurrentState => _currentState;
        public GameState PreviousState => _previousState;
        public bool IsTransitioning { get; private set; }

        // 시스템 참조 프로퍼티
        public CameraController Camera => cameraController;
        public UIManager UI => uiManager;
        public LetterSystem Letter => letterSystem;
        public AudioManager Audio => audioManager;
        #endregion

        #region Private Fields
        private Coroutine currentTransition;
        private bool isInitialized = false;
        #endregion

        #region Unity Lifecycle
        void Start()
        {
            if (isInitialized)
            {
                StartGame();
            }
        }

        void Update()
        {
            HandleInput();
            UpdateCurrentState();
        }

        void OnDestroy()
        {
            if (currentTransition != null)
            {
                StopCoroutine(currentTransition);
            }
        }
        #endregion

        #region Initialization
        void Initialize()
        {
            // 시스템 참조 자동 찾기
            if (cameraController == null)
                cameraController = FindFirstObjectByType<CameraController>();
            if (uiManager == null)
                uiManager = FindFirstObjectByType<UIManager>();
            if (letterSystem == null)
                letterSystem = FindFirstObjectByType<LetterSystem>();
            if (audioManager == null)
                audioManager = FindFirstObjectByType<AudioManager>();

            // 이벤트 구독
            SubscribeToEvents();

            isInitialized = true;
            LogDebug("GameManager initialized successfully");
        }

        void SubscribeToEvents()
        {
            // UI 이벤트 구독
            if (uiManager != null)
            {
                uiManager.OnLetterSelected.AddListener(HandleLetterSelected);
                uiManager.OnWritingComplete.AddListener(HandleWritingComplete);
                uiManager.OnBurnRequested.AddListener(HandleBurnRequested);
                uiManager.OnReturnToMenu.AddListener(HandleReturnToMenu);
            }

            // 레터 시스템 이벤트 구독
            if (letterSystem != null)
            {
                letterSystem.OnBurnComplete.AddListener(HandleBurnComplete);
                letterSystem.OnEmberStarted.AddListener(HandleEmberStarted);
                letterSystem.OnEmberReached.AddListener(HandleEmberReached);
            }
        }
        #endregion

        #region Game Flow
        void StartGame()
        {
            LogDebug("Starting game...");
            ChangeState(GameState.Intro);
        }

        public void ChangeState(GameState newState, bool immediate = false)
        {
            if (IsTransitioning && !immediate)
            {
                LogDebug($"Already transitioning to {_currentState}, ignoring request for {newState}");
                return;
            }

            if (_currentState == newState)
            {
                LogDebug($"Already in state {newState}");
                return;
            }

            if (currentTransition != null)
            {
                StopCoroutine(currentTransition);
            }

            if (immediate)
            {
                ExecuteStateChange(newState);
            }
            else
            {
                currentTransition = StartCoroutine(StateTransitionCoroutine(newState));
            }
        }

        IEnumerator StateTransitionCoroutine(GameState newState)
        {
            IsTransitioning = true;

            LogDebug($"Starting transition from {_currentState} to {newState}");

            // 현재 상태 종료
            yield return StartCoroutine(ExitCurrentState());

            // 전환 딜레이
            if (stateTransitionDelay > 0)
            {
                yield return new WaitForSeconds(stateTransitionDelay);
            }

            // 새로운 상태로 전환
            ExecuteStateChange(newState);

            // 새로운 상태 진입
            yield return StartCoroutine(EnterNewState());

            IsTransitioning = false;
            currentTransition = null;

            LogDebug($"Transition completed: {_currentState}");
        }

        void ExecuteStateChange(GameState newState)
        {
            _previousState = _currentState;
            _currentState = newState;

            // 이벤트 발생
            OnStateChanged?.Invoke(_previousState, _currentState);
            OnStateExited?.Invoke(_previousState);
            OnStateEntered?.Invoke(_currentState);
        }

        IEnumerator ExitCurrentState()
        {
            switch (_currentState)
            {
                case GameState.Intro:
                    yield return ExitIntro();
                    break;
                case GameState.LetterSelection:
                    yield return ExitLetterSelection();
                    break;
                case GameState.Writing:
                    yield return ExitWriting();
                    break;
                case GameState.Burning:
                    yield return ExitBurning();
                    break;
                case GameState.Ending:
                    yield return ExitEnding();
                    break;
                case GameState.Menu:
                    yield return ExitMenu();
                    break;
            }
        }

        IEnumerator EnterNewState()
        {
            switch (_currentState)
            {
                case GameState.Intro:
                    yield return EnterIntro();
                    break;
                case GameState.LetterSelection:
                    yield return EnterLetterSelection();
                    break;
                case GameState.Writing:
                    yield return EnterWriting();
                    break;
                case GameState.Burning:
                    yield return EnterBurning();
                    break;
                case GameState.Ending:
                    yield return EnterEnding();
                    break;
                case GameState.Menu:
                    yield return EnterMenu();
                    break;
            }
        }
        #endregion

        #region State Implementations
        IEnumerator EnterIntro()
        {
            LogDebug("Entering Intro state");

            // 카메라 설정
            cameraController?.MoveTo(GameState.Intro);

            // UI 설정
            uiManager?.ShowPanel(GameState.Intro);

            // 배경음악 재생
            audioManager?.PlayBGM("Intro");

            // 인트로 애니메이션 대기
            yield return new WaitForSeconds(3f);

            // 자동으로 편지 선택으로 전환
            ChangeState(GameState.LetterSelection);
        }

        IEnumerator ExitIntro()
        {
            LogDebug("Exiting Intro state");
            uiManager?.HidePanel(GameState.Intro);
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator EnterLetterSelection()
        {
            LogDebug("Entering LetterSelection state");

            cameraController?.MoveTo(GameState.LetterSelection);
            uiManager?.ShowPanel(GameState.LetterSelection);
            letterSystem?.ShowLetterOptions();

            yield return null;
        }

        IEnumerator ExitLetterSelection()
        {
            LogDebug("Exiting LetterSelection state");
            uiManager?.HidePanel(GameState.LetterSelection);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator EnterWriting()
        {
            LogDebug("Entering Writing state");

            cameraController?.MoveTo(GameState.Writing);
            uiManager?.ShowPanel(GameState.Writing);
            letterSystem?.PrepareForWriting();

            yield return null;
        }

        IEnumerator ExitWriting()
        {
            LogDebug("Exiting Writing state");
            letterSystem?.FinalizeWriting();
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator EnterBurning()
        {
            LogDebug("Entering Burning state");

            cameraController?.MoveTo(GameState.Burning);
            uiManager?.ShowPanel(GameState.Burning);

            // 편지 태우기 시작
            letterSystem?.StartBurning();

            yield return null;
        }

        IEnumerator ExitBurning()
        {
            LogDebug("Exiting Burning state");
            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator EnterEnding()
        {
            LogDebug("Entering Ending state");

            uiManager?.ShowPanel(GameState.Ending);

            // 감성 메시지 표시
            string message = letterSystem?.GetHealingMessage() ?? "마음이 한결 가벼워졌습니다";
            uiManager?.ShowEndingMessage(message);

            // 자동으로 돌아가기 (5초 후)
            yield return new WaitForSeconds(5f);
            ChangeState(GameState.LetterSelection);
        }

        IEnumerator ExitEnding()
        {
            LogDebug("Exiting Ending state");
            uiManager?.HidePanel(GameState.Ending);
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator EnterMenu()
        {
            LogDebug("Entering Menu state");
            uiManager?.ShowPanel(GameState.Menu);
            yield return null;
        }

        IEnumerator ExitMenu()
        {
            LogDebug("Exiting Menu state");
            uiManager?.HidePanel(GameState.Menu);
            yield return new WaitForSeconds(0.3f);
        }
        #endregion

        #region Event Handlers
        void HandleLetterSelected(int letterIndex, EmotionType emotionType)
        {
            LogDebug($"Letter selected: {letterIndex}, Emotion: {emotionType}");
            letterSystem?.SelectLetter(letterIndex, emotionType);
            ChangeState(GameState.Writing);
        }

        void HandleWritingComplete(string content)
        {
            LogDebug($"Writing completed, content length: {content.Length}");
            letterSystem?.SetLetterContent(content);
            uiManager?.ShowBurnButton();
        }

        void HandleBurnRequested()
        {
            LogDebug("Burn requested");
            ChangeState(GameState.Burning);
        }

        void HandleBurnComplete()
        {
            LogDebug("Burn completed");
            // 불똥 이동 시작은 LetterSystem에서 처리
        }

        void HandleEmberStarted()
        {
            LogDebug("Ember movement started");
            cameraController?.FollowEmber(letterSystem.GetEmber());
        }

        void HandleEmberReached()
        {
            LogDebug("Ember reached destination");
            ChangeState(GameState.Ending);
        }

        void HandleReturnToMenu()
        {
            LogDebug("Returning to menu");
            ChangeState(GameState.Menu);
        }
        #endregion

        #region Input Handling
        void HandleInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HandleBackButton();
            }

            // 개발자 단축키 (디버그 모드에서만)
            if (debugMode)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1))
                    ChangeState(GameState.Intro, true);
                if (Input.GetKeyDown(KeyCode.Alpha2))
                    ChangeState(GameState.LetterSelection, true);
                if (Input.GetKeyDown(KeyCode.Alpha3))
                    ChangeState(GameState.Writing, true);
                if (Input.GetKeyDown(KeyCode.Alpha4))
                    ChangeState(GameState.Burning, true);
                if (Input.GetKeyDown(KeyCode.Alpha5))
                    ChangeState(GameState.Ending, true);
            }
        }

        void HandleBackButton()
        {
            switch (_currentState)
            {
                case GameState.Writing:
                    ChangeState(GameState.LetterSelection);
                    break;
                case GameState.LetterSelection:
                    ChangeState(GameState.Menu);
                    break;
                case GameState.Menu:
                    // 앱 종료 확인
                    Application.Quit();
                    break;
                case GameState.Burning:
                    // 태우는 중에는 뒤로가기 무시
                    break;
                default:
                    ChangeState(GameState.Menu);
                    break;
            }
        }
        #endregion

        #region State Update
        void UpdateCurrentState()
        {
            // 각 상태별 업데이트 로직
            switch (_currentState)
            {
                case GameState.Intro:
                    UpdateIntroState();
                    break;
                case GameState.Writing:
                    UpdateWritingState();
                    break;
                case GameState.Burning:
                    UpdateBurningState();
                    break;
            }
        }

        void UpdateIntroState()
        {
            // 터치로 스킵 가능
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
            {
                ChangeState(GameState.LetterSelection, true);
            }
        }

        void UpdateWritingState()
        {
            // 글자 수 체크 등
        }

        void UpdateBurningState()
        {
            // 태우는 진행 상황 체크
        }
        #endregion

        #region Public API
        public void RestartGame()
        {
            LogDebug("Restarting game");
            letterSystem?.Reset();
            ChangeState(GameState.Intro);
        }

        public void QuitGame()
        {
            LogDebug("Quitting game");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
        }

        public bool CanTransitionTo(GameState targetState)
        {
            // 상태 전환 가능성 체크 로직
            if (IsTransitioning) return false;

            switch (_currentState)
            {
                case GameState.Burning:
                    // 태우는 중에는 특정 상태로만 전환 가능
                    return targetState == GameState.Ending;
                default:
                    return true;
            }
        }

        public float GetStateProgress()
        {
            // 현재 상태의 진행률 반환 (UI 프로그래스 바용)
            switch (_currentState)
            {
                case GameState.Burning:
                    return letterSystem?.GetBurnProgress() ?? 0f;
                default:
                    return 1f;
            }
        }
        #endregion

        #region Debug
        void LogDebug(string message)
        {
            if (debugMode)
            {
                Debug.Log($"[GameManager] {message}");
            }
        }

        void OnGUI()
        {
            if (!debugMode) return;

            GUI.Box(new Rect(10, 10, 200, 100), $"State: {_currentState}\nTransitioning: {IsTransitioning}");
        }
        #endregion
    }

    #region Enums
    public enum GameState
    {
        Intro,
        LetterSelection,
        Writing,
        Burning,
        Ending,
        Menu
    }

    public enum EmotionType
    {
        Sadness,    // 파란색 - 슬픔/우울
        Anger,      // 빨간색 - 분노/짜증
        Anxiety,    // 회색 - 불안/걱정
        General     // 노란색 - 일반/혼재
    }
    #endregion
}