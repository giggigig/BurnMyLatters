using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace BurnMyLetter
{
    public class FoldEffect : MonoBehaviour
    {
        #region Events
        [Header("Events")]
        public UnityEvent OnFoldStart;
        public UnityEvent OnFoldComplete;
        public UnityEvent<float> OnFoldProgress;
        #endregion

        #region Fold Settings
        [Header("Fold Settings")]
        [SerializeField] private float foldDuration = 1.5f;
        [SerializeField] private AnimationCurve foldCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private FoldType foldType = FoldType.HalfFold;
        [SerializeField] private Vector3 foldAxis = Vector3.right; // 접는 축
        [SerializeField] private float maxFoldAngle = 180f;

        [Header("Advanced Settings")]
        [SerializeField] private bool enableMeshDeformation = true;
        [SerializeField] private int foldSegments = 10; // 접는 부분의 세분화 정도
        [SerializeField] private float bendRadius = 0.1f; // 접는 부분의 둥근 정도
        #endregion

        #region Visual Settings
        [Header("Visual Effects")]
        [SerializeField] private bool enableShadow = true;
        [SerializeField] private bool enableCrease = true;
        [SerializeField] private Color creaseColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);
        [SerializeField] private float creaseWidth = 0.02f;

        [Header("Audio")]
        [SerializeField] private bool playFoldSound = true;
        [SerializeField] private AudioClip[] foldSounds;
        #endregion

        #region Private Fields
        private MeshFilter meshFilter;
        private MeshRenderer meshRenderer;
        private Vector3[] originalVertices;
        private Vector3[] originalNormals;
        private Vector2[] originalUVs;
        private Mesh originalMesh;
        private Mesh workingMesh;
        private bool isInitialized = false;
        private bool isfolding = false;
        private Coroutine currentFoldCoroutine;
        private Vector3 originalScale;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        #endregion

        #region Unity Lifecycle
        void Awake()
        {
            Initialize();
        }

        void OnDestroy()
        {
            CleanupMesh();
        }
        #endregion

        #region Initialization
        void Initialize()
        {
            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();

            if (meshFilter == null || meshFilter.mesh == null)
            {
                Debug.LogError("[FoldEffect] MeshFilter or Mesh not found!");
                return;
            }

            // 원본 메쉬 데이터 백업
            BackupOriginalMesh();

            // 원본 Transform 정보 저장
            originalScale = transform.localScale;
            originalPosition = transform.localPosition;
            originalRotation = transform.localRotation;

            isInitialized = true;
            Debug.Log("[FoldEffect] Fold effect initialized successfully");
        }

        void BackupOriginalMesh()
        {
            originalMesh = meshFilter.mesh;
            originalVertices = originalMesh.vertices;
            originalNormals = originalMesh.normals;
            originalUVs = originalMesh.uv;

            // 작업용 메쉬 생성
            workingMesh = new Mesh();
            workingMesh.name = "FoldEffect_WorkingMesh";
            workingMesh.vertices = originalVertices;
            workingMesh.normals = originalNormals;
            workingMesh.uv = originalUVs;
            workingMesh.triangles = originalMesh.triangles;
            workingMesh.RecalculateBounds();
        }
        #endregion

        #region Public API
        public void StartFolding()
        {
            if (!isInitialized || isfolding)
                return;

            if (currentFoldCoroutine != null)
                StopCoroutine(currentFoldCoroutine);

            currentFoldCoroutine = StartCoroutine(FoldCoroutine());
        }

        public void ResetFold()
        {
            if (!isInitialized)
                return;

            if (currentFoldCoroutine != null)
                StopCoroutine(currentFoldCoroutine);

            // 원본 상태로 복원
            meshFilter.mesh = originalMesh;
            transform.localScale = originalScale;
            transform.localPosition = originalPosition;
            transform.localRotation = originalRotation;

            isfolding = false;
        }

        public void SetFoldType(FoldType newFoldType)
        {
            foldType = newFoldType;
        }

        public void SetFoldDuration(float duration)
        {
            foldDuration = Mathf.Max(0.1f, duration);
        }
        #endregion

        #region Fold Implementation
        IEnumerator FoldCoroutine()
        {
            isfolding = true;
            OnFoldStart?.Invoke();

            Debug.Log($"[FoldEffect] Starting fold: {foldType}");

            // 사운드 재생
            PlayFoldSound();

            float timer = 0f;
            while (timer < foldDuration)
            {
                timer += Time.deltaTime;
                float progress = foldCurve.Evaluate(timer / foldDuration);

                // 접기 효과 적용
                ApplyFoldEffect(progress);

                // 진행률 이벤트 발생
                OnFoldProgress?.Invoke(progress);

                yield return null;
            }

            // 최종 상태 적용
            ApplyFoldEffect(1f);
            OnFoldProgress?.Invoke(1f);

            isfolding = false;
            OnFoldComplete?.Invoke();

            Debug.Log("[FoldEffect] Fold completed");
        }

        void ApplyFoldEffect(float progress)
        {
            switch (foldType)
            {
                case FoldType.HalfFold:
                    ApplyHalfFold(progress);
                    break;
                case FoldType.TriFold:
                    ApplyTriFold(progress);
                    break;
                case FoldType.Envelope:
                    ApplyEnvelopeFold(progress);
                    break;
                case FoldType.Accordion:
                    ApplyAccordionFold(progress);
                    break;
                case FoldType.Roll:
                    ApplyRollFold(progress);
                    break;
            }

            // 메쉬 변형이 활성화된 경우
            if (enableMeshDeformation)
            {
                DeformMesh(progress);
            }
        }

        void ApplyHalfFold(float progress)
        {
            // 단순한 반 접기 - Y축 스케일 줄이고 회전
            float scaleY = Mathf.Lerp(1f, 0.1f, progress);
            float rotationX = Mathf.Lerp(0f, 90f, progress);

            transform.localScale = new Vector3(originalScale.x, originalScale.y * scaleY, originalScale.z);
            transform.localRotation = originalRotation * Quaternion.Euler(rotationX, 0, 0);
        }

        void ApplyTriFold(float progress)
        {
            // 3단 접기
            if (progress < 0.5f)
            {
                // 첫 번째 접기
                float firstFold = progress * 2f;
                float scaleZ = Mathf.Lerp(1f, 0.33f, firstFold);
                transform.localScale = new Vector3(originalScale.x, originalScale.y, originalScale.z * scaleZ);
            }
            else
            {
                // 두 번째 접기
                float secondFold = (progress - 0.5f) * 2f;
                float scaleX = Mathf.Lerp(1f, 0.33f, secondFold);
                transform.localScale = new Vector3(originalScale.x * scaleX, originalScale.y, originalScale.z * 0.33f);
            }
        }

        void ApplyEnvelopeFold(float progress)
        {
            // 봉투 접기 - 4모서리가 중앙으로
            float scaleMultiplier = Mathf.Lerp(1f, 0.3f, progress);
            float rotationY = Mathf.Lerp(0f, 45f, progress);

            transform.localScale = originalScale * scaleMultiplier;
            transform.localRotation = originalRotation * Quaternion.Euler(0, rotationY, 0);
        }

        void ApplyAccordionFold(float progress)
        {
            // 아코디언 접기 - Z축으로 압축
            float scaleZ = Mathf.Lerp(1f, 0.05f, progress);
            transform.localScale = new Vector3(originalScale.x, originalScale.y, originalScale.z * scaleZ);
        }

        void ApplyRollFold(float progress)
        {
            // 돌돌 말기
            float scaleX = Mathf.Lerp(1f, 0.1f, progress);
            float rotationZ = Mathf.Lerp(0f, 360f * 3f, progress); // 3바퀴 회전

            transform.localScale = new Vector3(originalScale.x * scaleX, originalScale.y, originalScale.z);
            transform.localRotation = originalRotation * Quaternion.Euler(0, 0, rotationZ);
        }

        void DeformMesh(float progress)
        {
            if (!enableMeshDeformation || originalVertices == null)
                return;

            Vector3[] deformedVertices = new Vector3[originalVertices.Length];

            for (int i = 0; i < originalVertices.Length; i++)
            {
                Vector3 vertex = originalVertices[i];

                // 접는 축에 따른 변형 적용
                deformedVertices[i] = ApplyVertexDeformation(vertex, progress);
            }

            workingMesh.vertices = deformedVertices;
            workingMesh.RecalculateNormals();
            workingMesh.RecalculateBounds();

            meshFilter.mesh = workingMesh;
        }

        Vector3 ApplyVertexDeformation(Vector3 vertex, float progress)
        {
            Vector3 deformedVertex = vertex;

            switch (foldType)
            {
                case FoldType.HalfFold:
                    // 중앙선을 기준으로 접기
                    if (vertex.z > 0)
                    {
                        float angle = Mathf.Lerp(0f, maxFoldAngle, progress) * Mathf.Deg2Rad;
                        float distance = Mathf.Abs(vertex.z);

                        deformedVertex.y += distance * Mathf.Sin(angle) * progress;
                        deformedVertex.z = distance * Mathf.Cos(angle);
                    }
                    break;

                case FoldType.Roll:
                    // 원통형으로 말기
                    float rollAngle = vertex.x * progress * Mathf.PI;
                    float radius = Mathf.Lerp(1f, bendRadius, progress);

                    deformedVertex.x = radius * Mathf.Sin(rollAngle);
                    deformedVertex.z += radius * (1f - Mathf.Cos(rollAngle));
                    break;
            }

            return deformedVertex;
        }
        #endregion

        #region Audio
        void PlayFoldSound()
        {
            if (!playFoldSound || foldSounds == null || foldSounds.Length == 0)
                return;

            AudioClip soundToPlay = foldSounds[Random.Range(0, foldSounds.Length)];

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.OnPaperFold();
            }
            else if (soundToPlay != null)
            {
                AudioSource.PlayClipAtPoint(soundToPlay, transform.position, 0.7f);
            }
        }
        #endregion

        #region Utility
        void CleanupMesh()
        {
            if (workingMesh != null)
            {
                if (Application.isPlaying)
                    Destroy(workingMesh);
                else
                    DestroyImmediate(workingMesh);
            }
        }

        public bool IsFolding() => isfolding;
        public float GetFoldProgress() => currentFoldCoroutine != null ? 1f : 0f;
        public FoldType GetCurrentFoldType() => foldType;
        #endregion

        #region Gizmos
        void OnDrawGizmosSelected()
        {
            if (!isInitialized) return;

            // 접는 축 시각화
            Gizmos.color = Color.red;
            Vector3 axisStart = transform.position - foldAxis.normalized * 2f;
            Vector3 axisEnd = transform.position + foldAxis.normalized * 2f;
            Gizmos.DrawLine(axisStart, axisEnd);

            // 접는 방향 표시
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(transform.position, transform.localScale);
        }
        #endregion

        #region Context Menu
        [ContextMenu("Test Fold")]
        void TestFold()
        {
            if (Application.isPlaying && isInitialized)
            {
                StartFolding();
            }
        }

        [ContextMenu("Reset Fold")]
        void TestReset()
        {
            if (Application.isPlaying && isInitialized)
            {
                ResetFold();
            }
        }
        #endregion
    }

    #region Enums
    public enum FoldType
    {
        HalfFold,    // 반으로 접기
        TriFold,     // 3단 접기
        Envelope,    // 봉투식 접기
        Accordion,   // 아코디언 접기
        Roll         // 돌돌 말기
    }
    #endregion
}