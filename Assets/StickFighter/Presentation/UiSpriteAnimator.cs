using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed class UiSpriteAnimator : MonoBehaviour
    {
        [SerializeField] private Image targetImage;
        [SerializeField] private Sprite[] frames;
        [SerializeField, Min(1f)] private float fps = 10f;

        private float timer;
        private int index;

        public void Configure(Image target, Sprite[] animationFrames, float framesPerSecond = 10f)
        {
            targetImage = target;
            frames = animationFrames;
            fps = Mathf.Max(1f, framesPerSecond);
            index = 0;
            timer = 0f;
            if (targetImage != null && frames != null && frames.Length > 0 && frames[0] != null)
            {
                targetImage.sprite = frames[0];
            }
        }

        private void Update()
        {
            if (targetImage == null || frames == null || frames.Length == 0) return;
            timer += Time.unscaledDeltaTime;
            float frameDuration = 1f / Mathf.Max(1f, fps);
            if (timer >= frameDuration)
            {
                timer -= frameDuration;
                index = (index + 1) % frames.Length;
                if (frames[index] != null) targetImage.sprite = frames[index];
            }
        }
    }
}
