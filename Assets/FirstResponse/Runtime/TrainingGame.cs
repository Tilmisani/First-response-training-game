using System;
using System.Linq;
using UnityEngine;

namespace FirstResponse
{
    public enum ScreenMode { Language, Menu, Levels, Settings, Handbook, Credits, Pause, Objectives, Choice, Rhythm, Results, Confirm, Play }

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
        public Renderer stoveLight;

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
        public float AnalysisRemaining => Mathf.Max(0, analysisEnd - Time.time);
        public bool InRoom => Attempt != null;
        public int Room => Attempt?.Room ?? -1;
        Station holding;
        bool verifying;
        Station rhythmStation;
        float analysisEnd;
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
            foreach (var sign in signs) sign.Refresh(Text, Data, LocalFont);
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
            SetMode(Mode switch
            {
                ScreenMode.Settings => settingsBack,
                ScreenMode.Handbook => handbookBack,
                ScreenMode.Confirm => ScreenMode.Settings,
                ScreenMode.Choice or ScreenMode.Rhythm or ScreenMode.Objectives or ScreenMode.Pause => ScreenMode.Play,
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
            player.Warp(roomSpawns[room]);
            Attempt = new Attempt(room, room == 2 && Data.attempts[2] % 2 == 1);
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
                if (Mode == ScreenMode.Play) SetMode(ScreenMode.Pause);
                else if (Mode != ScreenMode.Language && Mode != ScreenMode.Menu) Back();
                return;
            }
            if (InRoom)
            {
                if (Mode == ScreenMode.Play && Attempt.Aed == AedPhase.Analyzing && Time.time >= analysisEnd)
                {
                    Attempt.FinishAnalysis();
                    Feedback = "aed.ClearShock";
                    aedTrainer.Play(4);
                }
                casualties[Room].Sync(Attempt, holding != null);
                if (Room == 4) aedTrainer.GetComponent<AedTrainer>().SetPhase(Attempt.Aed);
            }

            if (Mode == ScreenMode.Rhythm) { TickRhythm(); return; }
            if (verifying) return;
            if (Mode == ScreenMode.Objectives && Input.GetKeyDown(KeyCode.Tab)) { Back(); return; }
            if (Mode == ScreenMode.Handbook && Input.GetKeyDown(KeyCode.F)) { Back(); return; }
            if (Mode != ScreenMode.Play) return;
            if (Input.GetKeyDown(KeyCode.F)) { OpenHandbook(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) { SetMode(ScreenMode.Objectives); return; }

            player.Tick(Data.sensitivity);
            if (Room >= 1 && Input.GetKeyDown(KeyCode.C)) Act("call");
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
                    SetMode(ScreenMode.Choice);
                    return;
                case StationKind.Supply:
                    player.Pick(target);
                    Attempt.Equipment = target.key;
                    Act(target.key, target);
                    return;
                case StationKind.Rhythm: StartRhythm(target); return;
                case StationKind.Aed: Act("aed", target); return;
                default: Act(target.key, target); return;
            }
        }

        public void Choose(string key)
        {
            if (key.StartsWith("!")) Feedback = Attempt.Wrong(key.Substring(1));
            else Act(key, Choice);
            SetMode(ScreenMode.Play);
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
            if (Attempt.Aed == AedPhase.Analyzing && phase != AedPhase.Analyzing) analysisEnd = Time.time + 3f;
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
            SetMode(ScreenMode.Play);
        }
    }
}
