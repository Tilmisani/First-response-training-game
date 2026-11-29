using System;
using System.Linq;
using UnityEngine;

namespace FirstResponse
{
    public enum ScreenMode { Language, Menu, Levels, Settings, Handbook, Credits, Pause, Objectives, Identify, Treatment, Consequence, Placement, Rhythm, Results, Confirm, Play }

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
        public bool Assisted => !InRoom || Attempt.Difficulty == TrainingDifficulty.Assisted;
        public string PreviewChoice { get; private set; }
        public string DiagnosisFeedback { get; private set; }
        public ScenarioLesson Lesson => ScenarioLesson.Rooms[Room];
        public string PlannedStation { get; private set; }
        public bool CloseView => player.CloseView;
        public bool IsHolding => holding;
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
        Station rhythmStation;
        float nextBeat;
        ScreenMode settingsBack = ScreenMode.Menu;
        ScreenMode handbookBack = ScreenMode.Menu;

        void Start()
        {
            Data = TrainingProgress.Load();
            Text = new Localization(Resources.Load<TextAsset>("Strings.tsv"));
            LocalFont = Resources.Load<Font>("NotoSansArabic");
            player.Game = this;
            AudioListener.volume = Data.volume;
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

        public void SetMode(ScreenMode mode)
        {
            Previous = Mode;
            Mode = mode;
            Cursor.lockState = mode == ScreenMode.Play ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = mode != ScreenMode.Play;
            if (mode != ScreenMode.Play) { holding = null; HoldFraction = 0; }
            if (mode is ScreenMode.Play or ScreenMode.Identify or ScreenMode.Treatment)
                ActiveCasualty?.SetPreview(false);
            if (mode == ScreenMode.Consequence) ActiveCasualty.SetPreview(true);
            if (ActiveCasualty)
            {
                ActiveCasualty.SetPlacementOutline(mode == ScreenMode.Placement && Assisted);
                if (mode != ScreenMode.Rhythm) ActiveCasualty.SetHands(false);
            }
            player.UpdateMarkers();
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

        public void ChangeDifficulty(TrainingDifficulty difficulty)
        {
            if (InRoom) return;
            Data.difficulty = difficulty;
            Data.Save();
        }

        public void Back()
        {
            if (Mode == ScreenMode.Settings) Data.Save();
            if (Mode is ScreenMode.Placement or ScreenMode.Rhythm) player.SetCloseView(null, null);
            if (Mode == ScreenMode.Consequence && !previewPreviousClose) player.SetCloseView(null, null);
            SetMode(Mode switch
            {
                ScreenMode.Settings => settingsBack,
                ScreenMode.Handbook => handbookBack,
                ScreenMode.Confirm => ScreenMode.Settings,
                ScreenMode.Consequence => ScreenMode.Treatment,
                ScreenMode.Treatment or ScreenMode.Identify or ScreenMode.Placement or ScreenMode.Rhythm or ScreenMode.Objectives or ScreenMode.Pause => ScreenMode.Play,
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
            Data = new TrainingProgress { language = Data.language, volume = Data.volume, sensitivity = Data.sensitivity, difficulty = Data.difficulty };
            Data.Save();
            ReturnHub();
            SetMode(ScreenMode.Menu);
        }

        public void ReturnHub()
        {
            ActiveCasualty?.SetPreview(false);
            player.Warp(hub);
            Attempt = null;
            Subtitle = null;
            Feedback = "hubInfo";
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
            ActiveCasualty?.SetPreview(false);
            player.Warp(roomSpawns[room]);
            Attempt = new Attempt(room, room == 2 && Data.attempts[2] % 2 == 1, Data.difficulty);
            placedHands = collapsePresented = false;
            PlannedStation = null;
            analysisRemaining = 0;
            casualties[room].SetPreview(false);
            casualties[room].SetHands(false);
            casualties[room].Prepare(Attempt);
            chokingCpr.gameObject.SetActive(false);
            casualties[room].SetPads(false, false);
            if (room == 4)
            {
                aedTrainer.transform.SetPositionAndRotation(aedHome.position, aedHome.rotation);
                aedTrainer.GetComponent<AedTrainer>().SetPhase(AedPhase.AwaitingDevice);
            }
            faucet.SetWater(false);
            if (room == 0) stoveLight.enabled = true;
            StartAmbience(room + 1);
            Feedback = "intro" + room;
            Subtitle = null;
            HoldFraction = 0;
            SetMode(ScreenMode.Play);
        }

        void StartAmbience(int index)
        {
            foreach (var audioSource in ambience) audioSource.Stop();
            var source = ambience[index];
            source.clip = SoundBank.Get(6);
            source.Play();
        }

        void Update()
        {
            if (Text == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Mode == ScreenMode.Play && CloseView) player.SetCloseView(null, null);
                else if (Mode == ScreenMode.Play) SetMode(ScreenMode.Pause);
                else if (Mode != ScreenMode.Language && Mode != ScreenMode.Menu) Back();
                return;
            }
            if (InRoom)
            {
                bool active = Mode is ScreenMode.Play or ScreenMode.Identify or ScreenMode.Treatment or ScreenMode.Placement or ScreenMode.Rhythm;
                if (active) AdvanceScenario(Time.deltaTime);
                casualties[Room].Sync(Attempt, holding ? holding.key : null);
                if (Room == 4) aedTrainer.GetComponent<AedTrainer>().SetPhase(Attempt.Aed);
            }

            if (!verifying && Room >= 1 && (Mode is ScreenMode.Play or ScreenMode.Identify or ScreenMode.Treatment or ScreenMode.Placement or ScreenMode.Rhythm) && Input.GetKeyDown(KeyCode.C))
                Act("call");
            if (Mode == ScreenMode.Rhythm) { TickRhythm(); return; }
            if (verifying) return;
            if (Mode == ScreenMode.Placement)
            {
                if (Input.GetMouseButtonDown(0)) TryPlaceHands(player.eyes.ScreenPointToRay(Input.mousePosition));
                return;
            }
            if (Mode == ScreenMode.Objectives && Input.GetKeyDown(KeyCode.Tab)) { Back(); return; }
            if (Mode == ScreenMode.Handbook && Input.GetKeyDown(KeyCode.F)) { Back(); return; }
            if (Mode != ScreenMode.Play) return;
            if (Input.GetKeyDown(KeyCode.F)) { OpenHandbook(); return; }
            if (Input.GetKeyDown(KeyCode.Tab) && Assisted) { SetMode(ScreenMode.Objectives); return; }
            if (Input.GetKeyDown(KeyCode.V) && InRoom) ToggleTreatmentView();

            player.Tick(Data.sensitivity);
            var target = player.Focused;
            if (!target) { holding = null; HoldFraction = 0; return; }
            if (target.kind == StationKind.Hold)
            {
                TickHold(target, Input.GetMouseButton(0), Time.deltaTime);
                return;
            }
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) Interact(target);
        }

        internal void TickHold(Station target, bool pressed, float elapsed)
        {
            if (!pressed || Attempt.Has(target.key))
            {
                holding = null;
                HoldFraction = 0;
                return;
            }
            string blocked = Attempt.Block(target.key);
            if (blocked != null) { Feedback = blocked; return; }
            if (holding != target) { holding = target; HoldFraction = 0; target.Play(1); }
            if (target.key == "cool" && (!faucet.water.isPlaying || !ActiveCasualty.CoolingContact)) return;
            HoldFraction += elapsed / target.seconds;
            if (HoldFraction >= 1)
            {
                Act(target.key, target);
                holding = null;
                HoldFraction = 0;
            }
        }

        internal void Interact(Station target)
        {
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
                    }
                    if (target.key == "breathing")
                    {
                        Act("breathing", target);
                        if (!Attempt.Has("breathing")) return;
                    }
                    if (target.key == "airway") Subtitle = "chokeSay";
                    DiagnosisFeedback = null;
                    if (target.key != "breathing" && target.key != "airway" && target.key != "inspect") return;
                    SetMode(ScreenMode.Identify);
                    return;
                case StationKind.Supply:
                    player.Pick(target);
                    Attempt.Equipment = target.key;
                    Act(target.key, target);
                    return;
                case StationKind.Rhythm: StartRhythm(target); return;
                case StationKind.Aed:
                    if (Attempt.Aed is AedPhase.Power or AedPhase.Shock)
                    {
                        Feedback = Attempt.Aed == AedPhase.Power ? "need.aedPowerButton" : "need.aedShockButton";
                        return;
                    }
                    Act("aed", target);
                    return;
                case StationKind.AedControl:
                    if ((target.key == "aedPowerButton" && Attempt.Aed == AedPhase.Power) ||
                        (target.key == "aedShockButton" && Attempt.Aed == AedPhase.Shock)) Act("aed", target);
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
                    SetMode(ScreenMode.Play);
                    return;
                }
                PreviewChoice = key;
                Feedback = Attempt.Wrong(key);
                previewPreviousClose = CloseView;
                if (!CloseView) OpenView(ActiveCasualty.observationView, ActiveCasualty.observationTarget);
                SetMode(ScreenMode.Consequence);
            }
        }

        void OpenView(Transform view, Transform target) => player.SetCloseView(view, target);

        public void ToggleTreatmentView()
        {
            if (!InRoom) return;
            if (!CloseView && Vector3.Distance(player.transform.position, ActiveCasualty.transform.position) > 3.5f &&
                (Room != 0 || Vector3.Distance(player.eyes.transform.position, ActiveCasualty.coolingTarget.position) > 3.5f)) return;
            if (CloseView) player.SetCloseView(null, null);
            else
            {
                var actor = ActiveCasualty;
                bool sink = Room == 0 && Attempt.Has("faucet") && !Attempt.Has("cool");
                OpenView(sink ? actor.treatmentView : actor.observationView, sink ? actor.coolingStation.transform : actor.observationTarget);
            }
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
            bool already = Attempt.Has(key);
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
                Subtitle = Room == 3 ? "breathSay" : "arrestSay";
            }
            if (key == "airway") Subtitle = "chokeSay";
            if (key == PlannedStation) PlannedStation = null;
            if (Feedback == "ok.clear") Subtitle = "clearSay";
            if (key == "stove") stoveLight.enabled = false;
            if (key == "faucet" && !already) faucet.SetWater(true);
            else if (station) station.Play(key == "aed" ? 4 : 1);
            if (key == "cool") faucet.SetWater(false);
            if (key == "cover" || key == "pressure")
            {
                player.RestoreEquipment();
                Attempt.Equipment = null;
            }
            if (key == "padA" || key == "padB")
                casualties[Room].SetPads(Attempt.Has("padA"), Attempt.Has("padB"));
            if (key is "blow" or "thrust") casualties[Room].Impact();
            if (phase == AedPhase.AwaitingDevice && Attempt.Aed == AedPhase.Power)
                aedTrainer.transform.SetPositionAndRotation(aedBesideCasualty.position, aedBesideCasualty.rotation);
            if (Attempt.Aed == AedPhase.Analyzing && phase != AedPhase.Analyzing) analysisRemaining = 3f;
            if (key != "handover") return;
            Data.Record(Room, Attempt);
            RefreshSigns();
            SetMode(ScreenMode.Results);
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
                if (Assisted) rhythmStation.Play(4);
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
            player.SetCloseView(null, null);
            SetMode(ScreenMode.Play);
        }
    }
}
