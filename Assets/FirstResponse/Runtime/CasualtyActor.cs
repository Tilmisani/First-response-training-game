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
        public Transform dressing;
        public float coolingAngle;
        CasualtyPose pose = (CasualtyPose)(-1);

        public void Sync(Attempt attempt, bool treatment)
        {
            var next = treatment && room == 0 ? CasualtyPose.Treatment : attempt.Pose;
            if (dressing) dressing.gameObject.SetActive(attempt.Has("cover") || attempt.Has("pressure"));
            if (room == 0)
            {
                var rotation = Quaternion.Euler(0, treatment ? -coolingAngle : 0, 0);
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, rotation, 160f * Time.deltaTime);
            }
            if (room == 2)
            {
                Vector3 position = transform.localPosition;
                position.y = Mathf.MoveTowards(position.y, attempt.ChokingUnresponsive ? .15f : 0, Time.deltaTime * .9f);
                transform.localPosition = position;
            }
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
