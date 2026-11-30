using System;
using System.Collections.Generic;

namespace FirstResponse
{
    public enum AedPhase { AwaitingDevice, Power, Pads, ClearAnalysis, Analyzing, ClearShock, Shock, Resume, Monitoring }
    public enum CasualtyPose { Alert, Burn, Bleeding, Choking, Breathing, Arrest, Treatment, Recovery, Controlled, Awaiting }

    public sealed class Attempt
    {
        static readonly string[][] Critical =
        {
            new[] { "stove", "spillBarrier", "inspect", "oil", "faucet", "jewelry", "cool", "cover", "assessment" },
            new[] { "scene", "inspect", "call", "pressure", "monitor" },
            new[] { "scene", "airway", "call", "clear", "monitor" },
            new[] { "scene", "response", "breathing", "normal", "call", "recovery", "monitor" },
            new[] { "scene", "response", "breathing", "arrest", "call", "cpr", "shock", "resume" }
        };
        static readonly string[] CollapseCritical = { "scene", "airway", "call", "chokeCpr" };
        readonly bool chokingCollapse;
        string[] Required => ChokingUnresponsive ? CollapseCritical : Critical[Room];
        public readonly int Room;
        public CasualtyCondition Condition { get; }
        public readonly HashSet<string> Actions = new();
        public string Equipment { get; set; }
        public bool GlovesWorn => Has("gloves");
        public int Mistakes { get; private set; }
        public int Blows { get; private set; }
        public int Thrusts { get; private set; }
        public bool ChokingUnresponsive { get; private set; }
        public AedPhase Aed { get; private set; }
        public bool Handover => Has("handover");
        public int Progress => Array.FindAll(Required, Has).Length;
        public int Total => Required.Length;
        public int Score => Math.Clamp(Progress * 100 / Total - Math.Min(36, Mistakes * 6), 0, 100);
        public string Objective => Array.Find(Required, key => !Has(key)) ?? "handover";

        public Attempt(int room, bool chokingCollapse = false)
        {
            Room = room;
            this.chokingCollapse = room == 2 && chokingCollapse;
            Condition = new CasualtyCondition(this);
        }

        public void CollapseFromChoking()
        {
            if (Room != 2 || Has("clear") || ChokingUnresponsive) return;
            ChokingUnresponsive = true;
            // Obstruction is already established by the case when the casualty ceases to respond.
            Actions.Add("airway");
        }
        public bool Has(string key) => Actions.Contains(key);

        public string Block(string key)
        {
            switch (key)
            {
                case "cover": return !Has("cool") ? "need.cool" : Equipment != "coverpack" ? "need.coverpack" : null;
                case "cool": return !Has("faucet") ? "need.faucet" : null;
                case "assessment": return !Has("cover") ? "need.cover" : null;
                case "pressure": return Equipment == "dressing" ? null : "need.dressing";
                case "monitor":
                    if (Room == 1 && !Has("pressure")) return "need.pressure";
                    if (Room == 2 && !Has("clear")) return "need.clear";
                    if (Room == 3 && !Has("recovery")) return "need.recovery";
                    return null;
                case "chokeCpr": return !ChokingUnresponsive ? "need.clear" : !Has("call") ? "need.call" : null;
                case "blow": return ChokingUnresponsive ? "need.chokeCpr" : Has("clear") ? "need.stop" : !Has("clearChair") ? "need.chair" : Blows >= 5 ? "need.thrust" : null;
                case "thrust": return ChokingUnresponsive ? "need.chokeCpr" : Has("clear") ? "need.stop" : !Has("clearChair") ? "need.chair" : Blows < 5 ? "need.blow" : null;
                case "breathing": return !Has("response") ? "need.response" : null;
                case "recovery": return !Has("breathing") ? "need.breathing" : !Has("clearTable") ? "need.table" : null;
                case "bareChest": return !Has("clearWeights") ? "need.weights" : null;
                case "cpr":
                    if (!Has("breathing")) return "need.breathing";
                    if (!Has("call")) return "need.call";
                    if (Aed >= AedPhase.Analyzing && Aed <= AedPhase.Shock) return "need.clearAed";
                    return null;
                case "handover": return Progress != Total ? "need.objectives" : null;
                default: return null;
            }
        }

        public string Wrong(string key) { Mistakes++; return "wrong." + key; }

        public string Act(string key)
        {
            string blocked = Block(key);
            if (blocked != null) return blocked;
            switch (key)
            {
                case "blow": Blows++; break;
                case "thrust":
                    Thrusts++;
                    if (chokingCollapse && Thrusts == 2)
                    {
                        CollapseFromChoking();
                        return "need.chokeCpr";
                    }
                    if (Thrusts == 3) Actions.Add("clear");
                    break;
                case "airway": Actions.Add("inspect"); break;
                case "recovery": Actions.Add("normal"); break;
                case "cpr":
                    Actions.Add("arrest");
                    if (Aed == AedPhase.Resume)
                    {
                        Actions.Add("resume");
                        Aed = AedPhase.Monitoring;
                        return "ok.resume";
                    }
                    break;
                case "aed":
                    switch (Aed)
                    {
                        case AedPhase.AwaitingDevice: Aed = AedPhase.Power; return "aed.ready";
                        case AedPhase.Power: Aed = AedPhase.Pads; return "aed.powered";
                        case AedPhase.Pads:
                            if (!Has("cpr")) return "need.cpr";
                            if (!Has("padA") || !Has("padB")) return "need.pads";
                            Aed = AedPhase.ClearAnalysis;
                            return "aed.padded";
                        case AedPhase.ClearAnalysis: Aed = AedPhase.Analyzing; return "aed.analyzing";
                        case AedPhase.ClearShock: Aed = AedPhase.Shock; return "aed.armed";
                        case AedPhase.Shock:
                            Aed = AedPhase.Resume;
                            Actions.Add("shock");
                            return "aed.resume";
                        default: return "aed." + Aed;
                    }
                case "padA":
                case "padB":
                    if (Aed != AedPhase.Pads) return "need.power";
                    if (!Has("bareChest")) return "need.bareChest";
                    break;
            }
            Actions.Add(key);
            return key == "thrust" && Has("clear") ? "ok.clear" : "ok." + key;
        }

        public void FinishAnalysis()
        {
            if (Aed == AedPhase.Analyzing) Aed = AedPhase.ClearShock;
        }

        public CasualtyPose Pose
        {
            get
            {
                if (ChokingUnresponsive) return CasualtyPose.Arrest;
                if (Handover && Room < 3) return CasualtyPose.Awaiting;
                return Room switch
                {
                    0 => Has("cover") ? CasualtyPose.Controlled : Has("cool") ? CasualtyPose.Treatment : CasualtyPose.Burn,
                    1 => Has("pressure") ? CasualtyPose.Controlled : CasualtyPose.Bleeding,
                    2 => Has("clear") ? CasualtyPose.Controlled : CasualtyPose.Choking,
                    3 => Has("recovery") ? CasualtyPose.Recovery : CasualtyPose.Breathing,
                    _ => CasualtyPose.Arrest
                };
            }
        }
    }

    public sealed class CompressionRhythm
    {
        readonly Queue<float> taps = new();
        public float Rate => taps.Count < 2 || Last <= taps.Peek() ? 0 : 60 * (taps.Count - 1) / (Last - taps.Peek());
        public float Last { get; private set; } = -100;
        public int OnTarget { get; private set; }

        public void Tap(float now)
        {
            float interval = now - Last;
            if (interval < .14f) return;
            if (interval > 1.3f) { taps.Clear(); OnTarget = 0; }
            else if (interval >= .49f && interval <= .61f) OnTarget++;
            else OnTarget = Math.Max(0, OnTarget - 1);
            taps.Enqueue(now);
            if (taps.Count > 7) taps.Dequeue();
            Last = now;
        }
    }
}
