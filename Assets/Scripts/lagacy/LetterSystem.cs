using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace BurnMyLetter
{
    public class LetterSystem : MonoBehaviour
    {
        #region Events
        [Header("Events")]
        public UnityEvent OnBurnComplete;
        public UnityEvent OnEmberStarted;
        public UnityEvent OnEmberReached;
        public UnityEvent<float> OnBurnProgress;
        #endregion

        #region Letter Settings
        [Header("Letter Settings")]
        [SerializeField] private LetterData[] availableLetters = new LetterData[4];
        [SerializeField] private Transform letterSpawnPoint;
        [SerializeField] private Transform letterBurnPosition;
        #endregion

        #region Particle Effects
        [Header("Particle Effects")]
        [SerializeField] private ParticleSystem fireParticles;
        [SerializeField] private ParticleSystem smokeParticles;
        [SerializeField] private ParticleSystem emberParticles; // 불똥 파티클
        [SerializeField] private ParticleSystem sparkParticles;
        [SerializeField] private Light fireLight;
        #endregion

        #region Burning Settings
        [Header("Burning Settings")]
        [SerializeField] private float burnDuration = 3f;
        [SerializeField] private AnimationCurve burnCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private Material burnMaterial;
        #endregion

        #region Message Settings
        [Header("Healing Messages")]
        [SerializeField] private HealingMessageData[] healingMessages;
        #endregion

        #region Current State
        private LetterData selectedLetter;
        private GameObject currentLetterObject;
        private string currentContent = "";
        private EmotionType currentEmotion = EmotionType.General;
        private float currentBurnProgress = 0f;
        private bool isBurning = false;
        private LetterRenderer letterRenderer;
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            InitializeSystem();
        }

        void Start()
        {
            SetupInitialState();
        }
        #endregion

        #region Initialization
        void InitializeSystem()
        {
            // LetterRenderer 컴포넌트 찾기 또는 생성
            letterRenderer = GetComponent<LetterRenderer>();
            if (letterRenderer == null)
                letterRenderer = gameObject.AddComponent<LetterRenderer>();

            // 기본 설정 검증
            ValidateSettings();

            Debug.Log("[LetterSystem] System initialized successfully");
        }

        void ValidateSettings()
        {
            if (availableLetters.Length != 4)
            {
                Debug.LogWarning("[LetterSystem] Available letters should be 4 (for 4 emotions)");
            }

            if (letterSpawnPoint == null)
                letterSpawnPoint = transform;

            if (letterBurnPosition == null)
                letterBurnPosition = transform;

            // 파티클 시스템들 자동 찾기
            if (fireParticles == null)
                fireParticles = FindParticleSystem("Fire");

            if (smokeParticles == null)
                smokeParticles = FindParticleSystem("Smoke");

            if (emberParticles == null)
                emberParticles = FindParticleSystem("Ember");

            if (sparkParticles == null)
                sparkParticles = FindParticleSystem("Spark");
        }

        ParticleSystem FindParticleSystem(string name)
        {
            ParticleSystem[] particles = GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in particles)
            {
                if (ps.name.Contains(name))
                    return ps;
            }
            return null;
        }

        void SetupInitialState()
        {
            HideAllLetters();
            StopAllParticles();
        }
        #endregion

        #region Letter Management
        public void ShowLetterOptions()
        {
            Debug.Log("[LetterSystem] Showing letter options");
            // TODO: 편지 옵션들을 3D 공간에 배치
        }

        public void SelectLetter(int index, EmotionType emotionType)
        {
            if (index >= 0 && index < availableLetters.Length)
            {
                selectedLetter = availableLetters[index];
                currentEmotion = emotionType;

                Debug.Log($"[LetterSystem] Letter selected: {index}, Emotion: {emotionType}");

                HideAllLetters();
                CreateSelectedLetter();
            }
            else
            {
                Debug.LogError($"[LetterSystem] Invalid letter index: {index}");
            }
        }

        void CreateSelectedLetter()
        {
            if (selectedLetter?.letterPrefab != null)
            {
                // 기존 편지 오브젝트 제거
                if (currentLetterObject != null)
                {
                    DestroyImmediate(currentLetterObject);
                }

                // 새 편지 오브젝트 생성
                currentLetterObject = Instantiate(selectedLetter.letterPrefab, letterSpawnPoint.position, letterSpawnPoint.rotation);
                currentLetterObject.name = $"Letter_{selectedLetter.letterName}";

                Debug.Log($"[LetterSystem] Created letter object: {currentLetterObject.name}");
            }
        }

        void HideAllLetters()
        {
            // 모든 편지 프리뷰 숨기기
        }
        #endregion

        #region Writing System
        public void PrepareForWriting()
        {
            Debug.Log("[LetterSystem] Preparing for writing");

            if (currentLetterObject != null)
            {
                // 편지를 쓰기 위치로 이동
                StartCoroutine(MoveToWritingPosition());
            }
        }

        public void SetLetterContent(string content)
        {
            currentContent = content;

            // 텍스트 분석으로 감정 재조정
            EmotionType analyzedEmotion = EmotionAnalyzer.AnalyzeText(content);

            // 선택된 감정과 분석된 감정 조합
            currentEmotion = CombineEmotions(currentEmotion, analyzedEmotion);

            Debug.Log($"[LetterSystem] Letter content set, analyzed emotion: {analyzedEmotion}, final emotion: {currentEmotion}");
        }

        public void FinalizeWriting()
        {
            if (!string.IsNullOrEmpty(currentContent) && currentLetterObject != null)
            {
                // 텍스트를 3D 편지에 베이킹
                letterRenderer?.BakeTextToLetter(currentContent, currentEmotion, currentLetterObject);
                Debug.Log("[LetterSystem] Writing finalized and baked to letter");
            }
        }

        EmotionType CombineEmotions(EmotionType selected, EmotionType analyzed)
        {
            // 선택된 감정이 우선이지만, 분석 결과로 세부 조정
            if (selected == analyzed) return selected;

            // 강한 감정이 분석되면 그것을 우선
            if (analyzed == EmotionType.Sadness || analyzed == EmotionType.Anger)
                return analyzed;

            return selected;
        }

        IEnumerator MoveToWritingPosition()
        {
            if (currentLetterObject != null)
            {
                Vector3 startPos = currentLetterObject.transform.position;
                Vector3 targetPos = letterBurnPosition.position;
                float duration = 1f;
                float timer = 0f;

                while (timer < duration)
                {
                    timer += Time.deltaTime;
                    float progress = timer / duration;
                    currentLetterObject.transform.position = Vector3.Lerp(startPos, targetPos, progress);
                    yield return null;
                }
            }
        }
        #endregion

        #region Burning System
        public void StartBurning()
        {
            if (currentLetterObject != null && !isBurning)
            {
                Debug.Log("[LetterSystem] Starting burning process");
                StartCoroutine(BurningSequence());
            }
        }

        IEnumerator BurningSequence()
        {
            isBurning = true;
            currentBurnProgress = 0f;

            // 1. 편지 접기 애니메이션
            yield return StartCoroutine(FoldLetter());

            // 2. 불 파티클 시작
            StartBurningParticles();

            // 3. 태우는 애니메이션
            yield return StartCoroutine(BurnLetter());

            // 4. 태우기 완료
            OnBurnComplete?.Invoke();

            // 5. 불똥 파티클 시작
            StartEmberParticles();

            isBurning = false;
        }

        IEnumerator FoldLetter()
        {
            Debug.Log("[LetterSystem] Folding letter");

            if (currentLetterObject != null)
            {
                FoldEffect foldEffect = currentLetterObject.GetComponent<FoldEffect>();
                if (foldEffect == null)
                    foldEffect = currentLetterObject.AddComponent<FoldEffect>();

                foldEffect.SetFoldType(FoldType.HalfFold);
                foldEffect.StartFolding();
                yield return new WaitForSeconds(1.5f); // 접기 시간
            }
        }

        void StartBurningParticles()
        {
            Debug.Log("[LetterSystem] Starting burning particles");

            if (fireParticles != null)
                fireParticles.Play();

            if (smokeParticles != null)
                smokeParticles.Play();

            if (sparkParticles != null)
                sparkParticles.Play();

            if (fireLight != null)
            {
                fireLight.enabled = true;
                StartCoroutine(AnimateFireLight());
            }

            // 사운드 재생
            AudioManager.Instance?.OnBurnStart();
        }

        void StartEmberParticles()
        {
            Debug.Log("[LetterSystem] Starting ember particles");

            OnEmberStarted?.Invoke();

            if (emberParticles != null)
            {
                // 불똥 파티클 위치를 편지 위치로 설정
                emberParticles.transform.position = currentLetterObject.transform.position;
                emberParticles.Play();

                // 파티클 duration 만큼 대기 후 완료 이벤트 발생
                StartCoroutine(WaitForEmberComplete());
            }
            else
            {
                // 파티클이 없으면 기본 대기 시간 후 완료
                StartCoroutine(DefaultEmberWait());
            }

            // 사운드 재생
            AudioManager.Instance?.OnEmberFly();
        }

        IEnumerator WaitForEmberComplete()
        {
            if (emberParticles != null)
            {
                // 파티클의 duration + startLifetime 계산
                var main = emberParticles.main;
                float waitTime = main.duration + main.startLifetime.constantMax;

                yield return new WaitForSeconds(waitTime);
            }
            else
            {
                yield return new WaitForSeconds(3f);
            }

            OnEmberReached?.Invoke();
        }

        IEnumerator DefaultEmberWait()
        {
            yield return new WaitForSeconds(3f);
            OnEmberReached?.Invoke();
        }

        IEnumerator BurnLetter()
        {
            Debug.Log("[LetterSystem] Burning letter");

            float timer = 0f;
            Renderer letterRenderer = currentLetterObject?.GetComponent<Renderer>();

            while (timer < burnDuration)
            {
                timer += Time.deltaTime;
                currentBurnProgress = burnCurve.Evaluate(timer / burnDuration);

                // 번 프로그레스를 쉐이더에 전달
                if (letterRenderer != null && burnMaterial != null)
                {
                    letterRenderer.material = burnMaterial;
                    letterRenderer.material.SetFloat("_BurnAmount", currentBurnProgress);
                }

                // UI에 진행률 전달
                OnBurnProgress?.Invoke(currentBurnProgress);

                yield return null;
            }

            currentBurnProgress = 1f;
            OnBurnProgress?.Invoke(currentBurnProgress);
        }

        IEnumerator AnimateFireLight()
        {
            if (fireLight == null) yield break;

            float originalIntensity = fireLight.intensity;

            while (isBurning)
            {
                // 불빛 깜빡이는 효과
                float flicker = Mathf.Sin(Time.time * 10f) * 0.3f + 0.7f;
                fireLight.intensity = originalIntensity * flicker;
                yield return null;
            }

            fireLight.enabled = false;
        }

        void StopAllParticles()
        {
            if (fireParticles != null)
                fireParticles.Stop();

            if (smokeParticles != null)
                smokeParticles.Stop();

            if (emberParticles != null)
                emberParticles.Stop();

            if (sparkParticles != null)
                sparkParticles.Stop();

            if (fireLight != null)
                fireLight.enabled = false;

            currentBurnProgress = 0f;
            isBurning = false;
        }
        #endregion

        #region Message System
        public string GetHealingMessage()
        {
            if (healingMessages == null || healingMessages.Length == 0)
                return "마음이 한결 가벼워졌습니다";

            // 현재 감정에 맞는 메시지 찾기
            var emotionMessages = System.Array.FindAll(healingMessages, msg => msg.emotionType == currentEmotion);

            if (emotionMessages.Length > 0)
            {
                var randomMessage = emotionMessages[UnityEngine.Random.Range(0, emotionMessages.Length)];
                if (randomMessage.messages != null && randomMessage.messages.Length > 0)
                {
                    return randomMessage.messages[UnityEngine.Random.Range(0, randomMessage.messages.Length)];
                }
            }

            // 기본 메시지들
            string[] defaultMessages = {
                "훨훨 날려버렸습니다",
                "당신의 마음이 치유되길",
                "이제 가벼워진 마음으로",
                "밤하늘로 떠나보냈어요",
                "마음속 먹구름이 걷혔습니다"
            };

            return defaultMessages[UnityEngine.Random.Range(0, defaultMessages.Length)];
        }
        #endregion

        #region Public API
        public void Reset()
        {
            Debug.Log("[LetterSystem] Resetting letter system");

            // 현재 편지 오브젝트 정리
            if (currentLetterObject != null)
            {
                Destroy(currentLetterObject);
                currentLetterObject = null;
            }

            // 상태 초기화
            selectedLetter = null;
            currentContent = "";
            currentEmotion = EmotionType.General;
            currentBurnProgress = 0f;
            isBurning = false;

            // 파티클 정리
            StopAllParticles();
            SetupInitialState();
        }

        public float GetBurnProgress() => currentBurnProgress;
        public bool IsBurning() => isBurning;
        public Transform GetEmber() => emberParticles?.transform;
        public EmotionType GetCurrentEmotion() => currentEmotion;
        public string GetCurrentContent() => currentContent;
        #endregion

        #region Gizmos
        void OnDrawGizmosSelected()
        {
            if (letterSpawnPoint != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(letterSpawnPoint.position, 0.5f);
            }

            if (letterBurnPosition != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(letterBurnPosition.position, 0.5f);
            }
        }
        #endregion
    }

    #region Data Classes
    [System.Serializable]
    public class LetterData
    {
        [Header("Basic Info")]
        public string letterName;
        public EmotionType emotionType;

        [Header("Visual")]
        public Material letterMaterial;
        public Color letterColor = Color.white;
        public GameObject letterPrefab;

        [Header("Settings")]
        public float burnSpeed = 1f;
        public bool hasSpecialEffect = false;
    }

    [System.Serializable]
    public class HealingMessageData
    {
        public EmotionType emotionType;
        public MessageCategory category;
        [TextArea(2, 4)]
        public string[] messages;
    }

    public enum MessageCategory
    {
        Release,      // 날려보내기
        Comfort,      // 위로  
        Hope,         // 희망
        Peace,        // 평온
        Courage,      // 용기
        Gratitude     // 감사
    }
    #endregion

    #region Static Helper Classes
    public static class EmotionAnalyzer
    {
        private static System.Collections.Generic.Dictionary<string, EmotionType> keywordDictionary;
        private static bool isInitialized = false;

        static EmotionAnalyzer()
        {
            InitializeKeywords();
        }

        static void InitializeKeywords()
        {
            if (isInitialized) return;

            keywordDictionary = new System.Collections.Generic.Dictionary<string, EmotionType>
            {
                // 슬픔 관련 키워드
                {"슬프", EmotionType.Sadness}, {"우울", EmotionType.Sadness}, {"눈물", EmotionType.Sadness},
                {"힘들", EmotionType.Sadness}, {"외로", EmotionType.Sadness}, {"쓸쓸", EmotionType.Sadness},
                {"허전", EmotionType.Sadness}, {"그립", EmotionType.Sadness}, {"아픈", EmotionType.Sadness},

                // 분노 관련 키워드
                {"화나", EmotionType.Anger}, {"짜증", EmotionType.Anger}, {"분노", EmotionType.Anger},
                {"억울", EmotionType.Anger}, {"열받", EmotionType.Anger}, {"미치", EmotionType.Anger},
                {"빡쳐", EmotionType.Anger}, {"싫어", EmotionType.Anger}, {"증오", EmotionType.Anger},

                // 불안 관련 키워드
                {"불안", EmotionType.Anxiety}, {"걱정", EmotionType.Anxiety}, {"무서", EmotionType.Anxiety},
                {"떨려", EmotionType.Anxiety}, {"초조", EmotionType.Anxiety}, {"긴장", EmotionType.Anxiety},
                {"두려", EmotionType.Anxiety}, {"조급", EmotionType.Anxiety}, {"스트레스", EmotionType.Anxiety}
            };

            isInitialized = true;
        }

        public static EmotionType AnalyzeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return EmotionType.General;

            var emotionScores = new System.Collections.Generic.Dictionary<EmotionType, int>
            {
                { EmotionType.Sadness, 0 },
                { EmotionType.Anger, 0 },
                { EmotionType.Anxiety, 0 },
                { EmotionType.General, 0 }
            };

            // 키워드 매칭 및 점수 계산
            foreach (var keyword in keywordDictionary)
            {
                if (text.Contains(keyword.Key))
                {
                    emotionScores[keyword.Value] += 1;
                }
            }

            // 가장 높은 점수의 감정 반환
            var maxEmotion = EmotionType.General;
            int maxScore = 0;

            foreach (var score in emotionScores)
            {
                if (score.Value > maxScore)
                {
                    maxScore = score.Value;
                    maxEmotion = score.Key;
                }
            }

            return maxEmotion;
        }
    }
    #endregion
}