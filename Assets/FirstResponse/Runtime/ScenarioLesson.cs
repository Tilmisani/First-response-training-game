using System;

namespace FirstResponse
{
    public sealed class ScenarioLesson
    {
        public readonly string CorrectDiagnosis;
        public readonly string[] Diagnoses;
        public readonly string Treatment;
        public readonly string WrongTreatment;
        public readonly string TreatmentStation;

        ScenarioLesson(string diagnosis, string[] alternatives, string treatment, string wrong, string station)
        {
            CorrectDiagnosis = diagnosis;
            Diagnoses = alternatives;
            Treatment = treatment;
            WrongTreatment = wrong;
            TreatmentStation = station;
        }

        public static readonly ScenarioLesson[] Rooms =
        {
            new("oil", new[] { "oil", "flame", "chemical", "electrical" }, "cool", "paste", "faucet"),
            new("severeBleeding", new[] { "minorBleeding", "severeBleeding" }, "pressure", "lift", "pressure"),
            new("severeChoking", new[] { "effectiveCough", "severeChoking" }, "blow", "water", "blow"),
            new("normal", new[] { "normal", "gasp" }, "recovery", "wrongcpr", "recovery"),
            new("arrest", new[] { "gasp", "arrest" }, "cpr", "delayCpr", "cpr"),
            new("electrical", new[] { "faint", "seizure", "electrical", "stroke" }, "coolHand", "ice", "rinse"),
            new("anaphylaxis", new[] { "asthma", "severeChoking", "anaphylaxis", "panic" }, "injector", "inhaler", "injector")
        };

        public string[] Treatments(int room) => room == 0
            ? new[] { Treatment, "paste", "ice", "butter" } : new[] { Treatment, WrongTreatment };

        public string DiagnosisAction => CorrectDiagnosis switch
        {
            "severeBleeding" => "inspect",
            "severeChoking" => "airway",
            _ => CorrectDiagnosis
        };
    }

    public sealed class CasualtyCondition
    {
        // These times create opportunities for reassessment within a short training case.
        // They are not biological thresholds and do not predict outcomes.
        static readonly float[] ConcernAt = { 45, 30, 20, 45, 15, 40, 25 };
        static readonly float[] UrgentAt = { 90, 60, 45, 90, 35, 80, 50 };
        readonly Attempt attempt;

        public float Elapsed { get; private set; }
        public float UntreatedTime { get; private set; }
        public bool Delayed { get; private set; }
        public int Stage { get; private set; }
        public float Bar => Level switch { "condition.controlled" => .92f, "condition.critical" => .24f, _ => Stage == 0 ? .76f : Stage == 1 ? .55f : .37f };
        public string Level => attempt.Room == 4 || attempt.ChokingUnresponsive ? "condition.critical" :
            Controlled ? "condition.controlled" : Stage == 0 ? "condition.watch" : "condition.urgent";
        public bool Controlled => attempt.Room switch
        {
            0 => attempt.Has("cool"), 1 => attempt.Has("pressure"), 2 => attempt.Has("clear"), 3 => attempt.Has("recovery"),
            5 => attempt.Has("rinse"), 6 => attempt.Has("autoHold"), _ => false
        };
        // Signs stay hidden until the player has checked them, so the panel never gives the answer away.
        public string Breathing => attempt.ChokingUnresponsive ? "sign.absent" : Unchecked(attempt.Room switch
            { 2 => "airway", 3 or 4 or 5 => "breathing", 6 => "anaphylaxis", _ => null }) ? "sign.unchecked" :
            attempt.Room == 4 ? "sign.gasp" :
            attempt.Room == 2 && !attempt.Has("clear") ? "sign.obstructed" :
            attempt.Room == 6 && !attempt.Has("autoHold") ? "sign.wheeze" : "sign.normal";
        bool Unchecked(string check) => check != null && !attempt.Has(check);
        public string Responsive => attempt.ChokingUnresponsive ? "sign.unresponsive" :
            Unchecked(attempt.Room is 3 or 4 or 5 ? "response" : null) ? "sign.unchecked" : attempt.Room is 3 or 4 ? "sign.unresponsive" :
            attempt.Room == 5 ? "sign.drowsy" : "sign.responsive";
        public string Bleeding => attempt.Room != 1 ? "sign.noBleeding" : Controlled ? "sign.controlledBleeding" : "sign.bleeding";

        public CasualtyCondition(Attempt attempt) => this.attempt = attempt;

        public void Tick(float seconds, bool receivingCare)
        {
            Elapsed += seconds;
            bool supported = (attempt.Room == 3 ? attempt.Has("monitor") : Controlled) || receivingCare ||
                (attempt.Room == 4 && attempt.Has("resume"));
            if (supported) return;
            UntreatedTime += seconds;
            int room = attempt.Room;
            Stage = UntreatedTime >= UrgentAt[room] ? 2 : UntreatedTime >= ConcernAt[room] ? 1 : 0;
            Delayed |= Stage > 0;
            if (room == 2 && Stage == 2) attempt.CollapseFromChoking();
        }
    }
}
