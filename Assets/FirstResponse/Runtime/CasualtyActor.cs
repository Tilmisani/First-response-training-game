using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(Animator))]
    public sealed class CasualtyActor : MonoBehaviour
    {
        public int room;
        public Transform rig, padRight, padLeft, dressing;
        public Animator animator;
        public AudioSource sound;
        public Transform observationView, observationTarget, treatmentView;
        public Transform sternum, placementOutline, rescuerHands;
        public Transform upperArm, forearm, wrist, injuryContact;
        public Transform coolingTarget, coolingFeet, waterImpact;
        public ParticleSystem splashes, bleeding;
        public GameObject consequenceProp;
        public Renderer injuryRenderer;
        public Station assessment, coolingStation;
        public CasualtyModel model;
        public bool CoolingContact { get; private set; }
        public bool Preview { get; private set; }

        CasualtyPose pose = (CasualtyPose)(-1);
        Vector3 standingPosition;
        Quaternion standingRotation;
        bool cooling;
        float compressionTime = -10;
        MaterialPropertyBlock woundBlock;
        Vector3 handsRest;

        void Awake()
        {
            standingPosition = transform.localPosition;
            standingRotation = transform.localRotation;
            if (rescuerHands) handsRest = rescuerHands.localPosition;
        }

        public void Prepare(Attempt attempt)
        {
            transform.localPosition = standingPosition;
            transform.localRotation = standingRotation;
            cooling = false;
            CoolingContact = false;
            pose = (CasualtyPose)(-1);
            Sync(attempt, null);
            animator.Play(attempt.Pose.ToString(), 0, 0);
            animator.Update(0);
            if (model) model.Apply();
        }

        public void Sync(Attempt attempt, string treatment)
        {
            cooling = room == 0 && treatment == "cool";
            bool pressure = room == 1 && treatment == "pressure";
            bool woundCovered = attempt.Has("cover") || attempt.Has("pressure");
            var next = cooling || pressure ? CasualtyPose.Treatment : attempt.Pose;
            if (dressing) dressing.gameObject.SetActive(!Preview && (woundCovered || pressure));
            if (bleeding)
            {
                var emission = bleeding.emission;
                emission.rateOverTime = Preview ? 6f : woundCovered ? 0 : pressure ? .35f : 4.2f + attempt.Condition.Stage;
                if (!bleeding.isPlaying && (!woundCovered || Preview)) bleeding.Play();
            }
            if (injuryRenderer)
            {
                woundBlock ??= new MaterialPropertyBlock();
                injuryRenderer.GetPropertyBlock(woundBlock);
                woundBlock.SetColor("_Color", Color.Lerp(new Color(.48f, .15f, .13f), new Color(.63f, .19f, .15f),
                    Preview ? .83f : attempt.Condition.Stage * .2f));
                injuryRenderer.SetPropertyBlock(woundBlock);
            }
            if (room == 0)
            {
                Vector3 target = cooling && coolingFeet ? transform.parent.InverseTransformPoint(coolingFeet.position) : standingPosition;
                Quaternion rotation = cooling && coolingFeet ? Quaternion.Inverse(transform.parent.rotation) * coolingFeet.rotation : standingRotation;
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, Time.deltaTime * .9f);
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, rotation, Time.deltaTime * 200);
            }
            if (room == 2)
            {
                Vector3 position = transform.localPosition;
                position.y = Mathf.MoveTowards(position.y, attempt.ChokingUnresponsive ? .15f : standingPosition.y, Time.deltaTime * .9f);
                transform.localPosition = position;
            }
            animator.SetFloat("Distress", attempt.Condition.Stage);
            if (next == pose) return;
            pose = next;
            animator.SetInteger("Pose", (int)pose);
            if (pose == CasualtyPose.Choking) sound.PlayOneShot(SoundBank.Get(5), .35f);
            if (pose == CasualtyPose.Controlled && room == 2) sound.PlayOneShot(SoundBank.Get(2), .45f);
        }

        void LateUpdate()
        {
            if (model) model.Apply();
            CoolingContact = false;
            if (cooling && coolingTarget && upperArm && forearm && wrist && injuryContact)
            {
                AlignForearm();
                CoolingContact = Vector3.Distance(injuryContact.position, coolingTarget.position) < .075f;
            }
            if (waterImpact)
            {
                if (CoolingContact) waterImpact.position = injuryContact.position;
                waterImpact.gameObject.SetActive(CoolingContact);
            }
            if (splashes)
            {
                var emission = splashes.emission;
                emission.enabled = CoolingContact;
            }
            if (rescuerHands && rescuerHands.gameObject.activeSelf)
            {
                float age = Mathf.Clamp01((Time.unscaledTime - compressionTime) / .25f);
                rescuerHands.localPosition = handsRest + Vector3.down * (Mathf.Sin(age * Mathf.PI) * .042f);
            }
        }

        void AlignForearm()
        {
            Vector3 origin = upperArm.position;
            float upperLength = Vector3.Distance(origin, forearm.position);
            float lowerLength = Vector3.Distance(forearm.position, wrist.position);
            Vector3 desired = coolingTarget.position - injuryContact.position + wrist.position;
            // Both passes recompute the wrist offset from the actual skin contact point.
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 direction = (desired - origin).normalized;
                float reach = Mathf.Clamp(Vector3.Distance(origin, desired), .06f, upperLength + lowerLength - .009f);
                var bend = Vector3.ProjectOnPlane(Vector3.down, direction).normalized;
                if (bend.sqrMagnitude < .1f) bend = Vector3.ProjectOnPlane(transform.right, direction).normalized;
                float along = (upperLength * upperLength + reach * reach - lowerLength * lowerLength) / (2 * reach);
                Vector3 elbow = origin + direction * along + bend * Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
                upperArm.rotation = Quaternion.FromToRotation(forearm.position - origin, elbow - origin) * upperArm.rotation;
                forearm.rotation = Quaternion.FromToRotation(wrist.position - forearm.position, desired - forearm.position) * forearm.rotation;
                desired = coolingTarget.position - injuryContact.position + wrist.position;
            }
        }

        public void Impact()
        {
            compressionTime = Time.unscaledTime;
            animator.SetTrigger("Intervention");
        }

        public void SetPreview(bool active)
        {
            Preview = active;
            if (consequenceProp) consequenceProp.SetActive(active);
            if (active) Impact();
        }

        public bool OnSternum(Ray aim)
        {
            if (!sternum || !new Plane(sternum.up, sternum.position).Raycast(aim, out float depth) || depth > 2f) return false;
            Vector3 point = sternum.InverseTransformPoint(aim.GetPoint(depth));
            return Mathf.Abs(point.x) < .075f && Mathf.Abs(point.z) < .090f;
        }

        public void SetHands(bool visible)
        {
            if (rescuerHands) rescuerHands.gameObject.SetActive(visible);
        }

        public void SetPlacementOutline(bool visible)
        {
            if (placementOutline) placementOutline.gameObject.SetActive(visible);
        }

        public void SetPads(bool right, bool left)
        {
            if (padRight) padRight.gameObject.SetActive(right);
            if (padLeft) padLeft.gameObject.SetActive(left);
        }
    }
}
