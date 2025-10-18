
using UnityEngine;

namespace BurnMyLetter
{
    public class ClickableObject : MonoBehaviour
    {
        [Header("Click Settings")]
        [SerializeField] private bool isClickable = true;
        [SerializeField] private string objectName = "편지지";

        [Header("Visual Feedback")]
        [SerializeField] private Material highlightMaterial;
        private Material originalMaterial;
        private Renderer objectRenderer;

        void Awake()
        {
            objectRenderer = GetComponent<Renderer>();
            if (objectRenderer != null)
                originalMaterial = objectRenderer.material;
        }

        void OnMouseEnter()
        {
            if (isClickable && highlightMaterial != null && objectRenderer != null)
            {
                objectRenderer.material = highlightMaterial;
            }
        }

        void OnMouseExit()
        {
            if (objectRenderer != null && originalMaterial != null)
            {
                objectRenderer.material = originalMaterial;
            }
        }

        void OnMouseDown()
        {
            if (isClickable)
            {
                Debug.Log($"{objectName} 클릭됨!");

                // SimpleGameManager에 클릭 알림 (더 나은 방법으로 개선 가능)
                if (SimpleGameManager.Instance != null)
                {
                    // 편지지나 깃펜 클릭 시 글쓰기 시작
                    // (SimpleGameManager에서 이미 Raycast로 처리 중)
                }
            }
        }

        public void SetClickable(bool clickable)
        {
            isClickable = clickable;
        }
    }
}