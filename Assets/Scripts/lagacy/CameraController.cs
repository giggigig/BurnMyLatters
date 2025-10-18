using System.Collections;
using UnityEngine;

namespace BurnMyLetter
{
    public class CameraController : MonoBehaviour
    {
        [Header("Camera Positions")]
        [SerializeField] private Transform introPosition;      // 인트로 - 밤하늘 위에서
        [SerializeField] private Transform selectionPosition;  // 편지 선택 - 편지들 보이는 각도
        [SerializeField] private Transform writingPosition;    // 글쓰기 - 편지 클로즈업
        [SerializeField] private Transform burningPosition;    // 태우기 - 캠프파이어 근처

        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

        [Header("Follow Settings")]
        [SerializeField] private float followSpeed = 3f;
        [SerializeField] private Vector3 followOffset = Vector3.back * 2f;

        private Camera cam;
        private Coroutine currentMove;
        private bool isFollowing = false;
        private Transform followTarget;

        void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null)
                cam = Camera.main;
        }

        void Start()
        {
            // 기본 위치들 자동 설정 (Transform이 없을 경우)
            SetupDefaultPositions();
        }

        void Update()
        {
            // 불똥 추적 중일 때
            if (isFollowing && followTarget != null)
            {
                FollowTarget();
            }
        }

        #region Position Setup
        void SetupDefaultPositions()
        {
            if (introPosition == null)
                introPosition = CreatePosition("Intro_Cam", new Vector3(0, 8, -10), new Vector3(15, 0, 0));

            if (selectionPosition == null)
                selectionPosition = CreatePosition("Selection_Cam", new Vector3(0, 3, -8), new Vector3(10, 0, 0));

            if (writingPosition == null)
                writingPosition = CreatePosition("Writing_Cam", new Vector3(0, 2, -5), new Vector3(5, 0, 0));

            if (burningPosition == null)
                burningPosition = CreatePosition("Burning_Cam", new Vector3(0, 1, -3), new Vector3(0, 0, 0));
        }

        Transform CreatePosition(string name, Vector3 pos, Vector3 rot)
        {
            GameObject go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(rot);
            return go.transform;
        }
        #endregion

        #region Public API
        public void MoveTo(GameState gameState)
        {
            Transform targetTransform = GetPositionForState(gameState);
            if (targetTransform != null)
            {
                StopFollowing();
                MoveToPosition(targetTransform.position, targetTransform.rotation);
            }
        }

        public void FollowEmber(Transform ember)
        {
            if (ember != null)
            {
                followTarget = ember;
                isFollowing = true;
                Debug.Log("[CameraController] Started following ember");
            }
        }

        public void StopFollowing()
        {
            isFollowing = false;
            followTarget = null;
        }
        #endregion

        #region Movement
        void MoveToPosition(Vector3 targetPos, Quaternion targetRot)
        {
            if (currentMove != null)
                StopCoroutine(currentMove);

            currentMove = StartCoroutine(MoveCoroutine(targetPos, targetRot));
        }

        IEnumerator MoveCoroutine(Vector3 targetPos, Quaternion targetRot)
        {
            Vector3 startPos = transform.position;
            Quaternion startRot = transform.rotation;

            float distance = Vector3.Distance(startPos, targetPos);
            float duration = distance / moveSpeed;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = moveCurve.Evaluate(timer / duration);

                transform.position = Vector3.Lerp(startPos, targetPos, progress);
                transform.rotation = Quaternion.Lerp(startRot, targetRot, progress);

                yield return null;
            }

            transform.position = targetPos;
            transform.rotation = targetRot;

            currentMove = null;
        }

        void FollowTarget()
        {
            if (followTarget == null) return;

            Vector3 targetPos = followTarget.position + followOffset;
            Vector3 currentPos = transform.position;

            // 부드럽게 따라가기
            transform.position = Vector3.Lerp(currentPos, targetPos, followSpeed * Time.deltaTime);

            // 불똥을 바라보기
            transform.LookAt(followTarget.position);
        }
        #endregion

        #region Helper Methods
        Transform GetPositionForState(GameState state)
        {
            switch (state)
            {
                case GameState.Intro:
                    return introPosition;
                case GameState.LetterSelection:
                    return selectionPosition;
                case GameState.Writing:
                    return writingPosition;
                case GameState.Burning:
                    return burningPosition;
                case GameState.Ending:
                    return burningPosition; // 엔딩도 태우는 위치에서
                default:
                    return selectionPosition;
            }
        }
        #endregion

        #region Gizmos
        void OnDrawGizmosSelected()
        {
            // 카메라 위치들 시각화
            if (introPosition != null)
            {
                Gizmos.color = Color.blue;
                Gizmos.DrawWireCube(introPosition.position, Vector3.one);
                Gizmos.DrawRay(introPosition.position, introPosition.forward * 3f);
            }

            if (selectionPosition != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(selectionPosition.position, Vector3.one);
                Gizmos.DrawRay(selectionPosition.position, selectionPosition.forward * 3f);
            }

            if (writingPosition != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireCube(writingPosition.position, Vector3.one);
                Gizmos.DrawRay(writingPosition.position, writingPosition.forward * 3f);
            }

            if (burningPosition != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireCube(burningPosition.position, Vector3.one);
                Gizmos.DrawRay(burningPosition.position, burningPosition.forward * 3f);
            }

            // 불똥 추적 중일 때
            if (isFollowing && followTarget != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, followTarget.position);
            }
        }
        #endregion
    }
}