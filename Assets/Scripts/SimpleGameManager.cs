
using System.Collections;
using UnityEngine;

namespace BurnMyLetter
{
    public class SimpleGameManager : MonoBehaviour
    {
        public static SimpleGameManager Instance;

        [Header("Camera Positions")]
        [SerializeField] private Transform moonCameraPos;      // 1. 달 보기
        [SerializeField] private Transform campfireCameraPos;  // 2. 모닥불 보기
        [SerializeField] private Transform writingCameraPos;   // 3. 글쓰기 클로즈업

        [Header("3D Objects")]
        [SerializeField] private GameObject letterObject;      // 편지지 3D 모델
        [SerializeField] private GameObject quillObject;       // 깃펜 3D 모델
        [SerializeField] private GameObject letterQuad;        // 펼쳐진 편지지 Quad
        [SerializeField] private Transform campfirePos;        // 모닥불 위치

        [Header("UI")]
        [SerializeField] private GameObject inputFieldUI;      // 텍스트 입력 UI
        [SerializeField] private TMPro.TMP_InputField letterInput;
        [SerializeField] private UnityEngine.UI.Button completeButton;
        [SerializeField] private UnityEngine.UI.Button crumpleButton;

        [Header("Effects")]
        [SerializeField] private ParticleSystem emberEffect;   // 불똥 이펙트
        [SerializeField] private Material dissolveMaterial;    // Dissolve 머티리얼

        private Camera mainCamera;
        private GameState currentState = GameState.MoonView;
        private string letterContent = "";
        private bool isTransitioning = false;

        enum GameState
        {
            MoonView,      // 달 보기
            CampfireView,  // 모닥불 보기
            Writing,       // 글쓰기
            Burning,       // 태우기
            Ending         // 엔딩
        }

        void Awake()
        {
            Instance = this;
            mainCamera = Camera.main;
            SetupUI();
        }

        void Start()
        {
            StartCoroutine(IntroSequence());
        }

        void SetupUI()
        {
            // UI 초기 설정
            inputFieldUI.SetActive(false);
            completeButton.onClick.AddListener(OnCompleteWriting);
            crumpleButton.onClick.AddListener(OnCrumpleLetter);
            crumpleButton.gameObject.SetActive(false);
            letterQuad.SetActive(false);
        }

        void Update()
        {
            HandleInput();
        }

        void HandleInput()
        {
            if (Input.GetMouseButtonDown(0) && !isTransitioning)
            {
                CheckClick();
            }
        }

        void CheckClick()
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                if (currentState == GameState.CampfireView)
                {
                    // 편지지나 깃펜 클릭 체크
                    if (hit.collider.gameObject == letterObject || hit.collider.gameObject == quillObject)
                    {
                        StartWriting();
                    }
                }
            }
        }

        // 1. 인트로 시퀀스 (달 → 모닥불)
        IEnumerator IntroSequence()
        {
            currentState = GameState.MoonView;

            // 달 보기
            MoveCameraTo(moonCameraPos, 2f);
            yield return new WaitForSeconds(3f);

            // 모닥불로 카메라 이동
            currentState = GameState.CampfireView;
            MoveCameraTo(campfireCameraPos, 2f);
        }

        // 2. 글쓰기 시작
        void StartWriting()
        {
            if (isTransitioning) return;

            currentState = GameState.Writing;
            Debug.Log("편지 쓰기 시작!");

            // 펼쳐진 편지지 활성화
            letterQuad.SetActive(true);
            letterQuad.transform.position = writingCameraPos.position + writingCameraPos.forward * 2f;

            // 카메라를 글쓰기 위치로
            MoveCameraTo(writingCameraPos, 1f);

            // UI 활성화
            inputFieldUI.SetActive(true);
            letterInput.ActivateInputField();
        }

        // 3. 글쓰기 완료
        void OnCompleteWriting()
        {
            letterContent = letterInput.text;

            if (string.IsNullOrEmpty(letterContent.Trim()))
            {
                Debug.Log("내용을 입력해주세요!");
                return;
            }

            Debug.Log($"글쓰기 완료: {letterContent}");

            // 텍스트를 편지지에 베이킹
            BakeTextToLetter();

            // UI 변경
            inputFieldUI.SetActive(false);
            completeButton.gameObject.SetActive(false);
            crumpleButton.gameObject.SetActive(true);
        }

        void BakeTextToLetter()
        {
            // LetterRenderer를 사용하여 텍스트를 편지지에 베이킹
            LetterRenderer renderer = GetComponent<LetterRenderer>();
            if (renderer == null)
                renderer = gameObject.AddComponent<LetterRenderer>();

            renderer.BakeTextToLetter(letterContent, EmotionType.General, letterQuad);
        }

        // 4. 편지 구기기
        void OnCrumpleLetter()
        {
            Debug.Log("편지 구기기!");
            StartCoroutine(CrumpleSequence());
        }

        IEnumerator CrumpleSequence()
        {
            currentState = GameState.Burning;
            crumpleButton.gameObject.SetActive(false);

            // BlendShape로 구기기 (나중에 구현)
            yield return StartCoroutine(CrumpleAnimation());

            // 모닥불로 이동
            yield return StartCoroutine(MoveToFire());

            // Dissolve 효과로 태우기
            yield return StartCoroutine(DissolveAnimation());

            // 불똥 효과 및 카메라 추적
            StartEmberEffect();
        }

        IEnumerator CrumpleAnimation()
        {
            // TODO: BlendShape 구현
            // 임시로 스케일 축소로 구기기 효과
            Vector3 originalScale = letterQuad.transform.localScale;
            Vector3 targetScale = originalScale * 0.3f;

            float duration = 1f;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                letterQuad.transform.localScale = Vector3.Lerp(originalScale, targetScale, progress);
                yield return null;
            }
        }

        IEnumerator MoveToFire()
        {
            Vector3 startPos = letterQuad.transform.position;
            Vector3 targetPos = campfirePos.position;

            float duration = 1.5f;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                letterQuad.transform.position = Vector3.Lerp(startPos, targetPos, progress);
                yield return null;
            }
        }

        IEnumerator DissolveAnimation()
        {
            // Dissolve 머티리얼 적용
            Renderer renderer = letterQuad.GetComponent<Renderer>();
            renderer.material = dissolveMaterial;

            float duration = 2f;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                dissolveMaterial.SetFloat("_DissolveAmount", progress);
                yield return null;
            }
        }

        void StartEmberEffect()
        {
            Debug.Log("불똥 효과 시작!");

            if (emberEffect != null)
            {
                emberEffect.transform.position = campfirePos.position;
                emberEffect.Play();

                // 불똥을 따라 카메라 이동
                StartCoroutine(FollowEmber());
            }
        }

        IEnumerator FollowEmber()
        {
            // 불똥 파티클을 따라 카메라가 위로 이동
            Vector3 startPos = mainCamera.transform.position;
            Vector3 targetPos = startPos + Vector3.up * 10f;

            float duration = 3f;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, progress);
                mainCamera.transform.LookAt(emberEffect.transform);
                yield return null;
            }

            // 감성 글귀 표시
            ShowHealingMessage();
        }

        void ShowHealingMessage()
        {
            currentState = GameState.Ending;
            Debug.Log("감성 글귀: 훨훨 날려버렸습니다!");

            // TODO: 감성 글귀 UI 표시

            // 3초 후 다시 시작
            StartCoroutine(RestartAfterDelay());
        }

        IEnumerator RestartAfterDelay()
        {
            yield return new WaitForSeconds(3f);
            RestartGame();
        }

        void RestartGame()
        {
            Debug.Log("게임 재시작!");

            // 상태 초기화
            letterContent = "";
            letterInput.text = "";

            // 오브젝트 초기화
            letterQuad.SetActive(false);
            letterQuad.transform.localScale = Vector3.one;
            inputFieldUI.SetActive(false);
            completeButton.gameObject.SetActive(true);
            crumpleButton.gameObject.SetActive(false);

            // 다시 인트로 시작
            StartCoroutine(IntroSequence());
        }

        void MoveCameraTo(Transform target, float duration)
        {
            StartCoroutine(MoveCameraCoroutine(target, duration));
        }

        IEnumerator MoveCameraCoroutine(Transform target, float duration)
        {
            isTransitioning = true;

            Vector3 startPos = mainCamera.transform.position;
            Quaternion startRot = mainCamera.transform.rotation;
            Vector3 targetPos = target.position;
            Quaternion targetRot = target.rotation;

            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;

                mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, progress);
                mainCamera.transform.rotation = Quaternion.Lerp(startRot, targetRot, progress);

                yield return null;
            }

            mainCamera.transform.position = targetPos;
            mainCamera.transform.rotation = targetRot;

            isTransitioning = false;
        }
    }

    //public enum EmotionType2
    //{
    //    General     // 일단 1종류만
    //    // 나중에 추가: Sadness, Anger, Anxiety
    //}
}
