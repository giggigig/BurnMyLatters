using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BurnMyLetter
{
    public class LetterRenderer : MonoBehaviour
    {
        [Header("Render Settings")]
        [SerializeField] private int textureWidth = 512;
        [SerializeField] private int textureHeight = 512;
        [SerializeField] private LayerMask renderLayer = 31; // UI 전용 레이어

        [Header("Text Settings")]
        [SerializeField] private TMP_FontAsset defaultFont;
        [SerializeField] private TMP_FontAsset[] emotionFonts = new TMP_FontAsset[4];
        [SerializeField] private float fontSize = 24f;
        [SerializeField] private float lineSpacing = 1.2f;

        [Header("Style Settings")]
        [SerializeField]
        private Color[] emotionColors = {
            new Color(0.6f, 0.8f, 1f, 1f),    // Sadness - 연한 파랑
            new Color(1f, 0.6f, 0.6f, 1f),    // Anger - 연한 빨강  
            new Color(0.8f, 0.8f, 0.8f, 1f),  // Anxiety - 회색
            new Color(0.2f, 0.2f, 0.2f, 1f)   // General - 검정
        };

        [Header("Letter Paper Settings")]
        [SerializeField] private Color paperColor = new Color(1f, 0.95f, 0.9f, 1f); // 편지지 색
        [SerializeField] private Texture2D paperTexture; // 편지지 질감

        // Private fields
        private Camera renderCamera;
        private Canvas textCanvas;
        private GameObject canvasObject;
        private RenderTexture renderTexture;
        private bool isInitialized = false;

        void Awake()
        {
            InitializeRenderer();
        }

        void OnDestroy()
        {
            CleanupResources();
        }

        #region Initialization
        void InitializeRenderer()
        {
            CreateRenderCamera();
            CreateTextCanvas();
            CreateRenderTexture();

            isInitialized = true;
            Debug.Log("[LetterRenderer] Renderer initialized successfully");
        }

        void CreateRenderCamera()
        {
            // 렌더 카메라 생성
            GameObject cameraObj = new GameObject("Letter_RenderCamera");
            cameraObj.transform.SetParent(transform);

            renderCamera = cameraObj.AddComponent<Camera>();
            renderCamera.orthographic = true;
            renderCamera.orthographicSize = 2f;
            renderCamera.nearClipPlane = 0.1f;
            renderCamera.farClipPlane = 10f;
            renderCamera.clearFlags = CameraClearFlags.SolidColor;
            renderCamera.backgroundColor = paperColor;
            renderCamera.cullingMask = 1 << renderLayer;
            renderCamera.enabled = false; // 수동으로만 렌더링

            // 카메라 위치 설정 (캔버스를 정면에서 찍도록)
            cameraObj.transform.position = new Vector3(0, 0, -5);
            cameraObj.transform.rotation = Quaternion.identity;
        }

        void CreateTextCanvas()
        {
            // 텍스트 렌더링용 캔버스 생성
            canvasObject = new GameObject("Letter_TextCanvas");
            canvasObject.transform.SetParent(transform);
            canvasObject.layer = renderLayer;

            textCanvas = canvasObject.AddComponent<Canvas>();
            textCanvas.renderMode = RenderMode.WorldSpace;
            textCanvas.worldCamera = renderCamera;
            textCanvas.sortingOrder = 0;

            // 캔버스 크기 설정
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(4, 4); // 월드 스페이스 크기
            canvasRect.position = Vector3.zero;

            // CanvasScaler 추가 (선택사항)
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            // GraphicRaycaster 추가 (UI 이벤트용, 필요시)
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        void CreateRenderTexture()
        {
            renderTexture = new RenderTexture(textureWidth, textureHeight, 0, RenderTextureFormat.ARGB32);
            renderTexture.name = "Letter_RenderTexture";
            renderTexture.Create();

            renderCamera.targetTexture = renderTexture;
        }
        #endregion

        #region Public API
        public void BakeTextToLetter(string text, EmotionType emotion, GameObject letterObject)
        {
            if (!isInitialized)
            {
                Debug.LogError("[LetterRenderer] Renderer not initialized!");
                return;
            }

            if (string.IsNullOrEmpty(text) || letterObject == null)
            {
                Debug.LogWarning("[LetterRenderer] Invalid parameters for baking");
                return;
            }

            StartCoroutine(BakeTextCoroutine(text, emotion, letterObject));
        }

        public Texture2D CreateTextTexture(string text, EmotionType emotion)
        {
            if (!isInitialized) return null;

            CreateTextUI(text, emotion);
            RenderToTexture();
            return ConvertToTexture2D(renderTexture);
        }
        #endregion

        #region Text Rendering
        IEnumerator BakeTextCoroutine(string text, EmotionType emotion, GameObject letterObject)
        {
            Debug.Log($"[LetterRenderer] Baking text: '{text.Substring(0, Mathf.Min(20, text.Length))}...' with emotion: {emotion}");

            // 1. 텍스트 UI 생성
            CreateTextUI(text, emotion);

            // 한 프레임 대기 (UI 레이아웃 완료 대기)
            yield return null;

            // 2. 렌더링 실행
            RenderToTexture();

            // 3. Texture2D로 변환
            Texture2D textTexture = ConvertToTexture2D(renderTexture);

            // 4. 편지 오브젝트에 적용
            ApplyTextureToLetter(textTexture, letterObject);

            // 5. 임시 UI 정리
            ClearTextUI();

            Debug.Log("[LetterRenderer] Text baking completed successfully");
        }

        void CreateTextUI(string text, EmotionType emotion)
        {
            // 기존 텍스트 UI 정리
            ClearTextUI();

            // 편지지 배경 생성 (선택사항)
            if (paperTexture != null)
            {
                CreatePaperBackground();
            }

            // 메인 텍스트 오브젝트 생성
            GameObject textObj = new GameObject("Letter_Text");
            textObj.transform.SetParent(textCanvas.transform, false);
            textObj.layer = renderLayer;

            // TextMeshPro 컴포넌트 추가
            TextMeshProUGUI textComponent = textObj.AddComponent<TextMeshProUGUI>();

            // 텍스트 설정
            textComponent.text = text;
            textComponent.font = GetFontForEmotion(emotion);
            textComponent.fontSize = fontSize;
            textComponent.color = emotionColors[(int)emotion];
            textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.lineSpacing = lineSpacing;
            textComponent.enableWordWrapping = true;
            textComponent.overflowMode = TextOverflowModes.Overflow;

            // RectTransform 설정
            RectTransform textRect = textComponent.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.sizeDelta = Vector2.zero;
            textRect.anchoredPosition = Vector2.zero;

            // 여백 설정 (편지지 느낌)
            textRect.offsetMin = new Vector2(50, 50);   // 왼쪽, 아래 여백
            textRect.offsetMax = new Vector2(-50, -50); // 오른쪽, 위 여백
        }

        void CreatePaperBackground()
        {
            GameObject bgObj = new GameObject("Letter_Background");
            bgObj.transform.SetParent(textCanvas.transform, false);
            bgObj.layer = renderLayer;

            Image bgImage = bgObj.AddComponent<Image>();
            bgImage.sprite = Sprite.Create(paperTexture,
                new Rect(0, 0, paperTexture.width, paperTexture.height),
                Vector2.one * 0.5f);
            bgImage.color = paperColor;

            RectTransform bgRect = bgImage.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.sizeDelta = Vector2.zero;
            bgRect.anchoredPosition = Vector2.zero;
        }

        void RenderToTexture()
        {
            // 렌더 타겟 설정 및 렌더링 실행
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = renderTexture;

            renderCamera.Render();

            RenderTexture.active = previous;
        }

        Texture2D ConvertToTexture2D(RenderTexture rt)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D texture = new Texture2D(rt.width, rt.height, TextureFormat.ARGB32, false);
            texture.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            texture.Apply();

            RenderTexture.active = previous;

            return texture;
        }

        void ApplyTextureToLetter(Texture2D textTexture, GameObject letterObject)
        {
            Renderer letterRenderer = letterObject.GetComponent<Renderer>();
            if (letterRenderer == null)
            {
                Debug.LogError("[LetterRenderer] Letter object has no Renderer component!");
                return;
            }

            // 기존 Material 복사 (원본 보존)
            Material letterMaterial = new Material(letterRenderer.material);
            letterMaterial.name = "Letter_Material_WithText";

            // 텍스트 텍스처 적용
            letterMaterial.mainTexture = textTexture;

            // 편지지 색상 적용
            if (letterMaterial.HasProperty("_Color"))
                letterMaterial.color = paperColor;

            letterRenderer.material = letterMaterial;
        }

        void ClearTextUI()
        {
            // 캔버스의 모든 자식 오브젝트 제거
            foreach (Transform child in textCanvas.transform)
            {
                DestroyImmediate(child.gameObject);
            }
        }
        #endregion

        #region Helper Methods
        TMP_FontAsset GetFontForEmotion(EmotionType emotion)
        {
            int emotionIndex = (int)emotion;

            if (emotionIndex < emotionFonts.Length && emotionFonts[emotionIndex] != null)
                return emotionFonts[emotionIndex];

            return defaultFont != null ? defaultFont : Resources.GetBuiltinResource<TMP_FontAsset>("LegacyRuntime.fontsettings");
        }

        public void SetEmotionColor(EmotionType emotion, Color color)
        {
            int index = (int)emotion;
            if (index >= 0 && index < emotionColors.Length)
                emotionColors[index] = color;
        }

        public void SetEmotionFont(EmotionType emotion, TMP_FontAsset font)
        {
            int index = (int)emotion;
            if (index >= 0 && index < emotionFonts.Length)
                emotionFonts[index] = font;
        }
        #endregion

        #region Cleanup
        void CleanupResources()
        {
            if (renderTexture != null)
            {
                renderTexture.Release();
                DestroyImmediate(renderTexture);
            }

            if (canvasObject != null)
                DestroyImmediate(canvasObject);

            if (renderCamera != null)
                DestroyImmediate(renderCamera.gameObject);

            Debug.Log("[LetterRenderer] Resources cleaned up");
        }

        public void ForceCleanup()
        {
            CleanupResources();
        }
        #endregion

        #region Debug & Utility
        [ContextMenu("Test Render")]
        void TestRender()
        {
            if (!Application.isPlaying) return;

            string testText = "안녕하세요\n테스트 편지입니다\n마음이 많이 아파요";
            Texture2D result = CreateTextTexture(testText, EmotionType.Sadness);

            if (result != null)
            {
                // 테스트용으로 파일 저장 (에디터에서만)
#if UNITY_EDITOR
                byte[] bytes = result.EncodeToPNG();
                System.IO.File.WriteAllBytes(Application.dataPath + "/test_letter.png", bytes);
                Debug.Log("[LetterRenderer] Test render saved as test_letter.png");
#endif
            }
        }

        public Vector2 GetTextureSize()
        {
            return new Vector2(textureWidth, textureHeight);
        }

        public bool IsReady()
        {
            return isInitialized && renderCamera != null && textCanvas != null && renderTexture != null;
        }
        #endregion

        #region Gizmos
        void OnDrawGizmosSelected()
        {
            if (renderCamera != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(renderCamera.transform.position + Vector3.forward * 2.5f, new Vector3(4, 4, 5));

                Gizmos.color = Color.green;
                Gizmos.DrawRay(renderCamera.transform.position, renderCamera.transform.forward * 5f);
            }
        }
        #endregion
    }
}