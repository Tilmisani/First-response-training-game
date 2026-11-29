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
        CharacterController motor;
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
            standingCamera = eyes.transform.localPosition;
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
                SetFocus(null);
                return;
            }
            if (!CloseView) standingLook = eyes.transform.localRotation;
            viewAim = Vector2.zero;
            viewBase = Quaternion.LookRotation(target.position - viewpoint.position);
            eyes.transform.SetPositionAndRotation(viewpoint.position, viewBase);
            eyes.fieldOfView = 56;
            CloseView = true;
            SetFocus(null);
        }

        internal void UpdateMarkers()
        {
            if (Game == null) return;
            foreach (var station in Game.GetComponentsInChildren<Station>(true))
                if (station.marker) station.marker.enabled = false;
            Focused = null;
        }

        public void Warp(Transform anchor)
        {
            RestoreEquipment();
            SetCloseView(null, null);
            SetFocus(null);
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
        }

        internal void RefreshFocus() => SetFocus(FindStation());

        internal Station FindStation()
        {
            Station station = null;
            if (Physics.Raycast(eyes.transform.position, eyes.transform.forward, out var hit, 3.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                station = hit.collider.GetComponentInParent<Station>();
            return station;
        }

        void SetFocus(Station station)
        {
            if (Focused == station) return;
            if (Focused) { Focused.Focus(false); if (Focused.marker) Focused.marker.enabled = false; }
            Focused = station;
            if (Focused && Game.Assisted)
            {
                if (Focused.marker) Focused.marker.enabled = true;
                Focused.Focus(true);
            }
        }

        public void Pick(Station station)
        {
            RestoreEquipment();
            if (!station.pickup) return;
            SetFocus(null);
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
