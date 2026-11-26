using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(Animator))]
    public sealed class CasualtyActor : MonoBehaviour
    {
        public int room;
        public Transform rig;
        public Transform padRight;
        public Transform padLeft;
        public Animator animator;
        public AudioSource sound;
        CasualtyPose pose = (CasualtyPose)(-1);

        public void Sync(Attempt attempt, bool treatment)
        {
            var next = treatment && room == 0 ? CasualtyPose.Treatment : attempt.Pose;
            if (next == pose) return;
            pose = next;
            animator.SetInteger("Pose", (int)pose);
            if (pose == CasualtyPose.Choking) sound.PlayOneShot(SoundBank.Get(5), .35f);
            if (pose == CasualtyPose.Controlled && room == 2) sound.PlayOneShot(SoundBank.Get(2), .45f);
        }

        public void Impact() => animator.SetTrigger("Intervention");

        public void SetPads(bool right, bool left)
        {
            if (padRight) padRight.gameObject.SetActive(right);
            if (padLeft) padLeft.gameObject.SetActive(left);
        }
    }
}
