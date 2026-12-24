using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using UnityEngine;

namespace FirstResponse
{
    [RequireComponent(typeof(TrainingGame))]
    public sealed class TrainingInterface : MonoBehaviour
    {
        const float W = 1280, H = 720;
        static readonly Color Navy = new(.047f, .09f, .14f);
        static readonly Color Slate = new(.09f, .17f, .23f);
        static readonly Color Teal = new(.28f, .90f, .79f);
        static readonly Color Quiet = new(.68f, .79f, .84f);
        static readonly Color White = new(.94f, .98f, .99f);
        static readonly Color Amber = new(.95f, .66f, .30f);
        TrainingGame game;
        public UIDocument document;
        VisualElement canvas;
        FontAsset font;
        readonly List<VisualElement> elements = new();
        int used;
        int bookIndex;
        int displayedBook = -1;
        string activated;
        int buttonSize = 20;
        bool forceArabic;
        bool Ar => forceArabic || game.Text.Arabic;

        void Awake() => game = GetComponent<TrainingGame>();

        void Init()
        {
            font = TrainingTypography.Font(game.LocalFont);
            var root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            canvas = new VisualElement { pickingMode = PickingMode.Ignore };
            canvas.style.position = Position.Absolute;
            canvas.style.transformOrigin = new TransformOrigin(0, 0);
            canvas.style.width = W;
            canvas.style.height = H;
            root.Add(canvas);
        }

        void LateUpdate()
        {
            if (game.Text == null || !game.LocalFont) return;
            if (canvas == null) Init();
            used = 0;
            if (game.Mode != ScreenMode.Handbook) displayedBook = -1;
            float scale = Mathf.Min(Screen.width / W, Screen.height / H);
            canvas.style.left = (Screen.width - W * scale) / 2;
            canvas.style.top = (Screen.height - H * scale) / 2;
            canvas.style.scale = new Scale(new Vector2(scale, scale));
            switch (game.Mode)
            {
                case ScreenMode.Play: Hud(); break;
                case ScreenMode.Language: Language(); break;
                case ScreenMode.Menu: Menu(); break;
                case ScreenMode.Levels: Levels(); break;
                case ScreenMode.Pause: Pause(); break;
                case ScreenMode.Settings: Settings(); break;
                case ScreenMode.Confirm: Confirm(); break;
                case ScreenMode.Objectives: Objectives(); break;
                case ScreenMode.Handbook: Handbook(); break;
                case ScreenMode.Identify: Choices(true); break;
                case ScreenMode.Treatment: Choices(false); break;
                case ScreenMode.Consequence: Consequence(); break;
                case ScreenMode.Breathing: Breathing(); break;
                case ScreenMode.AedWork: AedWork(); break;
                case ScreenMode.Placement: Placement(); break;
                case ScreenMode.Rhythm: Rhythm(); break;
                case ScreenMode.Results: Results(); break;
                case ScreenMode.Credits:
                    Frame("credits");
                    ReadingPanel(new Rect(326, 200, 628, 372), Credits(), 17, White);
                    BackButton();
                    break;
            }
            for (int i = used; i < elements.Count; i++) elements[i].style.display = DisplayStyle.None;
            activated = null;
        }

        string T(string key) => game.Text.Get(key, Ar);

        // Scrollable credits: people and licences, then every Poly Haven model and texture in the build
        // (Resources/AssetCredits.txt is written by the scene builder from what it actually places).
        // The team, spelled as they asked; Latin script in both languages.
        internal static readonly string[] Creators =
        {
            "Mostafa Altilmisani", "Yazid Alsaidi", "Muhannad Alzahrani", "Rayan Alghamdi", "Abdulmalik Hawsawi"
        };
        string creditsText;
        bool creditsArabic;
        string Credits()
        {
            if (creditsText != null && creditsArabic == Ar) return creditsText;
            var text = new System.Text.StringBuilder();
            text.Append(T("createdBy")).Append('\n').Append(string.Join("\n", Creators)).Append("\n\n");
            foreach (string key in new[] { "creditbody", "creditsCharacters", "creditsFont", "creditsEngine", "creditsOriginal", "creditsProcedural" })
                text.Append(T(key)).Append("\n\n");
            var rows = (Resources.Load<UnityEngine.TextAsset>("AssetCredits")?.text ?? "").Split('\n')
                .Select(row => row.TrimEnd('\r').Split('\t')).Where(cells => cells.Length >= 3).ToList();
            foreach (var (type, heading) in new[] { ("model", "creditsModels"), ("texture", "creditsTextures"), ("sound", "creditsSounds") })
            {
                text.Append(T(heading)).Append('\n');
                foreach (var cells in rows.Where(cells => cells[0] == type))
                {
                    text.Append(cells[1]).Append("  ·  ").Append(cells[2]);
                    if (type == "sound" && cells.Length >= 4) text.Append("  ·  ").Append(cells[3]);
                    text.Append('\n');
                }
                text.Append('\n');
            }
            creditsArabic = Ar;
            return creditsText = text.ToString().TrimEnd();
        }
        Rect Mirror(Rect r) => Ar ? new Rect(W - r.xMax, r.y, r.width, r.height) : r;

        TElement Element<TElement>(Rect r) where TElement : VisualElement, new()
        {
            if (used == elements.Count)
            {
                elements.Add(new TElement());
                canvas.Add(elements[used]);
            }
            else if (elements[used] is not TElement || elements[used].GetType() != typeof(TElement))
            {
                elements[used].RemoveFromHierarchy();
                elements[used] = new TElement();
                canvas.Insert(used, elements[used]);
            }
            var control = (TElement)elements[used++];
            control.style.position = Position.Absolute;
            control.style.left = r.x;
            control.style.top = r.y;
            control.style.width = r.width;
            control.style.height = r.height;
            control.style.display = DisplayStyle.Flex;
            return control;
        }

        void Text(Rect r, string value, int size, Color color, bool wrap = false, bool center = false)
        {
            var label = Element<Label>(r);
            label.pickingMode = PickingMode.Ignore;
            TrainingTypography.Style(label, font, Ar, size, color, wrap, center ? TextAnchor.MiddleCenter :
                Ar ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            label.text = value;
        }

        ScrollView ReadingPanel(Rect r, string value, int size, Color color)
        {
            var scroll = Element<ScrollView>(r);
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            var label = scroll.contentContainer.Q<Label>();
            if (label == null)
            {
                label = new Label { pickingMode = PickingMode.Ignore };
                label.style.flexShrink = 0;
                label.style.paddingLeft = 4;
                label.style.paddingRight = 10;
                scroll.Add(label);
            }
            TrainingTypography.Style(label, font, Ar, size, color, true, Ar ? TextAnchor.UpperRight : TextAnchor.UpperLeft);
            label.text = value;
            return scroll;
        }

        bool Button(Rect r, string key, bool enabled = true) => Control(r, key, T(key), enabled, Ar);

        bool Control(Rect r, string key, string caption, bool enabled, bool textArabic)
        {
            var control = Element<Button>(r);
            control.SetEnabled(enabled);
            TrainingTypography.Style(control, font, textArabic, buttonSize, enabled ? White : Quiet, true,
                textArabic ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            control.style.paddingLeft = 16;
            control.style.paddingRight = 16;
            control.style.backgroundColor = control.worldBound.Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y))
                ? new Color(.15f, .34f, .37f) : Slate;
            control.style.borderBottomWidth = 0; control.style.borderTopWidth = 0;
            control.style.borderLeftWidth = 0; control.style.borderRightWidth = 0;
            if (control.userData == null)
                control.clicked += () => activated = (string)control.userData;
            control.userData = key;
            control.text = caption;
            return enabled && activated == key;
        }

        bool ArabicOption(Rect r) => Control(r, "language-ar", "العربية", true, true);

        void Bar(Rect r, Color color)
        {
            var elem = Element<VisualElement>(r);
            elem.pickingMode = PickingMode.Ignore;
            elem.style.backgroundColor = color;
        }

        void Meter(Rect r, float fraction)
        {
            Bar(r, Slate);
            float fill = r.width * Mathf.Clamp01(fraction);
            Bar(new Rect(Ar ? r.xMax - fill : r.x, r.y, fill, r.height), Teal);
        }

        void Frame(string heading)
        {
            Bar(new Rect(0, 0, W, H), new Color(.012f, .03f, .05f, .76f));
            Bar(new Rect(290, 60, 700, 600), Navy);
            Bar(new Rect(290, 60, 700, 4), Teal);
            Text(new Rect(326, 83, 628, 34), T("campus"), 15, Teal);
            Text(new Rect(326, 124, 628, 75), T(heading), 33, White, true);
        }

        void BackButton()
        {
            if (Button(Mirror(new Rect(326, 588, 170, 44)), "back"))
                game.Back();
        }

        void Language()
        {
            Frame("select");
            forceArabic = true;
            Text(new Rect(326, 196, 628, 68), T("select"), 28, Teal);
            forceArabic = false;
            if (Button(new Rect(326, 286, 294, 68), "English")) game.Language(false);
            if (ArabicOption(new Rect(660, 286, 294, 68))) game.Language(true);
            Text(new Rect(326, 388, 628, 108), T("disclaimer"), 18, Quiet, true);
            forceArabic = true;
            Text(new Rect(326, 504, 628, 119), T("disclaimer"), 18, Quiet, true);
            forceArabic = false;
        }

        void Menu()
        {
            Bar(new Rect(0, 0, W, H), new Color(.015f, .035f, .055f, .37f));
            Bar(Mirror(new Rect(0, 0, 563, H)), Navy);
            Bar(Mirror(new Rect(47, 42, 57, 4)), Teal);
            Text(Mirror(new Rect(46, 52, 470, 34)), T("campus"), 16, Teal);
            Text(Mirror(new Rect(43, 85, 475, 94)), T("title"), 56, White);
            Text(Mirror(new Rect(47, 167, 470, 62)), T("subtitle"), 23, Quiet, true);
            var keys = new[] { "start", "continue", "levels", "handbook", "settings", "language", "credits", "exit" };
            for (int i = 0; i < keys.Length; i++)
            {
                float x = 47 + (i % 2) * 235;
                float y = 250 + (i / 2) * 57;
                if (!Button(Mirror(new Rect(x, y, 219, 49)), keys[i])) continue;
                switch (keys[i])
                {
                    case "start": game.ReturnHub(); break;
                    case "continue": game.Continue(); break;
                    case "levels": game.SetMode(ScreenMode.Levels); break;
                    case "handbook": game.OpenHandbook(); break;
                    case "settings":
                    case "language": game.OpenSettings(); break;
                    case "credits": game.SetMode(ScreenMode.Credits); break;
                    case "exit": Application.Quit(); break;
                }
            }
            Text(Mirror(new Rect(47, 515, 460, 170)), T("disclaimer"), 15, Quiet, true);
        }

        void Levels()
        {
            Frame("levels");
            for (int i = 0; i < TrainingProgress.RoomCount; i++)
            {
                float y = 190 + i * 55;
                if (Button(Mirror(new Rect(326, y, 433, 46)), "room" + i, game.Data.Unlocked(i))) game.Enter(i);
                string status = game.Data.finished[i] ? T("completed") + "   " + game.Data.best[i] + "%" : T(game.Data.Unlocked(i) ? "available" : "locked");
                Text(Mirror(new Rect(776, y + 7, 179, 37)), status, 18, game.Data.Unlocked(i) ? Teal : Quiet);
            }
            if (game.Data.Complete && Button(Mirror(new Rect(544, 588, 410, 44)), "results")) game.SetMode(ScreenMode.Results);
            BackButton();
        }

        void Pause()
        {
            Frame("pause");
            string[] items = { "resume", "settings", "handbook", "hub", "menu" };
            for (int i = 0; i < items.Length; i++)
            {
                if (!Button(new Rect(326, 190 + i * 70, 628, 52), items[i])) continue;
                switch (i)
                {
                    case 0: game.Back(); break;
                    case 1: game.OpenSettings(); break;
                    case 2: game.OpenHandbook(); break;
                    case 3: game.ReturnHub(); break;
                    case 4: game.ReturnHub(); game.SetMode(ScreenMode.Menu); break;
                }
            }
        }

        void Settings()
        {
            Frame("settings");
            Text(new Rect(326, 189, 628, 40), T("language"), 22, White);
            if (Button(new Rect(326, 232, 291, 49), "English")) game.Language(false);
            if (ArabicOption(new Rect(663, 232, 291, 49))) game.Language(true);
            Slider("volume", 315, game.Data.volume, 0, 1, game.SetVolume);
            Slider("sensitivity", 401, game.Data.sensitivity, .4f, 5, value => game.Data.sensitivity = value);
            if (Button(new Rect(326, 497, 628, 48), "reset")) game.SetMode(ScreenMode.Confirm);
            BackButton();
        }

        void Slider(string key, float y, float value, float low, float high, Action<float> change)
        {
            Text(new Rect(326, y, 628, 33), T(key), 22, White);
            var slider = Element<Slider>(new Rect(329, y + 42, 623, 30));
            slider.lowValue = low;
            slider.highValue = high;
            slider.inverted = Ar;
            if (slider.userData == null)
                slider.RegisterValueChangedCallback(evt => ((Action<float>)slider.userData).Invoke(evt.newValue));
            slider.userData = change;
            slider.SetValueWithoutNotify(value);
        }

        void Confirm()
        {
            Frame("reset");
            Text(new Rect(326, 214, 628, 130), T("confirm"), 24, White, true);
            if (Button(new Rect(326, 360, 628, 52), "erase")) game.ResetProgress();
            BackButton();
        }

        void Handbook()
        {
            Frame("handbook");
            for (int i = 0; i < TrainingProgress.RoomCount; i++)
                if (Button(Mirror(new Rect(326 + i * 91, 187, 83, 40)), "0" + (i + 1))) bookIndex = i;
            Text(new Rect(326, 249, 628, 59), T("room" + bookIndex), 25, Teal, true);
            var page = ReadingPanel(new Rect(326, 319, 628, 238), T("book" + bookIndex), 19, White);
            if (displayedBook != bookIndex) page.scrollOffset = Vector2.zero;
            displayedBook = bookIndex;
            BackButton();
        }

        // The room without its diagnosis, which the player is there to work out.
        string Place => T("room" + game.Room).Split('·')[0].Trim();
        string Objective => game.Attempt.Objective switch
        {
            "resume" => "resumeCpr",
            "oil" or "severeBleeding" or "normal" or "arrest" or "electrical" or "anaphylaxis" => "findCause",
            "scene" => game.Room switch { 1 => "machineStop", 2 => "clearChair", 3 => "clearTable", _ => "clearWeights" },
            _ => game.Attempt.Objective
        };
        void Objectives()
        {
            Frame("objective");
            if (game.InRoom)
            {
                Text(new Rect(326, 195, 628, 60), T(Objective), 26, White, true);
                Meter(new Rect(326, 264, 628, 8), game.Attempt.Progress / (float)game.Attempt.Total);
                Text(new Rect(326, 302, 628, 57), T("equipment") + " · " + T(game.Attempt.Equipment ?? "empty"), 22, Teal, true);
                Text(new Rect(326, 380, 628, 120), T(game.Feedback), 20, Quiet, true);
            }
            else Text(new Rect(326, 213, 628, 121), T("hubInfo"), 24, White, true);
            BackButton();
        }

        void Choices(bool identify)
        {
            Frame(identify ? "identifyCondition" : "chooseTreatment");
            string[] choices = identify ? game.Lesson.Diagnoses : game.Lesson.Treatments(game.Room);
            // The right answer moves between rooms and replays, so position never gives it away.
            int shift = (game.Room * 2 + game.Data.attempts[game.Room] + 1) % choices.Length;
            choices = choices.Skip(shift).Concat(choices.Take(shift)).ToArray();
            string key = identify ? game.DiagnosisFeedback ?? game.Subtitle ?? game.Choice.key : "treatmentSelect";
            Text(new Rect(326, 183, 628, 67), T(key), 20, Teal, true);
            ConditionPanel(new Rect(326, 263, 628, 106));
            buttonSize = 18;
            for (int i = 0; i < choices.Length; i++)
                if (Button(Mirror(new Rect(326 + i % 2 * 319, 392 + i / 2 * 59, 305, 51)), choices[i]))
                    game.Choose(choices[i]);
            buttonSize = 20;
            BackButton();
        }

        void ConditionPanel(Rect area)
        {
            var condition = game.Attempt.Condition;
            Bar(area, Slate);
            var label = new Rect(area.x + 12, area.y + 6, area.width - 24, 40);
            Text(label, T("simCondition") + " · " + T(condition.Level), 17, Teal, true);
            Meter(new Rect(label.x, area.y + 49, label.width, 6), condition.Bar);
            Text(new Rect(label.x, area.y + 60, label.width, 45),
                T(condition.Responsive) + " · " + T(condition.Breathing) + " · " + T(condition.Bleeding), 14, White, true);
        }

        void Consequence()
        {
            Bar(new Rect(209, 461, 862, 204), Navy);
            Bar(new Rect(209, 461, 862, 4), new Color(.91f, .58f, .36f));
            Text(new Rect(238, 466, 804, 54), T("whatIf"), 28, Teal);
            Text(new Rect(238, 522, 804, 68), T("preview." + game.PreviewChoice), 18, White, true);
            if (Button(Mirror(new Rect(238, 607, 296, 42)), "retryTreatment")) game.Back();
        }

        void Breathing()
        {
            Bar(new Rect(310, 541, 660, 136), Navy);
            Text(new Rect(334, 550, 612, 47), T("lookListen"), 17, White, true, true);
            if (Button(Mirror(new Rect(345, 617, 386, 46)), "recordBreathing")) game.FinishBreathing();
        }

        void AedWork()
        {
            Bar(new Rect(303, 552, 674, 115), Navy);
            var phase = game.Attempt.Aed;
            string heading = game.HasPadInHand ? "padAim" : phase == AedPhase.Pads ?
                (!game.Attempt.Has("bareChest") ? "bareChest" :
                 game.Attempt.Has("padA") && game.Attempt.Has("padB") ? "aedPadsSet" : "pickPad") : "aed." + phase;
            Text(new Rect(322, 560, 636, 39), T(heading), 20, Teal, true, true);
            string feedback = game.Feedback;
            if (feedback == "padRetry" || feedback.StartsWith("need.", StringComparison.Ordinal))
                Text(new Rect(325, 606, 630, 49), T(feedback), 16, White, true, true);
            if (phase == AedPhase.Analyzing)
                Meter(new Rect(341, 617, 598, 7), 1 - game.AnalysisRemaining / 3);
        }

        void Placement()
        {
            Bar(new Rect(350, 583, 580, 89), Navy);
            Text(new Rect(370, 593, 540, 64), T(game.Feedback == "placement.retry" ? game.Feedback : "placementAim"),
                18, White, true, true);
        }

        void Rhythm()
        {
            var rate = game.Rhythm.Rate;
            Bar(new Rect(323, 532, 634, 133), Navy);
            Text(new Rect(344, 542, 592, 34), T("rhythm"), 20, Teal, false, true);
            Meter(new Rect(367, 580, 546, 7), game.BeatFraction);
            // 80 to 140 a minute, with the 100 to 120 target band.
            Bar(new Rect(367, 599, 546, 10), Slate);
            Bar(Mirror(new Rect(367 + 546 / 3f, 599, 546 / 3f, 10)), Teal);
            if (rate > 0)
                Bar(Mirror(new Rect(364 + 546 * Mathf.Clamp01((rate - 80) / 60), 594, 6, 20)), rate < 100 || rate > 120 ? Amber : White);
            string indicator = rate == 0 ? "rhythmInfoShort" : rate < 100 ? "slow" : rate > 120 ? "fast" : "target";
            Text(new Rect(344, 621, 592, 38), (rate > 0 ? Mathf.RoundToInt(rate).ToString() + " · " : "") +
                T(indicator), 16, Quiet, true, true);
        }

        void Results()
        {
            if (game.Attempt != null && !game.Data.Complete)
            {
                Frame("results");
                var attempt = game.Attempt;
                Text(Mirror(new Rect(326, 196, 190, 74)), attempt.Score + "%", 54, Teal);
                Text(Mirror(new Rect(526, 200, 428, 34)), T(Rating(attempt.Score)), 22, White, true);
                string best = game.PreviousBest < 0 ? T("firstRecord") : attempt.Score > game.PreviousBest ? T("newBest") :
                    T("bestSoFar") + " " + game.Data.best[game.Room] + "%";
                Text(Mirror(new Rect(526, 236, 428, 30)), best, 17, attempt.Score > game.PreviousBest ? Amber : Quiet);
                Text(new Rect(326, 277, 628, 30), T("objectivesDone") + " " + attempt.Progress + "/" + attempt.Total +
                    "   •   " + T("corrections") + " " + attempt.Mistakes, 16, Quiet);
                ReadingPanel(new Rect(326, 314, 628, 262), Debrief() + "\n\n" + T("book" + game.Room), 18, White);
            }
            else
            {
                Frame("results");
                for (int i = 0; i < TrainingProgress.RoomCount; i++)
                {
                    float y = 190 + 31 * i;
                    Text(Mirror(new Rect(326, y, 475, 31)), T("room" + i), 18, White);
                    Text(Mirror(new Rect(826, y, 126, 31)), game.Data.best[i] + "%", 18, Teal);
                }
                Text(new Rect(326, 412, 628, 46), T("overall") + "  " + Mathf.RoundToInt((float)game.Data.best.Average()) + "%", 24, Teal);
                ReadingPanel(new Rect(326, 462, 628, 115), game.InRoom ? Debrief() : T("takeaway"), 18, Quiet);
            }
            bool next = game.InRoom && game.Room < TrainingProgress.RoomCount - 1 && game.Data.Unlocked(game.Room + 1);
            buttonSize = next ? 16 : 18;
            float width = next ? 148 : 201, step = width + 12;
            if (Button(Mirror(new Rect(326, 588, width, 44)), "hub")) game.ReturnHub();
            if (game.InRoom && Button(Mirror(new Rect(326 + step, 588, width, 44)), "replay")) game.Enter(game.Room);
            if (Button(Mirror(new Rect(326 + step * 2, 588, width, 44)), next ? "handbookShort" : "handbook")) game.OpenHandbook();
            if (next && Button(Mirror(new Rect(326 + step * 3, 588, width, 44)), "nextRoom")) game.Enter(game.Room + 1);
            buttonSize = 20;
        }

        static string Rating(int score) => score >= 90 ? "rating.excellent" : score >= 70 ? "rating.good" : "rating.review";

        string Debrief()
        {
            var attempt = game.Attempt;
            string review = attempt.Corrections.Count == 0 ? T("reviewNone") :
                T("reviewTitle") + string.Concat(attempt.Corrections.Select(key => "\n• " + T("wrong." + key)));
            return T("elapsed") + " " + Clock(attempt.Condition.Elapsed) + "\n" +
                T(attempt.Condition.Delayed ? "debriefDelay" : "ok.handover") + "\n\n" + review;
        }

        // Corner brackets around the next useful object, or an edge marker pointing toward it.
        void HintMarker(Station hint)
        {
            var contact = hint.GetComponent<Collider>();
            Vector3 world = contact ? contact.bounds.center : hint.PromptPoint;
            Vector3 view = game.player.eyes.WorldToViewportPoint(world);
            bool visible = view.z > 0 && view.x > .03f && view.x < .97f && view.y > .05f && view.y < .95f;
            float pulse = Mathf.Sin(Time.unscaledTime * 4) * 3;
            if (visible)
            {
                float cx = view.x * W, cy = (1 - view.y) * H, r = 21 + pulse;
                foreach (int sx in new[] { -1, 1 })
                    foreach (int sy in new[] { -1, 1 })
                    {
                        Bar(new Rect(cx + sx * r - (sx > 0 ? 10 : 0), cy + sy * r - (sy > 0 ? 2 : 0), 10, 2), Teal);
                        Bar(new Rect(cx + sx * r - (sx > 0 ? 2 : 0), cy + sy * r - (sy > 0 ? 10 : 0), 2, 10), Teal);
                    }
                float label = cy + r + 4;
                if (label + 24 > 566 || label + 24 > SpeechTop && SpeechShown) label = cy - r - 28;   // keep clear of the speech panel
                Text(new Rect(cx - 70, label, 140, 24), T("hintNext"), 13, Teal, false, true);
                return;
            }
            Vector2 direction = new(view.x - .5f, view.y - .5f);
            if (view.z < 0) direction = -direction;
            if (direction.sqrMagnitude < .0001f) direction = Vector2.down;
            direction /= Mathf.Max(Mathf.Abs(direction.x) / .44f, Mathf.Abs(direction.y) / .18f);
            float ex = (.5f + direction.x) * W, ey = (.5f - direction.y) * H;
            Bar(new Rect(ex - 9, ey - 9, 18, 18), Teal);
            Bar(new Rect(ex - 5, ey - 5, 10, 10), Navy);
            float edgeLabel = ey + 12 + pulse;
            if (edgeLabel + 24 > SpeechTop && SpeechShown) edgeLabel = ey - 38;
            Text(new Rect(Mathf.Clamp(ex - 70, 10, W - 150), edgeLabel, 140, 24), T("hintNext"), 13, Teal, false, true);
        }

        const float SpeechTop = 502;
        string spoken;
        float spokenAt;
        // The hold timer uses the same band, and matters more while a hold is under way.
        bool SpeechShown => !string.IsNullOrEmpty(game.Subtitle) && game.HoldFraction <= 0 &&
            (game.Verifying || Time.unscaledTime - spokenAt < 9);

        static string Clock(float seconds) => TimeSpan.FromSeconds(seconds).ToString(@"mm\:ss");

        void Hud()
        {
            if (spoken != game.Subtitle) { spoken = game.Subtitle; spokenAt = Time.unscaledTime; }
            if (game.InRoom)
            {
                ConditionPanel(Mirror(new Rect(829, 22, 428, 117)));
                Bar(Mirror(new Rect(829, 145, 428, 34)), new Color(.047f, .09f, .14f, .82f));   // keeps the timer off wall signs
                Text(Mirror(new Rect(842, 147, 405, 30)), T("elapsed") + "  " + Clock(game.Attempt.Condition.Elapsed), 17, White);
                string equipment = game.Attempt.GlovesWorn ? T("glovesOn") : "";
                if (game.Attempt.Equipment != null) equipment += "  " + T(game.Attempt.Equipment);
                if (equipment.Length > 0)
                    Text(Mirror(new Rect(830, 187, 425, 41)), equipment.Trim(), 16, Teal, true);
            }
            var top = Mirror(new Rect(23, 22, 466, 133));
            Bar(top, Navy);
            Text(Mirror(new Rect(39, 34, 434, 41)), game.InRoom ? Place : T("facility"), 22, Teal, true);
            if (game.InRoom)
            {
                Text(Mirror(new Rect(39, 76, 434, 50)), T(Objective), 18, White, true);
                Meter(Mirror(new Rect(39, 130, 434, 5)), game.Attempt.Progress / (float)game.Attempt.Total);
            }
            else
            {
                Text(Mirror(new Rect(39, 77, 434, 43)), T("completed") + "   " + game.Data.finished.Count(x => x) + " / " + TrainingProgress.RoomCount, 19, White);
                Meter(Mirror(new Rect(39, 130, 434, 5)), game.Data.finished.Count(x => x) / (float)TrainingProgress.RoomCount);
            }
            Bar(new Rect(635, 359, 11, 2), White);
            Bar(new Rect(639, 355, 2, 10), White);
            var target = game.InteractionTarget;
            var hint = game.CloseView ? null : game.Hint;
            if (hint && hint != target) HintMarker(hint);
            if (target)
            {
                string key = target.kind == StationKind.Aed ? "aed." + game.Attempt.Aed : target.key;
                string verb = target.kind == StationKind.Hold ? "hold" : target.kind is StationKind.Rhythm or StationKind.Action or StationKind.Aed ? "treat" : "interact";
                Vector3 point = game.player.eyes.WorldToViewportPoint(target.PromptPoint);
                float x = Mathf.Clamp(point.x * W + 30, 35, 935);
                float y = Mathf.Clamp((1 - point.y) * H - 63, 238, 392);
                Bar(new Rect(x, y, 302, 73), Navy);
                if (target == hint) Bar(new Rect(Ar ? x + 298 : x, y, 4, 73), Teal);
                Text(new Rect(x + 10, y + 3, 282, 41), T(key), 16, Teal, true);
                Text(new Rect(x + 10, y + 44, 282, 25), T(verb), 14, White);
                if (game.HoldFraction > 0)
                {
                    Bar(new Rect(360, 440, 560, 82), Navy);
                    Meter(new Rect(395, 456, 490, 5), game.HoldFraction);
                    Text(new Rect(370, 470, 540, 46), T(target.key == "cool" ? "coolInfo" : target.key == "rinse" ? "rinseInfo" : "pressureInfo") + " · " + Clock(target.seconds * (1 - game.HoldFraction)), 16, White, true, true);
                }
            }
            if (SpeechShown)
            {
                // What the casualty says, on its own panel above the feedback bar so it never runs into the
                // world behind it or the hint labels (long Arabic lines wrap onto a second line inside it).
                Bar(new Rect(140, SpeechTop, 1000, 60), new Color(.047f, .09f, .14f, .88f));
                Bar(new Rect(Ar ? 1136 : 140, SpeechTop, 4, 60), Teal);
                Text(new Rect(162, SpeechTop + 4, 956, 52), T(game.Subtitle), 18, White, true, true);
            }
            Bar(new Rect(23, 603, 1234, 92), Navy);
            int tone = TrainingGame.FeedbackTone(game.Feedback);
            if (tone != 0)
            {
                // A short flash marks new feedback; the thin accent stays to show whether it confirms or corrects.
                float flash = 1 - Mathf.Clamp01((Time.unscaledTime - game.FeedbackChangedAt) / .7f);
                Color accent = tone > 0 ? Teal : Amber;
                Bar(new Rect(23, 603, 1234, 3 + 5 * flash), accent);
            }
            Text(new Rect(42, 611, 1196, 82), T(game.Feedback), 19, White, true);
            string footer = game.Room >= 1 ? T("phoneKey") + "   •   " + T("controls") : T("controls");
            // The controls line is a reminder, not a fixture: hub only, and the first seconds of a room.
            if (!game.InRoom || Time.unscaledTime - game.RoomEnteredAt < 12)
            {
                Bar(new Rect(23, 566, 1234, 34), Navy);
                Text(new Rect(42, 567, 1196, 30), footer, 15, Quiet);
            }
            if (game.InRoom && game.Attempt.Progress > 0 && Time.unscaledTime - game.ObjectiveDoneAt < 2.2f)
            {
                Bar(new Rect(470, 196, 340, 44), Navy);
                Bar(new Rect(470, 236, 340 * Mathf.Clamp01((Time.unscaledTime - game.ObjectiveDoneAt) / 2.2f), 4), Teal);
                Text(new Rect(480, 200, 320, 34), T("objectiveDone") + "  " + game.Attempt.Progress + "/" + game.Attempt.Total, 18, Teal, false, true);
            }
            if (game.InRoom && game.Attempt.Progress == 0 && !game.CloseView && !target && Time.unscaledTime - game.RoomEnteredAt < 4.5f)
            {
                Bar(new Rect(340, 214, 600, 128), Navy);
                Bar(new Rect(340, 214, 600, 4), Teal);
                Text(new Rect(362, 228, 556, 44), Place, 28, White, false, true);
                Text(new Rect(362, 276, 556, 56), T("firstStep") + " " + T(Objective), 18, Teal, true, true);
            }
            if (game.Room == 2 && game.Attempt.Blows > 0)
            {
                Bar(Mirror(new Rect(23, 164, 466, 38)), Navy);
                Text(Mirror(new Rect(39, 170, 428, 40)), string.Format(T("chokingCount"), game.Attempt.Blows, game.Attempt.Thrusts),
                    17, Teal);
            }
        }
    }
}
