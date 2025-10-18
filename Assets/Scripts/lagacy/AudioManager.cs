using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BurnMyLetter
{
    public class AudioManager : MonoBehaviour
    {
        #region Singleton
        public static AudioManager Instance { get; private set; }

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

        #region Audio Sources
        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambientSource; // 환경음 (캠프파이어 소리 등)
        #endregion

        #region Audio Clips
        [Header("Background Music")]
        [SerializeField] private AudioClip introBGM;
        [SerializeField] private AudioClip mainBGM;
        [SerializeField] private AudioClip endingBGM;

        [Header("Sound Effects")]
        [SerializeField] private AudioClip buttonClick;
        [SerializeField] private AudioClip letterSelect;
        [SerializeField] private AudioClip writeSound;
        [SerializeField] private AudioClip paperFold;
        [SerializeField] private AudioClip fireIgnite;
        [SerializeField] private AudioClip fireBurn;
        [SerializeField] private AudioClip emberFly;
        [SerializeField] private AudioClip magicalChime;

        [Header("Ambient Sounds")]
        [SerializeField] private AudioClip nightAmbient;
        [SerializeField] private AudioClip campfireAmbient;
        [SerializeField] private AudioClip windAmbient;
        #endregion

        #region Settings
        [Header("Volume Settings")]
        [SerializeField][Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField][Range(0f, 1f)] private float bgmVolume = 0.7f;
        [SerializeField][Range(0f, 1f)] private float sfxVolume = 0.8f;
        [SerializeField][Range(0f, 1f)] private float ambientVolume = 0.5f;

        [Header("Fade Settings")]
        [SerializeField] private float defaultFadeDuration = 1f;
        [SerializeField] private AnimationCurve fadeInCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AnimationCurve fadeOutCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
        #endregion

        #region Private Fields
        private Dictionary<string, AudioClip> audioClips;
        private Coroutine currentBGMFade;
        private Coroutine currentSFXFade;
        private Coroutine currentAmbientFade;
        private string currentBGMName = "";
        private bool isInitialized = false;
        #endregion

        #region Unity Lifecycle
        void Start()
        {
            if (isInitialized)
            {
                // 게임 시작시 자동으로 인트로 음악 재생
                PlayBGM("Intro");
                PlayAmbient("Night");
            }
        }

        void Update()
        {
            // 볼륨 실시간 적용
            UpdateVolumes();
        }
        #endregion

        #region Initialization
        void Initialize()
        {
            // AudioSource 자동 생성
            CreateAudioSources();

            // 오디오 클립 딕셔너리 생성
            BuildAudioDictionary();

            // 초기 설정
            ApplyInitialSettings();

            isInitialized = true;
            Debug.Log("[AudioManager] Audio system initialized successfully");
        }

        void CreateAudioSources()
        {
            if (bgmSource == null)
            {
                GameObject bgmObj = new GameObject("BGM_AudioSource");
                bgmObj.transform.SetParent(transform);
                bgmSource = bgmObj.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                GameObject sfxObj = new GameObject("SFX_AudioSource");
                sfxObj.transform.SetParent(transform);
                sfxSource = sfxObj.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }

            if (ambientSource == null)
            {
                GameObject ambientObj = new GameObject("Ambient_AudioSource");
                ambientObj.transform.SetParent(transform);
                ambientSource = ambientObj.AddComponent<AudioSource>();
                ambientSource.loop = true;
                ambientSource.playOnAwake = false;
            }
        }

        void BuildAudioDictionary()
        {
            audioClips = new Dictionary<string, AudioClip>();

            // BGM 등록
            if (introBGM != null) audioClips["Intro"] = introBGM;
            if (mainBGM != null) audioClips["Main"] = mainBGM;
            if (endingBGM != null) audioClips["Ending"] = endingBGM;

            // SFX 등록
            if (buttonClick != null) audioClips["ButtonClick"] = buttonClick;
            if (letterSelect != null) audioClips["LetterSelect"] = letterSelect;
            if (writeSound != null) audioClips["Write"] = writeSound;
            if (paperFold != null) audioClips["PaperFold"] = paperFold;
            if (fireIgnite != null) audioClips["FireIgnite"] = fireIgnite;
            if (fireBurn != null) audioClips["FireBurn"] = fireBurn;
            if (emberFly != null) audioClips["EmberFly"] = emberFly;
            if (magicalChime != null) audioClips["MagicalChime"] = magicalChime;

            // Ambient 등록
            if (nightAmbient != null) audioClips["Night"] = nightAmbient;
            if (campfireAmbient != null) audioClips["Campfire"] = campfireAmbient;
            if (windAmbient != null) audioClips["Wind"] = windAmbient;
        }

        void ApplyInitialSettings()
        {
            UpdateVolumes();
        }
        #endregion

        #region BGM Control
        public void PlayBGM(string clipName, bool fadeIn = true)
        {
            if (!isInitialized || !audioClips.ContainsKey(clipName))
            {
                Debug.LogWarning($"[AudioManager] BGM clip not found: {clipName}");
                return;
            }

            if (currentBGMName == clipName && bgmSource.isPlaying)
            {
                Debug.Log($"[AudioManager] BGM '{clipName}' is already playing");
                return;
            }

            AudioClip newClip = audioClips[clipName];

            if (fadeIn)
            {
                if (currentBGMFade != null) StopCoroutine(currentBGMFade);
                currentBGMFade = StartCoroutine(CrossFadeBGM(newClip, defaultFadeDuration));
            }
            else
            {
                bgmSource.clip = newClip;
                bgmSource.Play();
            }

            currentBGMName = clipName;
            Debug.Log($"[AudioManager] Playing BGM: {clipName}");
        }

        public void StopBGM(bool fadeOut = true)
        {
            if (fadeOut)
            {
                FadeBGM(false, defaultFadeDuration);
            }
            else
            {
                bgmSource.Stop();
            }

            currentBGMName = "";
        }

        public void FadeBGM(bool fadeIn, float duration)
        {
            if (currentBGMFade != null) StopCoroutine(currentBGMFade);
            currentBGMFade = StartCoroutine(FadeAudioSource(bgmSource, fadeIn, duration, fadeIn ? fadeInCurve : fadeOutCurve));
        }

        IEnumerator CrossFadeBGM(AudioClip newClip, float duration)
        {
            float halfDuration = duration * 0.5f;

            // 현재 BGM 페이드 아웃
            if (bgmSource.isPlaying)
            {
                yield return StartCoroutine(FadeAudioSource(bgmSource, false, halfDuration, fadeOutCurve));
            }

            // 새 BGM 설정 및 페이드 인
            bgmSource.clip = newClip;
            bgmSource.Play();
            yield return StartCoroutine(FadeAudioSource(bgmSource, true, halfDuration, fadeInCurve));
        }
        #endregion

        #region SFX Control
        public void PlaySFX(string clipName, float volumeMultiplier = 1f)
        {
            if (!isInitialized || !audioClips.ContainsKey(clipName))
            {
                Debug.LogWarning($"[AudioManager] SFX clip not found: {clipName}");
                return;
            }

            AudioClip clip = audioClips[clipName];
            sfxSource.PlayOneShot(clip, sfxVolume * masterVolume * volumeMultiplier);

            Debug.Log($"[AudioManager] Playing SFX: {clipName}");
        }

        public void PlaySFXAtPosition(string clipName, Vector3 position, float volumeMultiplier = 1f)
        {
            if (!isInitialized || !audioClips.ContainsKey(clipName))
            {
                Debug.LogWarning($"[AudioManager] SFX clip not found: {clipName}");
                return;
            }

            AudioClip clip = audioClips[clipName];
            AudioSource.PlayClipAtPoint(clip, position, sfxVolume * masterVolume * volumeMultiplier);
        }
        #endregion

        #region Ambient Control
        public void PlayAmbient(string clipName, bool fadeIn = true)
        {
            if (!isInitialized || !audioClips.ContainsKey(clipName))
            {
                Debug.LogWarning($"[AudioManager] Ambient clip not found: {clipName}");
                return;
            }

            AudioClip newClip = audioClips[clipName];

            if (fadeIn && ambientSource.isPlaying)
            {
                if (currentAmbientFade != null) StopCoroutine(currentAmbientFade);
                currentAmbientFade = StartCoroutine(CrossFadeAmbient(newClip, defaultFadeDuration));
            }
            else
            {
                ambientSource.clip = newClip;
                ambientSource.Play();
            }

            Debug.Log($"[AudioManager] Playing Ambient: {clipName}");
        }

        public void StopAmbient(bool fadeOut = true)
        {
            if (fadeOut)
            {
                FadeAmbient(false, defaultFadeDuration);
            }
            else
            {
                ambientSource.Stop();
            }
        }

        public void FadeAmbient(bool fadeIn, float duration)
        {
            if (currentAmbientFade != null) StopCoroutine(currentAmbientFade);
            currentAmbientFade = StartCoroutine(FadeAudioSource(ambientSource, fadeIn, duration, fadeIn ? fadeInCurve : fadeOutCurve));
        }

        IEnumerator CrossFadeAmbient(AudioClip newClip, float duration)
        {
            float halfDuration = duration * 0.5f;

            // 현재 앰비언트 페이드 아웃
            if (ambientSource.isPlaying)
            {
                yield return StartCoroutine(FadeAudioSource(ambientSource, false, halfDuration, fadeOutCurve));
            }

            // 새 앰비언트 설정 및 페이드 인
            ambientSource.clip = newClip;
            ambientSource.Play();
            yield return StartCoroutine(FadeAudioSource(ambientSource, true, halfDuration, fadeInCurve));
        }
        #endregion

        #region Game State Audio
        public void OnGameStateChanged(GameState newState)
        {
            switch (newState)
            {
                case GameState.Intro:
                    PlayBGM("Intro");
                    PlayAmbient("Night");
                    break;

                case GameState.LetterSelection:
                    PlayBGM("Main");
                    PlayAmbient("Campfire");
                    break;

                case GameState.Writing:
                    // BGM 볼륨 낮추기 (집중 모드)
                    FadeBGMVolume(0.3f, 1f);
                    break;

                case GameState.Burning:
                    PlaySFX("FireIgnite");
                    FadeBGMVolume(0.5f, 1f);
                    break;

                case GameState.Ending:
                    PlayBGM("Ending");
                    PlaySFX("MagicalChime");
                    FadeBGMVolume(1f, 1f);
                    break;

                case GameState.Menu:
                    PlayBGM("Main");
                    break;
            }
        }

        public void OnLetterSelected()
        {
            PlaySFX("LetterSelect");
        }

        public void OnWriting()
        {
            PlaySFX("Write", 0.5f);
        }

        public void OnPaperFold()
        {
            PlaySFX("PaperFold");
        }

        public void OnBurnStart()
        {
            PlaySFX("FireBurn");
        }

        public void OnEmberFly()
        {
            PlaySFX("EmberFly");
        }

        public void OnButtonClick()
        {
            PlaySFX("ButtonClick");
        }
        #endregion

        #region Volume Control
        public void SetMasterVolume(float volume)
        {
            masterVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }

        public void SetBGMVolume(float volume)
        {
            bgmVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }

        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }

        public void SetAmbientVolume(float volume)
        {
            ambientVolume = Mathf.Clamp01(volume);
            UpdateVolumes();
        }

        void UpdateVolumes()
        {
            if (bgmSource != null)
                bgmSource.volume = bgmVolume * masterVolume;

            if (sfxSource != null)
                sfxSource.volume = sfxVolume * masterVolume;

            if (ambientSource != null)
                ambientSource.volume = ambientVolume * masterVolume;
        }

        public void FadeBGMVolume(float targetVolume, float duration)
        {
            StartCoroutine(FadeVolumeCoroutine(bgmSource, targetVolume * masterVolume, duration));
        }

        IEnumerator FadeVolumeCoroutine(AudioSource audioSource, float targetVolume, float duration)
        {
            float startVolume = audioSource.volume;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                audioSource.volume = Mathf.Lerp(startVolume, targetVolume, progress);
                yield return null;
            }

            audioSource.volume = targetVolume;
        }
        #endregion

        #region Fade Utilities
        IEnumerator FadeAudioSource(AudioSource audioSource, bool fadeIn, float duration, AnimationCurve curve)
        {
            if (!fadeIn && !audioSource.isPlaying)
                yield break;

            if (fadeIn && !audioSource.isPlaying)
                audioSource.Play();

            float startVolume = fadeIn ? 0f : audioSource.volume;
            float targetVolume = fadeIn ? (audioSource == bgmSource ? bgmVolume * masterVolume :
                                         audioSource == sfxSource ? sfxVolume * masterVolume :
                                         ambientVolume * masterVolume) : 0f;

            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                float curveValue = curve.Evaluate(progress);

                audioSource.volume = Mathf.Lerp(startVolume, targetVolume, curveValue);
                yield return null;
            }

            audioSource.volume = targetVolume;

            if (!fadeIn)
                audioSource.Stop();
        }
        #endregion

        #region Public API
        public bool IsPlayingBGM(string clipName = "")
        {
            if (string.IsNullOrEmpty(clipName))
                return bgmSource.isPlaying;

            return currentBGMName == clipName && bgmSource.isPlaying;
        }

        public void PauseAll()
        {
            bgmSource.Pause();
            sfxSource.Pause();
            ambientSource.Pause();
        }

        public void ResumeAll()
        {
            bgmSource.UnPause();
            sfxSource.UnPause();
            ambientSource.UnPause();
        }

        public void StopAll()
        {
            bgmSource.Stop();
            sfxSource.Stop();
            ambientSource.Stop();
        }

        public float GetMasterVolume() => masterVolume;
        public float GetBGMVolume() => bgmVolume;
        public float GetSFXVolume() => sfxVolume;
        public float GetAmbientVolume() => ambientVolume;
        #endregion

        #region Debug
        [ContextMenu("Test All Sounds")]
        void TestAllSounds()
        {
            if (!Application.isPlaying) return;

            StartCoroutine(TestSoundSequence());
        }

        IEnumerator TestSoundSequence()
        {
            Debug.Log("[AudioManager] Testing sound sequence...");

            PlaySFX("ButtonClick");
            yield return new WaitForSeconds(0.5f);

            PlaySFX("LetterSelect");
            yield return new WaitForSeconds(0.5f);

            PlaySFX("Write");
            yield return new WaitForSeconds(0.5f);

            PlaySFX("PaperFold");
            yield return new WaitForSeconds(1f);

            PlaySFX("FireIgnite");
            yield return new WaitForSeconds(0.5f);

            PlaySFX("FireBurn");
            yield return new WaitForSeconds(1f);

            PlaySFX("EmberFly");
            yield return new WaitForSeconds(1f);

            PlaySFX("MagicalChime");

            Debug.Log("[AudioManager] Sound sequence test completed!");
        }
        #endregion
    }
}