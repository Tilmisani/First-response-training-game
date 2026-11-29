using UnityEngine;

namespace FirstResponse
{
    public enum StationKind { Action, Choice, Supply, Hold, Door, Exit, Rhythm, Aed, AedControl, Report, TreatmentOption }

    public sealed class Station : MonoBehaviour
    {
        public string key;
        public StationKind kind;
        public float seconds = 3;
        public int destination;
        public Renderer marker;
        public Transform movingDoor;
        public LocalSign sign;
        public AudioSource cue;
        public Rigidbody pickup;
        public ParticleSystem water;
        public LineRenderer waterStream;
        public Transform waterImpact;
        public Transform contact;
        public Vector3 PromptPoint => marker ? marker.transform.position : transform.position;
        bool open;
        float opening;

        public void Focus(bool focused)
        {
            if (!marker) return;
            var block = new MaterialPropertyBlock();
            marker.GetPropertyBlock(block);
            block.SetColor("_Color", focused ? new Color(.95f, .81f, .30f) : new Color(.12f, .79f, .74f));
            marker.SetPropertyBlock(block);
        }

        public void Open()
        {
            if (open) return;
            open = true;
            Play(0);
        }

        void Update()
        {
            if (waterStream && waterStream.enabled)
            {
                float time = Time.time * 24;
                waterStream.SetPosition(1, new Vector3(Mathf.Sin(time) * .006f, -.12f, 0));
                waterStream.SetPosition(2, waterImpact && waterImpact.gameObject.activeSelf ? waterStream.transform.InverseTransformPoint(waterImpact.position) : new Vector3(Mathf.Sin(time + 1.5f) * .008f, -.31f, -.006f));
            }
            if (!movingDoor) return;
            opening = Mathf.MoveTowards(opening, open ? 1 : 0, Time.deltaTime * 1.5f);
            movingDoor.localRotation = Quaternion.Euler(0, -102 * Mathf.SmoothStep(0, 1, opening), 0);
        }

        void LateUpdate()
        {
            if (contact) transform.position = contact.position;
        }

        public void ResetDoor() => open = false;

        public void Play(int sound)
        {
            if (cue) cue.PlayOneShot(SoundBank.Get(sound));
        }

        public void SetWater(bool active)
        {
            if (!water || !cue) return;
            if (waterStream) waterStream.enabled = active;
            if (active)
            {
                water.Play();
                cue.clip = SoundBank.Get(3);
                cue.loop = true;
                cue.Play();
            }
            else
            {
                water.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                cue.Stop();
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if (kind == StationKind.Door && open && other.GetComponentInParent<TrainingPlayer>() != null)
                other.GetComponentInParent<TrainingPlayer>().Game.Enter(destination);
        }
    }
}
