
using UnityEngine;
using System.Collections;

namespace BurnMyLetter
{
    public class BlendShapeController : MonoBehaviour
    {
        [Header("BlendShape Settings")]
        [SerializeField] private SkinnedMeshRenderer skinnedMeshRenderer;
        [SerializeField] private float crumpleDuration = 1f;
        [SerializeField] private AnimationCurve crumpleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        void Awake()
        {
            if (skinnedMeshRenderer == null)
                skinnedMeshRenderer = GetComponent<SkinnedMeshRenderer>();
        }

        public void StartCrumple()
        {
            if (skinnedMeshRenderer != null && skinnedMeshRenderer.sharedMesh.blendShapeCount > 0)
            {
                StartCoroutine(CrumpleCoroutine());
            }
            else
            {
                Debug.LogWarning("BlendShape가 없습니다! 3D 모델에 구기기 BlendShape를 추가해주세요.");
            }
        }

        IEnumerator CrumpleCoroutine()
        {
            float timer = 0f;

            while (timer < crumpleDuration)
            {
                timer += Time.deltaTime;
                float progress = crumpleCurve.Evaluate(timer / crumpleDuration);

                // 첫 번째 BlendShape 사용 (구기기)
                skinnedMeshRenderer.SetBlendShapeWeight(0, progress * 100f);

                yield return null;
            }

            skinnedMeshRenderer.SetBlendShapeWeight(0, 100f);
        }

        public void ResetCrumple()
        {
            if (skinnedMeshRenderer != null)
                skinnedMeshRenderer.SetBlendShapeWeight(0, 0f);
        }
    }
}