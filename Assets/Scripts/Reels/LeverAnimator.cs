using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Reels
{
    /// <summary>
    /// Swaps between the provided lever UP (slot-machine2.png) and lever DOWN (slot-machine3.png)
    /// sprites to deliver classic mechanical handle feedback when the player spins.
    /// </summary>
    public class LeverAnimator : MonoBehaviour
    {
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;
        [SerializeField] private float downHoldDuration = 0.28f;

        private Coroutine _pullRoutine;

        public void Configure(Image target, Sprite upSprite, Sprite downSprite)
        {
            leverImage = target;
            leverUpSprite = upSprite;
            leverDownSprite = downSprite;
            if (leverImage != null && leverUpSprite != null)
            {
                leverImage.sprite = leverUpSprite;
            }
        }

        public void PlayPullAnimation()
        {
            if (leverImage == null || leverUpSprite == null || leverDownSprite == null) return;
            if (_pullRoutine != null) StopCoroutine(_pullRoutine);
            _pullRoutine = StartCoroutine(PullRoutine());
        }

        private IEnumerator PullRoutine()
        {
            leverImage.sprite = leverDownSprite;
            yield return new WaitForSeconds(downHoldDuration);
            leverImage.sprite = leverUpSprite;
            _pullRoutine = null;
        }
    }
}
