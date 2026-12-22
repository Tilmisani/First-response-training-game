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
        public Renderer woundDecal;
        // Anaphylaxis: skinned wheal overlays on the neck and forearms, the face whose lips and
        // eyelids swell (a blend shape) and the flushing overlay that swells with it.
        public Renderer[] hives;
        public SkinnedMeshRenderer face, flush;
        public int swellingShape = -1;
        float allergy = .85f;
        MaterialPropertyBlock allergyBlock;
        public float Allergy => allergy;
        public Transform bloodPool;
        float wet, poolSize;
        public float Wetness => wet;
        MaterialPropertyBlock decalBlock;
        public GameObject consequenceProp;
        public GameObject[] jewelry;
        public GameObject removedJewelry;
        public SkinSurface bodySurface;
        public Transform breathingContact, shoulderContact, hipContact, backContact, thrustContact, woundView, pressureHands;
        public SkinnedMeshRenderer removableShirt, shoes;
        // Electric shock room: after the power is off, clean cool water poured slowly over the electrical burn.
        public Transform pourJug;
        public LineRenderer pourStream;
        // Anaphylaxis room: the outer mid-thigh injection site and the pen shown there and after use.
        public Transform thighContact;
        public GameObject injectorAtThigh, usedInjector;
        // Choking: the responder's hand shown briefly at each back blow and abdominal thrust.
        public GameObject backBlowHand, thrustHands;
        HandSkin[] handSkins;
        int seenBlows, seenThrusts;
        float strikeUntil;
        bool strikeIsThrust;
        float nextCough;
        bool activeCase;
        bool restingOnFloor;
        AudioSource airwaySound;
        AudioSource wheezeSound;
        public bool Wheezing => wheezeSound && wheezeSound.isPlaying;
        public Station assessment, coolingStation;
        public CasualtyModel model;
        public bool CoolingContact { get; private set; }
        public bool Preview { get; private set; }

        CasualtyPose pose = (CasualtyPose)(-1);
        Vector3 standingPosition;
        Quaternion standingRotation;
        bool cooling;
        float compressionTime = -10;
        Vector3 handsRest;
        float nextGasp;
        bool gasping;

        void Awake()
        {
            standingPosition = transform.localPosition;
            airwaySound = gameObject.AddComponent<AudioSource>();
            airwaySound.playOnAwake = false;
            airwaySound.spatialBlend = 0;
            airwaySound.volume = .42f;
            if (room == 6)
            {
                // Audible wheeze in the room until adrenaline has been given.
                wheezeSound = gameObject.AddComponent<AudioSource>();
                wheezeSound.playOnAwake = false;
                wheezeSound.loop = true;
                wheezeSound.clip = SoundBank.Load("Wheeze");
                wheezeSound.spatialBlend = 1;
                wheezeSound.minDistance = .8f;
                wheezeSound.maxDistance = 9;
                wheezeSound.volume = .55f;
            }
            if (pourJug)
            {
                var pour = pourJug.gameObject.AddComponent<AudioSource>();
                pour.clip = SoundBank.Load("RinseWater");
                pour.loop = true;
                pour.playOnAwake = true;   // plays whenever the water is shown running over the hand
                // A soft stream on skin, placed at the hand and a few dB under the kitchen tap.
                pour.spatialBlend = 1;
                pour.rolloffMode = AudioRolloffMode.Linear;
                pour.minDistance = .6f;
                pour.maxDistance = 6;
                pour.dopplerLevel = 0;
                pour.volume = .45f;
            }
            standingRotation = transform.localRotation;
            if (rescuerHands) handsRest = rescuerHands.localPosition;
            var skins = new System.Collections.Generic.List<HandSkin>(GetComponentsInChildren<HandSkin>(true));
            if (pourJug) skins.AddRange(pourJug.GetComponentsInChildren<HandSkin>(true));
            handSkins = skins.ToArray();
        }

        public void Prepare(Attempt attempt)
        {
            activeCase = true;
            transform.localPosition = standingPosition;
            transform.localRotation = standingRotation;
            SetChestExposed(false);
            cooling = false;
            CoolingContact = false;
            nextGasp = Time.time + 2.5f;
            nextCough = Time.time + 3f;
            pose = (CasualtyPose)(-1);
            seenBlows = seenThrusts = 0;
            wet = poolSize = 0;
            allergy = .85f;
            if (bloodPool) bloodPool.gameObject.SetActive(false);
            strikeUntil = 0;
            Sync(attempt, null);
            animator.Play(attempt.Pose.ToString(), 0, 0);
            animator.Update(0);
            if (model) model.Apply();
            if (bodySurface) bodySurface.Align();
        }

        public void Sync(Attempt attempt, string treatment)
        {
            cooling = room == 0 && treatment == "cool";
            bool pressure = room == 1 && treatment == "pressure";
            restingOnFloor = (room >= 3 && room != 6) || attempt.ChokingUnresponsive || (room == 6 && attempt.Has("position"));
            if (pourJug) pourJug.gameObject.SetActive(room == 5 && treatment == "rinse");
            if (injectorAtThigh) injectorAtThigh.SetActive(attempt.Has("autoThigh") && !attempt.Has("autoTime"));
            if (usedInjector) usedInjector.SetActive(attempt.Has("autoTime"));
            // Hoarse coughing and wheeze continue until adrenaline has been given.
            bool wheezing = room == 6 && activeCase && !attempt.Has("autoHold");
            if (wheezeSound && wheezing != wheezeSound.isPlaying)
            {
                if (wheezing) wheezeSound.Play(); else wheezeSound.Stop();
            }
            if (wheezing && Time.time >= nextCough)
            {
                sound.PlayOneShot(SoundBank.Get(5), .22f);
                nextCough = Time.time + Random.Range(6f, 9f);
            }
            if (pressureHands) pressureHands.gameObject.SetActive(pressure);
            if (handSkins != null) foreach (var hand in handSkins) hand.Wear(attempt.GlovesWorn);
            if (attempt.Blows != seenBlows || attempt.Thrusts != seenThrusts)
            {
                strikeIsThrust = attempt.Thrusts != seenThrusts;
                if (attempt.Blows > seenBlows || attempt.Thrusts > seenThrusts) strikeUntil = Time.time + .8f;
                seenBlows = attempt.Blows;
                seenThrusts = attempt.Thrusts;
            }
            bool striking = activeCase && Time.time < strikeUntil;
            if (backBlowHand) backBlowHand.SetActive(striking && !strikeIsThrust);
            if (thrustHands) thrustHands.SetActive(striking && strikeIsThrust);
            bool woundCovered = attempt.Has("cover") || attempt.Has("pressure");
            var next = cooling || pressure ? CasualtyPose.Treatment : attempt.Pose;
            if (dressing) dressing.gameObject.SetActive(!Preview && (woundCovered || pressure));
            if (jewelry != null && jewelry.Length > 0)
            {
                // Worn on the wrist until the player removes it, then shown in the dish on the island.
                bool removed = attempt.Has("jewelry");
                foreach (var item in jewelry) if (item) item.SetActive(!removed);
                if (removedJewelry) removedJewelry.SetActive(removed);
            }
            if (bleeding)
            {
                var emission = bleeding.emission;
                emission.rateOverTime = Preview ? 6f : woundCovered ? 0 : pressure ? .35f : 4.2f + attempt.Condition.Stage;
                if (!bleeding.isPlaying && (!woundCovered || Preview)) bleeding.Play();
            }
            if (bloodPool)
            {
                // Uncontrolled bleeding collects under the arm; it stops growing once pressure or a dressing is on.
                bool flowing = activeCase && !Preview && room == 1 && !woundCovered && !pressure;
                if (flowing && poolSize == 0 && injuryContact)
                    bloodPool.position = new Vector3(injuryContact.position.x, transform.parent.position.y + .003f, injuryContact.position.z);
                if (flowing) poolSize = Mathf.Min(1, poolSize + Time.deltaTime / 75f);
                bloodPool.gameObject.SetActive(poolSize > 0);
                bloodPool.localScale = Vector3.one * Mathf.Lerp(.05f, .46f, Mathf.Sqrt(poolSize));
            }
            if (face && swellingShape >= 0)
            {
                // Swelling, hives and flushing worsen while adrenaline is delayed and settle after it.
                bool given = attempt.Has("autoHold");
                float target = given ? .3f : Mathf.Lerp(.85f, 1f, Mathf.Clamp01(attempt.Condition.Stage / 2f));
                allergy = Mathf.MoveTowards(allergy, target, Time.deltaTime * (given ? .045f : .1f));
                face.SetBlendShapeWeight(swellingShape, allergy * 100);
                if (flush) flush.SetBlendShapeWeight(0, allergy * 100);
                allergyBlock ??= new MaterialPropertyBlock();
                if (hives != null)
                    foreach (var patch in hives)
                    {
                        if (!patch) continue;
                        patch.GetPropertyBlock(allergyBlock);
                        allergyBlock.SetFloat("_Amount", Mathf.Lerp(.25f, 1, allergy));
                        patch.SetPropertyBlock(allergyBlock);
                    }
                if (flush)
                {
                    flush.GetPropertyBlock(allergyBlock);
                    allergyBlock.SetFloat("_Amount", Mathf.Lerp(.15f, 1, allergy));
                    flush.SetPropertyBlock(allergyBlock);
                }
            }
            if (woundDecal && room == 0)
            {
                // Cooled skin stays visibly wet for a while after it leaves the stream.
                wet = CoolingContact ? Mathf.Min(1, wet + Time.deltaTime * 1.5f) : Mathf.Max(0, wet - Time.deltaTime * .04f);
                decalBlock ??= new MaterialPropertyBlock();
                woundDecal.GetPropertyBlock(decalBlock);
                decalBlock.SetFloat("_Wet", wet);
                woundDecal.SetPropertyBlock(decalBlock);
            }
            if (room == 0)
            {
                Vector3 target = cooling && coolingFeet ? transform.parent.InverseTransformPoint(coolingFeet.position) : standingPosition;
                Quaternion rotation = cooling && coolingFeet ? Quaternion.Inverse(transform.parent.rotation) * coolingFeet.rotation : standingRotation;
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, Time.deltaTime * .9f);
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation, rotation, Time.deltaTime * 200);
            }
            if (room == 2 && !restingOnFloor)
            {
                Vector3 position = transform.localPosition;
                position.y = Mathf.MoveTowards(position.y, standingPosition.y, Time.deltaTime * .9f);
                transform.localPosition = position;
            }
            animator.SetFloat("Distress", attempt.Condition.Stage);
            // Occasional audible agonal gasps keep the arrest cue present until compressions begin.
            // The clip holds two different slow gasps 7.2 s apart; the next pair follows 8.8 to 10.3 s later.
            if (room == 4 && activeCase && !attempt.Has("cpr") && Time.time >= nextGasp && !airwaySound.isPlaying)
            {
                var gasps = SoundBank.Breathing(false);
                sound.PlayOneShot(gasps, .5f);
                gasping = true;
                nextGasp = Time.time + gasps.length + Random.Range(0f, 1.5f);
            }
            // Gasping stops once compressions start.
            if (gasping && (attempt.Has("cpr") || !activeCase)) StopGasps();
            if (next == pose) return;
            pose = next;
            animator.SetInteger("Pose", (int)pose);
            if (pose == CasualtyPose.Choking) sound.PlayOneShot(SoundBank.Get(5), .35f);
            // The obstruction clears with a forceful cough.
            if (pose == CasualtyPose.Controlled && room == 2) sound.PlayOneShot(SoundBank.Get(5), .5f);
        }

        void LateUpdate()
        {
            if (!activeCase) return;
            if (model) model.Apply();
            LookAtPlayer();
            if (bodySurface)
            {
                bodySurface.Align();
                if (restingOnFloor)
                {
                    float floor = transform.parent.position.y + (room == 2 ? .004f : room == 3 ? .017f : room == 6 ? .012f : .031f);
                    float current = bodySurface.LowestPoint(shoes);
                    transform.position += Vector3.up * Mathf.Clamp(floor - current, -Time.deltaTime * 1.7f, Time.deltaTime * 1.7f);
                }
            }
            CoolingContact = false;
            if (cooling && coolingTarget && upperArm && forearm && wrist && injuryContact)
            {
                AlignForearm();
                if (bodySurface) bodySurface.Align();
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
            if (pourJug && pourJug.gameObject.activeSelf && injuryContact)
            {
                // The jug hovers above the hand and its stream lands on the burn.
                pourJug.position = injuryContact.position + Vector3.up * .26f + transform.parent.right * .05f;
                pourJug.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.parent.forward, Vector3.up), Vector3.up) * Quaternion.Euler(0, 0, 62);
                if (pourStream)
                {
                    Vector3 lip = pourJug.TransformPoint(new Vector3(0, .09f, .06f));
                    float wobble = Mathf.Sin(Time.time * 23) * .004f;
                    pourStream.SetPosition(0, lip);
                    pourStream.SetPosition(1, Vector3.Lerp(lip, injuryContact.position, .5f) + Vector3.right * wobble);
                    pourStream.SetPosition(2, injuryContact.position + Vector3.up * .006f);
                }
            }
            if (pressureHands && pressureHands.gameObject.activeSelf)
                TurnHandsTowardCasualty(pressureHands, injuryContact, woundView);
            if (rescuerHands && rescuerHands.gameObject.activeSelf)
            {
                float age = Mathf.Clamp01((Time.unscaledTime - compressionTime) / .25f);
                rescuerHands.localPosition = handsRest + Vector3.down * (Mathf.Sin(age * Mathf.PI) * .014f);
                TurnHandsTowardCasualty(rescuerHands, sternum, treatmentView);
            }
        }

        Transform headBone;
        Quaternion look = Quaternion.identity;

        // A casualty who is awake turns their head to whoever is helping, up to 40 degrees.
        void LookAtPlayer()
        {
            var view = Camera.main;
            if (!view || !model || room is 3 or 4 or 5 || restingOnFloor) { look = Quaternion.identity; return; }
            if (!headBone) headBone = System.Array.Find(model.joints, joint => joint.skin && joint.skin.name == "head").skin;
            if (!headBone) return;
            Vector3 forward = -rig.forward, toPlayer = view.transform.position - headBone.position;
            var wanted = Vector3.Angle(forward, toPlayer) > 100 ? Quaternion.identity :
                Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(forward, toPlayer), 40);
            look = Quaternion.Slerp(look, wanted, Time.deltaTime * 3);
            headBone.rotation = look * headBone.rotation;
        }

        static void TurnHandsTowardCasualty(Transform hands, Transform contact, Transform viewpoint)
        {
            Vector3 inward = Vector3.ProjectOnPlane(contact.position - viewpoint.position, contact.up);
            if (inward.sqrMagnitude > .0001f) hands.rotation = Quaternion.LookRotation(inward, contact.up);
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

        public void SetPreview(bool active, bool toothpaste = false)
        {
            Preview = active;
            if (consequenceProp) consequenceProp.SetActive(active && toothpaste);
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

        public void SetChestExposed(bool exposed)
        {
            if (removableShirt) removableShirt.enabled = !exposed;
        }

        public void CloseCase()
        {
            activeCase = false;
            StopBreathing();
            SetPreview(false);
        }

        void StopGasps()
        {
            if (gasping) sound.Stop();
            gasping = false;
        }

        public void PlayBreathing(bool normal, bool wheeze = false)
        {
            // The breathing check plays its own loop: no background gasp on top of it.
            StopGasps();
            if (wheezeSound) wheezeSound.Stop();
            airwaySound.clip = wheeze ? SoundBank.Load("Wheeze") : SoundBank.Breathing(normal);
            airwaySound.loop = true;
            airwaySound.Play();
        }

        public void StopBreathing()
        {
            if (airwaySound) airwaySound.Stop();
            if (room == 4) nextGasp = Time.time + Random.Range(2.5f, 4.5f);
        }
    }
}
