using UnityEngine;

namespace RPGM.Gameplay
{
    /// <summary>
    /// Triggers footsteps sounds during playback of an animation state.
    /// </summary>
    public class FootstepTimer : StateMachineBehaviour
    {
        [Range(0, 1)]
        public float leftFoot, rightFoot;
        public AudioClip[] clips;

        float lastNormalizedTime;
        int clipIndex = 0;

        override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            if (clips == null || clips.Length == 0) return;

            var t = stateInfo.normalizedTime % 1;
            if (lastNormalizedTime < leftFoot && t >= leftFoot)
            {
                PlayFootstep(animator);
            }
            if (lastNormalizedTime < rightFoot && t >= rightFoot)
            {
                PlayFootstep(animator);
            }
            lastNormalizedTime = t;
        }

        private void PlayFootstep(Animator animator)
        {
            var clip = clips[clipIndex];
            clipIndex = (clipIndex + 1) % clips.Length;
            if (clip == null) return;

            if (GameAudioManager.Instance != null)
            {
                GameAudioManager.Instance.PlaySFX(clip, 0.25f, Random.Range(0.92f, 1.08f));
            }
            else if (animator != null)
            {
                AudioSource.PlayClipAtPoint(clip, animator.transform.position, 0.25f);
            }
        }
    }
}