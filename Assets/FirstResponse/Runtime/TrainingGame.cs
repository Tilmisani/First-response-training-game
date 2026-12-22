using System;
using System.Linq;
using UnityEngine;

namespace FirstResponse
{
    public enum ScreenMode { Language, Menu, Levels, Settings, Handbook, Credits, Pause, Objectives, Identify, Treatment, Consequence, Breathing, Placement, Rhythm, AedWork, Results, Confirm, Play }

    public sealed class TrainingGame : MonoBehaviour
    {
        public TrainingPlayer player;
        public Transform hub;
        public Transform[] roomSpawns;
        public CasualtyActor[] casualties;
        public Station[] doors;
        public Station faucet;
        public Station chokingCpr;
        public Transform aedHome;
        public Transform aedBesideCasualty;
        public Station aedTrainer;
        public AudioSource[] ambience;
        public LocalSign[] signs;
        public SignAtlas signAtlas;
        public Renderer stoveLight;
        public CasualtyActor ActiveCasualty => InRoom ? casualties[Room] : null;
        public string PreviewChoice { get; private set; }
        public string DiagnosisFeedback { get; private set; }
        public ScenarioLesson Lesson => ScenarioLesson.Rooms[Room];
        public string PlannedStation { get; private set; }
        public bool CloseView => player.CloseView;
        public bool IsHolding => holding;
        public bool HasPadInHand { get; private set; }
        public Station ResumedCpr => rhythmStation;
        public AedTrainer Device => aedTrainer.GetComponent<AedTrainer>();
        Station closeTreatment;
        bool placedHands;
        bool collapsePresented;
        float analysisRemaining;

        public TrainingProgress Data { get; private set; }
        public Localization Text { get; private set; }
        public Font LocalFont { get; private set; }
        public ScreenMode Mode { get; private set; }
        public ScreenMode Previous { get; private set; }
        public Attempt Attempt { get; private set; }
        public Station Choice { get; private set; }
        public string Feedback { get; private set; }
        public string Subtitle { get; private set; }
        public float HoldFraction { get; private set; }
        public CompressionRhythm Rhythm { get; private set; }
        public float RhythmTime { get; private set; }
        public float BeatFraction => Mathf.Clamp01((nextBeat - RhythmTime) * 110f / 60f);
        public float AnalysisRemaining => analysisRemaining;
        public bool InRoom => Attempt != null;
        public int Room => Attempt?.Room ?? -1;
        Station holding;
        bool verifying;
        internal bool Verifying => verifying;
        Station rhythmStation;
        float nextBeat;
        ScreenMode settingsBack = ScreenMode.Menu;
        ScreenMode handbookBack = ScreenMode.Menu;
        Station[] roomStations = Array.Empty<Station>();
        Station report;
        AudioSource uiCue;
        float[] ambienceBase;
        float ambienceGain;
        string trackedFeedback;
        int trackedProgress;

        // Presentation timing read by TrainingInterface.
        public float FeedbackChangedAt { get; private set; } = -10;
        public float ObjectiveDoneAt { get; private set; } = -10;
        public float RoomEnteredAt { get; private set; } = -10;
        public int PreviousBest { get; private set; }

        void Start()
        {
            Data = TrainingProgress.Load();
            Text = new Localization(Resources.Load<TextAsset>("Strings.tsv"));
            LocalFont = Resources.Load<Font>("NotoSansArabic");
            player.Game = this;
            AudioListener.volume = Data.volume;
            report = GetComponentsInChildren<Station>(true).FirstOrDefault(item => item.kind == StationKind.Report);
            ambienceBase = ambience.Select(source => source.volume).ToArray();
            uiCue = gameObject.AddComponent<AudioSource>();
            uiCue.playOnAwake = false;
            uiCue.spatialBlend = 0;
            uiCue.volume = .42f;
            ReturnHub();
            SetMode(Data.language == "" ? ScreenMode.Language : ScreenMode.Menu);
            string output = StandaloneVerification.OutputDirectory;
            if (output != null)
            {
                verifying = true;
                Application.runInBackground = true;
                StandaloneVerification.Begin(this, output);
            }
        }

        public Station gymResponse, gymBreathing, gymCompression;
        internal Station InteractionTarget => closeTreatment && CloseView ? closeTreatment : player.Focused;

        public void SetMode(ScreenMode mode)
        {
            Previous = Mode;
            Mode = mode;
            Cursor.lockState = mode == ScreenMode.Play ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = mode != ScreenMode.Play;
            if (mode != ScreenMode.Play) { holding = null; HoldFraction = 0; }
            if (mode is ScreenMode.Play or ScreenMode.Identify or ScreenMode.Treatment)
                ActiveCasualty?.SetPreview(false);
            if (mode == ScreenMode.Consequence) ActiveCasualty.SetPreview(true, PreviewChoice == "paste");
            if (ActiveCasualty)
            {
                ActiveCasualty.SetPlacementOutline(mode == ScreenMode.Placement);
                if (mode != ScreenMode.Rhythm) ActiveCasualty.SetHands(false);
                if (Room == 4)
                {
                    bool aedView = mode == ScreenMode.AedWork;
                    Device.ShowGuides(aedView && HasPadInHand, Attempt);
                    gymResponse.GetComponent<Collider>().enabled = !aedView;
                    gymBreathing.GetComponent<Collider>().enabled = !aedView && !Attempt.Has("breathing");
                    gymCompression.GetComponent<Collider>().enabled = !aedView;
                }
            }
            player.ClearFocus();
        }

        public void Language(bool arabic)
        {
            Data.language = arabic ? "ar" : "en";
            Data.Save();
            RefreshSigns();
            if (Mode == ScreenMode.Language) SetMode(ScreenMode.Menu);
        }

        void RefreshSigns()
        {
            Text.Arabic = Data.language == "ar";
            signAtlas.Refresh(signs, Text, Data, LocalFont);
        }

        public void OpenSettings()
        {
            settingsBack = Mode;
            SetMode(ScreenMode.Settings);
        }

        public void OpenHandbook()
        {
            handbookBack = Mode;
            SetMode(ScreenMode.Handbook);
        }

        public void Back()
        {
            if (Mode == ScreenMode.Settings) Data.Save();
            if (Mode is ScreenMode.Breathing or ScreenMode.Placement or ScreenMode.Rhythm or ScreenMode.AedWork ||
                (Mode is ScreenMode.Identify or ScreenMode.Treatment && CloseView)) LeaveCloseView();
            if (Mode == ScreenMode.Consequence && !previewPreviousClose) LeaveCloseView();
            SetMode(Mode switch
            {
                ScreenMode.Settings => settingsBack,
                ScreenMode.Handbook => handbookBack,
                ScreenMode.Confirm => ScreenMode.Settings,
                ScreenMode.Consequence => ScreenMode.Treatment,
                ScreenMode.Treatment or ScreenMode.Identify or ScreenMode.Breathing or ScreenMode.Placement or ScreenMode.Rhythm or ScreenMode.AedWork or ScreenMode.Objectives or ScreenMode.Pause => ScreenMode.Play,
                _ => ScreenMode.Menu
            });
        }

        public void SetVolume(float value)
        {
            Data.volume = value;
            AudioListener.volume = value;
        }

        public void ResetProgress()
        {
            Data = new TrainingProgress { language = Data.language, volume = Data.volume, sensitivity = Data.sensitivity };
            Data.Save();
            ReturnHub();
            SetMode(ScreenMode.Menu);
        }

        public void ReturnHub()
        {
            ActiveCasualty?.CloseCase();
            ResetTreatmentView();
            player.Warp(hub);
            Attempt = null;
            Subtitle = null;
            roomStations = Array.Empty<Station>();
            Feedback = Data.finished.Any(done => done) ? "hubInfo" : "hubTutorial";
            faucet.SetWater(false);
            foreach (var door in doors) door.ResetDoor();
            StartAmbience(0);
            RefreshSigns();
            SetMode(ScreenMode.Play);
        }

        public void Continue()
        {
            int room = Array.FindIndex(Data.finished, value => !value);
            if (room < 0) ReturnHub();
            else Enter(room);
        }

        public void Enter(int room)
        {
            if (!Data.Unlocked(room)) { Feedback = "locked"; return; }
            ActiveCasualty?.CloseCase();
            ResetTreatmentView();
            player.Warp(roomSpawns[room]);
            Attempt = new Attempt(room, room == 2 && Data.attempts[2] % 2 == 1);
            placedHands = collapsePresented = false;
            PlannedStation = null;
            analysisRemaining = 0;
            casualties[room].SetPreview(false);
            casualties[room].SetHands(false);
            casualties[room].Prepare(Attempt);
            foreach (var hazard in roomSpawns[room].parent.GetComponentsInChildren<SceneHazard>()) hazard.ResetHazard();
            chokingCpr.gameObject.SetActive(false);
            if (room is 3 or 5)
            {
                foreach (var followup in roomSpawns[room].parent.GetComponentsInChildren<Station>(true))
                {
                    if (followup.key == "monitor") followup.gameObject.SetActive(false);
                    if (followup.key == "breathing") followup.gameObject.SetActive(true);
                }
            }
            if (room == 4)
            {
                aedTrainer.transform.SetPositionAndRotation(aedHome.position, aedHome.rotation);
                Device.ResetTrainer(Attempt);
            }
            roomStations = roomSpawns[room].parent.GetComponentsInChildren<Station>(true);
            if (room == 5)
            {
                foreach (var supply in roomSpawns[room].parent.GetComponentsInChildren<PowerIsolation>(true)) supply.SetLive(true);
                ShowStep(HandSteps, "inspect");
            }
            if (room == 6)
            {
                var injector = RoomStation("injector");
                injector.gameObject.SetActive(true);
                foreach (Transform part in injector.transform) part.gameObject.SetActive(true);
                ShowStep(InjectorSteps, InjectorSteps[0]);
            }
            faucet.SetWater(false);
            if (room == 0) stoveLight.enabled = true;
            StartAmbience(room + 1);
            RoomEnteredAt = Time.unscaledTime;
            ObjectiveDoneAt = -10;
            trackedProgress = 0;
            Feedback = "intro" + room;
            Subtitle = null;
            HoldFraction = 0;
            SetMode(ScreenMode.Play);
        }

        void StartAmbience(int index)
        {
            foreach (var audioSource in ambience) audioSource.Stop();
            var source = ambience[index];
            source.clip = index == 0 ? Resources.Load<AudioClip>("HubMusic") : SoundBank.Get(6);
            ambienceGain = 0;
            source.volume = 0;
            source.Play();
        }

        void LateUpdate()
        {
            if (Text == null) return;
            // Ambience fades in after each transition and ducks while the player listens for breathing.
            ambienceGain = Mathf.MoveTowards(ambienceGain, Mode == ScreenMode.Breathing ? .2f : 1, Time.unscaledDeltaTime * .8f);
            for (int i = 0; i < ambience.Length; i++)
                if (ambience[i].isPlaying) ambience[i].volume = ambienceBase[i] * ambienceGain;
            if (Feedback != trackedFeedback)
            {
                trackedFeedback = Feedback;
                FeedbackChangedAt = Time.unscaledTime;
                if (FeedbackTone(Feedback) < 0) uiCue.PlayOneShot(SoundBank.Get(8));
            }
            int progress = InRoom ? Attempt.Progress : 0;
            if (InRoom && progress > trackedProgress)
            {
                ObjectiveDoneAt = Time.unscaledTime;
                uiCue.PlayOneShot(SoundBank.Get(7));
            }
            trackedProgress = progress;
        }

        // 1 confirms an action, -1 asks for a correction or a missing step, 0 is neutral guidance.
        public static int FeedbackTone(string key) =>
            key == null ? 0 : key.StartsWith("ok.", StringComparison.Ordinal) ? 1 :
            key.StartsWith("wrong.", StringComparison.Ordinal) || key.StartsWith("need.", StringComparison.Ordinal) ||
            key is "padRetry" or "placement.retry" or "locked" ? -1 : 0;

        // The next physical object that advances the case, derived from the first open objective
        // and the same interlocks that gate the action. Null when no single object applies.
        public Station Hint
        {
            get
            {
                if (!InRoom)
                {
                    int next = Array.FindIndex(Data.finished, done => !done);
                    return next < 0 ? report : doors[next];
                }
                string key = Attempt.Objective switch
                {
                    "oil" or "electrical" or "anaphylaxis" => "inspect", "arrest" or "resume" => "cpr", "normal" => "recovery", "shock" => "aed",
                    "clear" => Attempt.Blows < 5 ? "blow" : "thrust", var open => open
                };
                if (key == "scene")
                    return roomStations.FirstOrDefault(item => item.kind == StationKind.Hazard && Available(item));
                for (int i = 0; i < 4; i++)
                {
                    string blocked = Attempt.Block(key);
                    if (blocked == null || !blocked.StartsWith("need.", StringComparison.Ordinal)) break;
                    string prerequisite = blocked.Substring(5) switch
                    {
                        "chair" => "clearChair", "table" => "clearTable", "weights" => "clearWeights", var other => other
                    };
                    if (prerequisite == key) break;
                    key = prerequisite;
                }
                return roomStations.FirstOrDefault(item => item.key == key && Available(item));
            }
        }

        static bool Available(Station station)
        {
            var contact = station.GetComponent<Collider>();
            return station.isActiveAndEnabled && (!contact || contact.enabled);
        }

        void Update()
        {
            if (Text == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Mode == ScreenMode.Play && CloseView) LeaveCloseView();
                else if (Mode == ScreenMode.Play) SetMode(ScreenMode.Pause);
                else if (Mode != ScreenMode.Language && Mode != ScreenMode.Menu) Back();
                return;
            }
            if (InRoom)
            {
                bool active = Mode is ScreenMode.Play or ScreenMode.Identify or ScreenMode.Treatment or ScreenMode.Breathing or ScreenMode.Placement or ScreenMode.Rhythm or ScreenMode.AedWork;
                if (active) AdvanceScenario(Time.deltaTime);
                casualties[Room].Sync(Attempt, holding ? holding.key : null);
                if (Room == 4) Device.Refresh(Attempt, HasPadInHand);
            }

            if (!verifying && Room >= 1 && (Mode is ScreenMode.Play or ScreenMode.Identify or ScreenMode.Treatment or ScreenMode.Breathing or ScreenMode.Placement or ScreenMode.Rhythm or ScreenMode.AedWork) && Input.GetKeyDown(KeyCode.C))
                Act("call");
            if (Mode == ScreenMode.Rhythm) { TickRhythm(); return; }
            if (verifying) return;
            if (Mode == ScreenMode.AedWork)
            {
                Ray pointer = player.eyes.ScreenPointToRay(Input.mousePosition);
                Device.AimPad(pointer, Attempt);
                if (Input.GetMouseButtonDown(0)) UseAedPointer(pointer);
                return;
            }
            if (Mode == ScreenMode.Placement)
            {
                if (Input.GetMouseButtonDown(0)) TryPlaceHands(player.eyes.ScreenPointToRay(Input.mousePosition));
                return;
            }
            if (Mode == ScreenMode.Objectives && Input.GetKeyDown(KeyCode.Tab)) { Back(); return; }
            if (Mode == ScreenMode.Handbook && Input.GetKeyDown(KeyCode.F)) { Back(); return; }
            if (Mode != ScreenMode.Play) return;
            if (Input.GetKeyDown(KeyCode.F)) { OpenHandbook(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) { SetMode(ScreenMode.Objectives); return; }

            player.Tick(Data.sensitivity);
            var target = InteractionTarget;
            if (!target) { holding = null; HoldFraction = 0; return; }
            if (CloseView && target.key == "cool" && Input.GetKeyDown(KeyCode.E))
            {
                Act("faucet", faucet);
                LeaveCloseView();
                return;
            }
            if (target.kind == StationKind.Hold)
            {
                TickHold(target, Input.GetMouseButton(0), Time.deltaTime);
                return;
            }
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) Interact(target);
        }

        internal void TickHold(Station target, bool pressed, float elapsed)
        {
            if (pressed && GuardLive(target)) return;
            if (!pressed || Attempt.Has(target.key))
            {
                holding = null;
                HoldFraction = 0;
                return;
            }
            string blocked = Attempt.Block(target.key);
            if (blocked != null) { Feedback = blocked; return; }
            if (holding != target)
            {
                if (target.key is "cool" or "pressure" or "rinse") BeginTreatmentCloseUp(target);
                holding = target;
                HoldFraction = 0;
                target.Play(1);
            }
            if (target.key == "cool" && (!faucet.water.isPlaying || !ActiveCasualty.CoolingContact)) return;
            HoldFraction += elapsed / target.seconds;
            if (HoldFraction >= 1)
            {
                Act(target.key, target);
                holding = null;
                HoldFraction = 0;
                if (CloseView) LeaveCloseView();
            }
        }

        internal void Interact(Station target)
        {
            if (GuardLive(target)) return;
            switch (target.kind)
            {
                case StationKind.Door:
                    if (Data.Unlocked(target.destination)) target.Open();
                    else Feedback = "locked";
                    return;
                case StationKind.Exit: ReturnHub(); return;
                case StationKind.Report:
                    if (Data.Complete) SetMode(ScreenMode.Results);
                    else SetMode(ScreenMode.Levels);
                    return;
                case StationKind.Choice:
                    Choice = target;
                    if (target.key == "inspect")
                    {
                        Act("inspect", target);
                        if (Room == 0) Subtitle = "burnSay";
                        if (Room == 1) Subtitle = "bleedSay";
                        if (Room == 5) Subtitle = "shockSay";
                        if (Room == 6) Subtitle = "allergySay";
                    }
                    if (target.key == "breathing")
                    {
                        if (!Attempt.Has("response")) { Feedback = "need.response"; return; }
                        var actor = ActiveCasualty;
                        OpenView(actor.observationView, actor.breathingContact);
                        actor.PlayBreathing(Room is 3 or 5 || (Room == 6 && Attempt.Has("autoHold")), Room == 6 && !Attempt.Has("autoHold"));
                        SetMode(ScreenMode.Breathing);
                        return;
                    }
                    if (target.key == "airway") Subtitle = "chokeSay";
                    DiagnosisFeedback = null;
                    if (target.key != "breathing" && target.key != "airway" && target.key != "inspect") return;
                    SetMode(ScreenMode.Identify);
                    return;
                case StationKind.Hazard:
                    if (target.hazard && target.hazard.Clear())
                    {
                        Act(target.key, target);
                        if (Room != 0) Attempt.Actions.Add("scene");
                    }
                    return;
                case StationKind.Gloves:
                    if (!Attempt.GlovesWorn)
                    {
                        Act("gloves", target);
                        player.ShowGloves();
                    }
                    return;
                case StationKind.PrepareChest:
                    if (Attempt.Aed == AedPhase.Pads && !Attempt.Has("bareChest"))
                    {
                        Act("bareChest", target);
                        if (!Attempt.Has("bareChest")) return;
                        Device.PrepareChest(ActiveCasualty);
                        SetMode(ScreenMode.AedWork);
                    }
                    return;
                case StationKind.PadPickup:
                    if (Attempt.Aed == AedPhase.Pads && Attempt.Has("bareChest") && !HasPadInHand)
                    {
                        HasPadInHand = true;
                        Device.ShowGuides(true, Attempt);
                        Feedback = "padAim";
                        SetMode(ScreenMode.AedWork);
                    }
                    return;
                case StationKind.Supply:
                    player.Pick(target);
                    Attempt.Equipment = target.key;
                    Act(target.key, target);
                    return;
                case StationKind.Rhythm: StartRhythm(target); return;
                case StationKind.Aed:
                    if (Mode == ScreenMode.Play && Attempt.Has("cpr") && Attempt.Aed != AedPhase.Monitoring)
                    {
                        OpenView(ActiveCasualty.treatmentView, ActiveCasualty.sternum);
                        SetMode(ScreenMode.AedWork);
                        return;
                    }
                    if (Attempt.Aed is AedPhase.Power or AedPhase.Shock)
                    {
                        Feedback = Attempt.Aed == AedPhase.Power ? "need.aedPowerButton" : "need.aedShockButton";
                        return;
                    }
                    Act("aed", target);
                    return;
                case StationKind.AedControl:
                    if ((target.key == "aedPowerButton" && Attempt.Aed == AedPhase.Power) ||
                        (target.key == "aedShockButton" && Attempt.Aed == AedPhase.Shock))
                    {
                        Act("aed", target);
                        if (Attempt.Aed == AedPhase.Resume) StartRhythm(gymCompression);
                        else if (CloseView) SetMode(ScreenMode.AedWork);
                    }
                    return;
                case StationKind.TreatmentOption:
                    if (Attempt.Has("oil"))
                    {
                        SetMode(ScreenMode.Treatment);
                        Choose(target.key);
                    }
                    else Interact(ActiveCasualty.assessment);
                    return;
                default: Act(target.key, target); return;
            }
        }

        bool previewPreviousClose;

        public void Choose(string key)
        {
            if (Mode == ScreenMode.Identify && Array.IndexOf(Lesson.Diagnoses, key) >= 0)
            {
                if (key != Lesson.CorrectDiagnosis)
                {
                    DiagnosisFeedback = Attempt.Wrong(key);
                    uiCue.PlayOneShot(SoundBank.Get(8));
                    return;
                }
                Act(Lesson.DiagnosisAction, Choice);
                DiagnosisFeedback = null;
                SetMode(ScreenMode.Treatment);
            }
            else if (Mode == ScreenMode.Treatment && Array.IndexOf(Lesson.Treatments(Room), key) >= 0)
            {
                if (key == Lesson.Treatment)
                {
                    PlannedStation = Lesson.TreatmentStation;
                    Feedback = "plan." + PlannedStation;
                    if (CloseView) LeaveCloseView();
                    SetMode(ScreenMode.Play);
                    return;
                }
                PreviewChoice = key;
                Feedback = Attempt.Wrong(key);
                previewPreviousClose = CloseView;
                if (!CloseView)
                {
                    var actor = ActiveCasualty;
                    if (Room < 2) OpenWoundView(actor);
                    else OpenView(actor.observationView, actor.observationTarget);
                }
                SetMode(ScreenMode.Consequence);
            }
        }

        void OpenView(Transform view, Transform target) => player.SetCloseView(view, target);

        public void FinishBreathing()
        {
            if (Mode != ScreenMode.Breathing) return;
            ActiveCasualty.StopBreathing();
            Act("breathing", Choice);
            if (Room == 5)
            {
                LeaveCloseView();
                SetMode(ScreenMode.Play);
                return;
            }
            SetMode(ScreenMode.Identify);
        }

        void OpenWoundView(CasualtyActor actor)
        {
            var wound = actor.injuryContact;
            actor.woundView.position = wound.position + wound.up * .57f + Vector3.up * .34f
                - actor.rig.forward * .25f;
            OpenView(actor.woundView, wound);
        }

        void BeginTreatmentCloseUp(Station target)
        {
            if (!target) return;
            var actor = ActiveCasualty;
            closeTreatment = target;
            if (target.key == "cool") OpenView(actor.treatmentView, target.transform);
            else OpenWoundView(actor);
        }

        void LeaveCloseView()
        {
            ResetTreatmentView();
            player.SetCloseView(null, null);
        }

        void ResetTreatmentView()
        {
            closeTreatment = holding = null;
            HoldFraction = 0;
            if (!InRoom) return;
            ActiveCasualty.StopBreathing();
            if (Room == 4)
            {
                HasPadInHand = false;
                Device.ShowGuides(false, Attempt);
            }
        }

        internal bool UseAedPointer(Ray ray)
        {
            if (Mode != ScreenMode.AedWork) return false;
            if (HasPadInHand)
            {
                string pad = Device.SiteAt(ray, Attempt);
                if (pad == null)
                {
                    Feedback = "padRetry";
                    return false;
                }
                HasPadInHand = false;
                Act(pad);
                Device.ShowGuides(false, Attempt);
                return true;
            }
            var target = player.FindStation(ray);
            if (target && target.kind is StationKind.Aed or StationKind.AedControl or StationKind.PadPickup or StationKind.PrepareChest or StationKind.Hazard)
            {
                Interact(target);
                return true;
            }
            return false;
        }

        internal void AdvanceScenario(float seconds)
        {
            Attempt.Condition.Tick(seconds, holding || Mode == ScreenMode.Rhythm);
            if (Attempt.ChokingUnresponsive && !collapsePresented)
            {
                collapsePresented = true;
                chokingCpr.gameObject.SetActive(true);
                Subtitle = "chokingCollapse";
                Feedback = "need.chokeCpr";
                if (Mode is ScreenMode.Identify or ScreenMode.Treatment) SetMode(ScreenMode.Play);
            }
            if (Attempt.Aed != AedPhase.Analyzing) return;
            analysisRemaining = Mathf.Max(0, analysisRemaining - seconds);
            if (analysisRemaining > 0) return;
            Attempt.FinishAnalysis();
            Feedback = "aed.ClearShock";
            aedTrainer.Play(4);
        }

        void Act(string key, Station station = null)
        {
            var phase = Attempt.Aed;
            Feedback = Attempt.Act(key);
            if (key == "thrust" && Attempt.ChokingUnresponsive)
            {
                chokingCpr.gameObject.SetActive(true);
                Subtitle = "chokingCollapse";
            }
            if (Feedback.StartsWith("need.", StringComparison.Ordinal)) return;
            if (key == "breathing")
            {
                Feedback = "ok.breathing" + Room;
                Subtitle = Room is 3 or 5 ? "breathSay" : "arrestSay";
            }
            if (key == "response" && Room == 5) { Feedback = "ok.response5"; Subtitle = "shockSay"; }
            if (key == "isolate") foreach (var supply in roomSpawns[Room].parent.GetComponentsInChildren<PowerIsolation>(true)) supply.SetLive(false);
            if (Room == 5 && key is "electrical" or "rinse") ShowStep(HandSteps, key == "electrical" ? "rinse" : "cover");
            if (Room == 5 && key == "cover") ShowStep(HandSteps, null);
            if (Room == 6)
            {
                int step = Array.IndexOf(InjectorSteps, key);
                if (step >= 0) ShowStep(InjectorSteps, step + 1 < InjectorSteps.Length ? InjectorSteps[step + 1] : null);
                if (key == "autoCap") RoomStation("injector").transform.Find("Blue safety cap")?.gameObject.SetActive(false);
                if (key == "autoThigh")
                {
                    // The pen leaves the hand and is shown pressed against the thigh.
                    player.RestoreEquipment();
                    Attempt.Equipment = null;
                    RoomStation("injector").gameObject.SetActive(false);
                }
            }
            if ((key == "recovery" && Room == 3) || (key == "breathing" && Room == 5))
            {
                foreach (var followup in roomSpawns[Room].parent.GetComponentsInChildren<Station>(true))
                {
                    if (followup.key == "monitor") followup.gameObject.SetActive(true);
                    if (followup.key == "breathing") followup.gameObject.SetActive(false);
                }
            }
            if (key == "airway") Subtitle = "chokeSay";
            if (key == "call" && Feedback == "ok.call") Subtitle = "dispatch" + Room;
            if (key == "handover" && Feedback == "ok.handover" && Room > 0) uiCue.PlayOneShot(SoundBank.Get(10), .5f);
            if (key == PlannedStation) PlannedStation = null;
            if (Feedback == "ok.clear") Subtitle = "clearSay";
            if (key == "stove") stoveLight.enabled = false;
            if (key == "faucet") { faucet.SetWater(!faucet.water.isPlaying); if (!faucet.water.isPlaying) Feedback = "tapOff"; }
            else if (station) station.Play(key == "aed" ? 4 : 1);
            if (key == "cool") faucet.SetWater(false);
            if (key == "cover" || key == "pressure")
            {
                player.RestoreEquipment();
                Attempt.Equipment = null;
            }
            if (key == "padA" || key == "padB")
                Device.ShowPlaced(Attempt);
            if (key is "blow" or "thrust") casualties[Room].Impact();
            if (phase == AedPhase.AwaitingDevice && Attempt.Aed == AedPhase.Power)
                aedTrainer.transform.SetPositionAndRotation(aedBesideCasualty.position, aedBesideCasualty.rotation);
            if (Attempt.Aed == AedPhase.Analyzing && phase != AedPhase.Analyzing) analysisRemaining = 3f;
            if (key != "handover") return;
            PreviousBest = Data.finished[Room] ? Data.best[Room] : -1;
            Data.Record(Room, Attempt);
            RefreshSigns();
            SetMode(ScreenMode.Results);
        }

        static readonly string[] HandSteps = { "inspect", "rinse", "cover" };
        static readonly string[] InjectorSteps = { "autoCap", "autoThigh", "autoHold", "autoTime" };

        Station RoomStation(string key) => roomStations.First(item => item.key == key);

        // Several steps share one body landmark: only the current one is offered there.
        void ShowStep(string[] chain, string current)
        {
            foreach (var station in roomStations)
                if (Array.IndexOf(chain, station.key) >= 0) station.gameObject.SetActive(station.key == current);
        }

        // Before the supply is isolated, any contact with the shock casualty is a serious error and is refused.
        bool GuardLive(Station target)
        {
            if (!InRoom || !target || !Attempt.IsLiveContact(target.key)) return false;
            Feedback = Attempt.TouchLive();
            holding = null;
            HoldFraction = 0;
            target.Play(4);
            return true;
        }

        void StartRhythm(Station station)
        {
            string blocked = Attempt.Block(station.key);
            if (blocked != null) { Feedback = blocked; return; }
            rhythmStation = station;
            OpenView(ActiveCasualty.treatmentView, ActiveCasualty.sternum);
            if (!placedHands)
            {
                SetMode(ScreenMode.Placement);
                return;
            }
            BeginRhythm();
        }

        internal bool TryPlaceHands(Ray aim)
        {
            if (Mode != ScreenMode.Placement || !ActiveCasualty.OnSternum(aim))
            {
                Feedback = "placement.retry";
                return false;
            }
            placedHands = true;
            ActiveCasualty.SetHands(true);
            BeginRhythm();
            return true;
        }

        void BeginRhythm()
        {
            ActiveCasualty.SetHands(true);
            Rhythm = new CompressionRhythm();
            RhythmTime = Time.unscaledTime;
            nextBeat = RhythmTime;
            SetMode(ScreenMode.Rhythm);
        }

        void TickRhythm()
        {
            RhythmTime = Time.unscaledTime;
            if (RhythmTime >= nextBeat)
            {
                rhythmStation.Play(4);
                nextBeat = RhythmTime + 60f / 110;
            }
            if (verifying || (!Input.GetKeyDown(KeyCode.Space) && !Input.GetMouseButtonDown(0))) return;
            ApplyCompression(RhythmTime);
        }

        internal void ApplyCompression(float timestamp)
        {
            Rhythm.Tap(timestamp);
            casualties[Room].Impact();
            if (Rhythm.OnTarget < (Attempt.Aed == AedPhase.Resume ? 7 : 9)) return;
            Act(rhythmStation.key, rhythmStation);
            ActiveCasualty.SetHands(false);
            if (Room == 4 && Attempt.Aed != AedPhase.Monitoring)
            {
                if (Attempt.Aed == AedPhase.AwaitingDevice) Act("aed", aedTrainer);
                SetMode(ScreenMode.AedWork);
                return;
            }
            LeaveCloseView();
            SetMode(ScreenMode.Play);
        }
    }
}
