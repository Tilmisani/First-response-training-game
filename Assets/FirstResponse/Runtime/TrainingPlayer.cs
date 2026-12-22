using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class TrainingPlayer : MonoBehaviour
    {
        public Camera eyes;
        public TrainingGame Game { get; set; }
        public Station Focused { get; private set; }
        public bool CloseView { get; private set; }
        public Transform gloveView;
        float glovesUntil;
        CharacterController motor;
        AudioSource feet;
        float walked;
        Vector3 standingCamera;
        Quaternion standingLook;
        Quaternion viewBase;
        Vector2 viewAim;
        float pitch;
        float fall;
        Station carrying;
        Vector3 rest;
        Quaternion restRotation;

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            feet = gameObject.AddComponent<AudioSource>();
            feet.playOnAwake = false;
            standingCamera = eyes.transform.localPosition;
            if (gloveView) gloveView.gameObject.SetActive(false);
        }

        public void SetCloseView(Transform viewpoint, Transform target)
        {
            if (!viewpoint || !target)
            {
                if (!CloseView) return;
                eyes.transform.localPosition = standingCamera;
                eyes.transform.localRotation = standingLook;
                CloseView = false;
                eyes.fieldOfView = 62;
                ClearFocus();
                return;
            }
            if (!CloseView) standingLook = eyes.transform.localRotation;
            viewAim = Vector2.zero;
            viewBase = Quaternion.LookRotation(target.position - viewpoint.position);
            eyes.transform.SetPositionAndRotation(viewpoint.position, viewBase);
            eyes.fieldOfView = 56;
            CloseView = true;
            ClearFocus();
        }

        public bool FirstPersonGlovesVisible => gloveView && gloveView.gameObject.activeSelf;

        public void ShowGloves()
        {
            glovesUntil = Time.unscaledTime + 1.55f;
            if (gloveView) gloveView.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (gloveView && gloveView.gameObject.activeSelf && (CloseView || Time.unscaledTime > glovesUntil))
                gloveView.gameObject.SetActive(false);
        }

        internal void ClearFocus() => Focused = null;

        public void Warp(Transform anchor)
        {
            RestoreEquipment();
            if (gloveView) gloveView.gameObject.SetActive(false);
            SetCloseView(null, null);
            ClearFocus();
            motor.enabled = false;
            transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            motor.enabled = true;
            pitch = fall = 0;
            eyes.transform.localRotation = Quaternion.identity;
        }

        public void Tick(float sensitivity)
        {
            if (CloseView)
            {
                viewAim.x = Mathf.Clamp(viewAim.x + Input.GetAxisRaw("Mouse X") * sensitivity, -24, 24);
                viewAim.y = Mathf.Clamp(viewAim.y - Input.GetAxisRaw("Mouse Y") * sensitivity, -24, 24);
                eyes.transform.rotation = viewBase * Quaternion.Euler(viewAim.y, viewAim.x, 0);
                RefreshFocus();
                return;
            }
            transform.Rotate(0, Input.GetAxisRaw("Mouse X") * sensitivity, 0);
            pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sensitivity, -77, 77);
            eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            var move = Vector3.ClampMagnitude(new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical")), 1);
            Move(move, Time.deltaTime);
            RefreshFocus();
        }

        internal void Move(Vector3 move, float seconds)
        {
            fall = motor.isGrounded && fall < 0 ? -2f : fall - 20f * seconds;
            motor.Move((transform.TransformDirection(move) * 3.5f + Vector3.up * fall) * seconds);
            if (!motor.isGrounded) return;
            walked += move.magnitude * 3.5f * seconds;
            if (walked < 1.9f) return;
            walked = 0;
            feet.pitch = UnityEngine.Random.Range(.9f, 1.1f);
            feet.PlayOneShot(SoundBank.Get(9), .25f);
        }

        internal void RefreshFocus() => Focused = FindStation();

        internal Station FindStation() => FindStation(new Ray(eyes.transform.position, eyes.transform.forward));

        internal Station FindStation(Ray ray)
        {
            Station station = null;
            if (Physics.Raycast(ray, out var hit, 3.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                station = hit.collider.GetComponentInParent<Station>();
            return station;
        }

        public void Pick(Station station)
        {
            RestoreEquipment();
            if (!station.pickup) return;
            ClearFocus();
            carrying = station;
            rest = station.pickup.position;
            restRotation = station.pickup.rotation;
            station.pickup.gameObject.layer = 2;
            station.pickup.isKinematic = true;
            station.pickup.detectCollisions = false;
        }

        void FixedUpdate()
        {
            if (!carrying) return;
            var target = eyes.transform;
            carrying.pickup.MovePosition(target.TransformPoint(.30f, -.29f, .62f));
            carrying.pickup.MoveRotation(target.rotation);
        }

        public void RestoreEquipment()
        {
            if (!carrying) return;
            carrying.gameObject.layer = 0;
            carrying.pickup.position = rest;
            carrying.pickup.rotation = restRotation;
            carrying.pickup.detectCollisions = true;
            carrying.pickup.isKinematic = false;
            carrying = null;
        }
    }
}
