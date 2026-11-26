using System;
using System.Linq;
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
        TrainingGame game;
        GUIStyle label, button, flow;
        ArabicGlyphRenderer arabic;
        Texture2D normal, hovered, selected;
        int bookIndex;
        bool Ar => game.Text.Arabic;

        void Awake() => game = GetComponent<TrainingGame>();

        void Init()
        {
            arabic = new ArabicGlyphRenderer();
            normal = Swatch(Slate);
            hovered = Swatch(new Color(.15f, .34f, .37f));
            selected = Swatch(new Color(.12f, .32f, .32f));
            label = new GUIStyle(GUI.skin.label) { font = game.LocalFont, richText = false, padding = new RectOffset() };
            flow = new GUIStyle(label);
            foreach (int size in new[] { 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 28, 33, 34, 56 })
                game.LocalFont.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789", size);
            button = new GUIStyle(GUI.skin.button) { font = game.LocalFont, padding = new RectOffset(17, 17, 0, 0), fontSize = 20 };
            button.normal.background = normal;
            button.hover.background = hovered;
            button.active.background = selected;
            button.normal.textColor = White;
            button.hover.textColor = White;
            button.active.textColor = Teal;
        }

        static Texture2D Swatch(Color color)
        {
            var swatch = new Texture2D(1, 1);
            swatch.SetPixel(0, 0, color);
            swatch.Apply();
            return swatch;
        }

        void OnGUI()
        {
            if (game.Text == null || !game.LocalFont) return;
            if (label == null) Init();
            float scale = Mathf.Min(Screen.width / W, Screen.height / H);
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - W * scale) / 2, (Screen.height - H * scale) / 2), Quaternion.identity, Vector3.one * scale);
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
                case ScreenMode.Choice: Choices(); break;
                case ScreenMode.Rhythm: Rhythm(); break;
                case ScreenMode.Results: Results(); break;
                case ScreenMode.Credits:
                    Frame("credits");
                    Text(new Rect(326, 237, 628, 244), T("creditbody"), 24, White, true);
                    BackButton();
                    break;
            }
            GUI.matrix = old;
        }

        string T(string key) => game.Text.Get(key);
        Rect Mirror(Rect r) => Ar ? new Rect(W - r.xMax, r.y, r.width, r.height) : r;

        void Text(Rect r, string value, int size, Color color, bool wrap = false, bool center = false)
        {
            var style = wrap ? flow : label;
            style.fontSize = size;
            style.normal.textColor = color;
            style.wordWrap = wrap && !Ar;
            style.alignment = center ? TextAnchor.MiddleCenter : Ar ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            if (Ar)
            {
                string visual = wrap ? game.Text.Wrap(value, line => arabic.Measure(line, size), r.width - 6) : game.Text.Visual(value);
                arabic.Draw(r, visual, size, color, center, center);
            }
            else GUI.Label(r, value, style);
        }

        bool Button(Rect r, string key, bool enabled = true)
        {
            button.alignment = Ar ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            GUI.enabled = enabled;
            bool pressed = GUI.Button(r, Ar ? "" : T(key), button);
            if (Ar) arabic.Draw(new Rect(r.x + 16, r.y, r.width - 32, r.height),
                game.Text.Visual(T(key)), button.fontSize, enabled ? White : Quiet, false, true);
            GUI.enabled = true;
            return pressed;
        }

        bool ArabicOption(Rect r)
        {
            bool pressed = GUI.Button(r, "", button);
            arabic.Draw(r, ArabicDisplay.Reorder("العربية"), button.fontSize, White, true, true);
            return pressed;
        }

        static void Bar(Rect r, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = previous;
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
            game.Text.Arabic = true;
            Text(new Rect(326, 196, 628, 68), T("select"), 28, Teal);
            game.Text.Arabic = false;
            if (Button(new Rect(326, 286, 294, 68), "English")) game.Language(false);
            if (ArabicOption(new Rect(660, 286, 294, 68))) game.Language(true);
            Text(new Rect(326, 388, 628, 108), T("disclaimer"), 18, Quiet, true);
            game.Text.Arabic = true;
            Text(new Rect(326, 504, 628, 119), T("disclaimer"), 18, Quiet, true);
            game.Text.Arabic = game.Data.language == "ar";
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
            Text(Mirror(new Rect(47, 504, 460, 184)), T("disclaimer"), 18, Quiet, true);
        }

        void Levels()
        {
            Frame("levels");
            for (int i = 0; i < 5; i++)
            {
                float y = 195 + i * 63;
                if (Button(Mirror(new Rect(326, y, 433, 45)), "room" + i, game.Data.Unlocked(i))) game.Enter(i);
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
            float result = GUI.HorizontalSlider(new Rect(329, y + 42, 623, 30), value, Ar ? high : low, Ar ? low : high);
            if (Mathf.Approximately(result, value)) return;
            change(result);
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
            for (int i = 0; i < 5; i++)
                if (Button(Mirror(new Rect(326 + i * 128, 187, 116, 40)), "0" + (i + 1))) bookIndex = i;
            Text(new Rect(326, 249, 628, 59), T("room" + bookIndex), 25, Teal, true);
            Text(new Rect(326, 319, 628, 224), T("book" + bookIndex), 21, White, true);
            BackButton();
        }

        string Objective => game.Attempt.Objective == "resume" ? "resumeCpr" : game.Attempt.Objective;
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

        void Choices()
        {
            Frame("choices");
            string[] choices = game.Choice.choices;
            Text(new Rect(326, 188, 628, 70), T(game.Subtitle ?? game.Choice.key), 21, Teal, true);
            button.fontSize = 17;
            for (int i = 0; i < choices.Length; i++)
                if (Button(Mirror(new Rect(326 + i % 2 * 319, 284 + i / 2 * 60, 305, 49)), choices[i].TrimStart('!')))
                    game.Choose(choices[i]);
            button.fontSize = 20;
            BackButton();
        }

        void Rhythm()
        {
            Frame(game.Room == 2 ? "chokeCpr" : "cpr");
            var rhythm = game.Rhythm;
            float rate = rhythm.Rate;
            Text(new Rect(326, 198, 628, 48), T("rhythm"), 25, Teal, true);
            Meter(new Rect(326, 267, 628, 11), game.BeatFraction);
            Text(new Rect(326, 316, 628, 65), (rate > 0 ? Mathf.RoundToInt(rate).ToString() : "—") + "   " + T("rate"), 34, White);
            string indicator = rate == 0 ? "rhythm" : rate < 100 ? "slow" : rate > 120 ? "fast" : "target";
            Text(new Rect(326, 391, 628, 50), T(indicator), 22, Teal, true);
            Text(new Rect(326, 462, 628, 108), T(game.Room == 2 ? "chokeRhythmInfo" : "rhythmInfo"), 19, Quiet, true);
            BackButton();
        }

        void Results()
        {
            if (game.Attempt != null && !game.Data.Complete)
            {
                Frame("results");
                Text(new Rect(326, 209, 628, 65), T("score") + "   " + game.Attempt.Score + "%", 33, Teal);
                Text(new Rect(326, 282, 628, 70), T("ok.handover"), 20, White, true);
                Text(new Rect(326, 362, 628, 165), T("book" + game.Room), 19, Quiet, true);
            }
            else
            {
                Frame("results");
                for (int i = 0; i < 5; i++)
                {
                    float y = 195 + 43 * i;
                    Text(Mirror(new Rect(326, y, 475, 40)), T("room" + i), 21, White);
                    Text(Mirror(new Rect(826, y, 126, 40)), game.Data.best[i] + "%", 21, Teal);
                }
                Text(new Rect(326, 414, 628, 48), T("overall") + "  " + Mathf.RoundToInt((float)game.Data.best.Average()) + "%", 25, Teal);
                Text(new Rect(326, 471, 628, 105), T("takeaway"), 18, Quiet, true);
            }
            if (Button(Mirror(new Rect(326, 588, 195, 44)), "hub")) game.ReturnHub();
            if (game.InRoom && Button(Mirror(new Rect(536, 588, 195, 44)), "replay")) game.Enter(game.Room);
            if (Button(Mirror(new Rect(746, 588, 208, 44)), "handbook")) game.OpenHandbook();
        }

        void Hud()
        {
            var top = Mirror(new Rect(23, 22, 466, 133));
            Bar(top, Navy);
            Text(Mirror(new Rect(39, 34, 434, 41)), T(game.InRoom ? "room" + game.Room : "facility"), 22, Teal, true);
            if (game.InRoom)
            {
                Text(Mirror(new Rect(39, 76, 434, 50)), T(Objective), 18, White, true);
                Meter(Mirror(new Rect(39, 130, 434, 5)), game.Attempt.Progress / (float)game.Attempt.Total);
            }
            else
            {
                Text(Mirror(new Rect(39, 77, 434, 43)), T("completed") + "   " + game.Data.finished.Count(x => x) + " / 5", 19, White);
                Meter(Mirror(new Rect(39, 130, 434, 5)), game.Data.finished.Count(x => x) / 5f);
            }
            Bar(new Rect(635, 359, 11, 2), White);
            Bar(new Rect(639, 355, 2, 10), White);
            var target = game.player.Focused;
            if (target)
            {
                string key = target.kind == StationKind.Aed ? "aed." + game.Attempt.Aed : target.key;
                string verb = target.kind == StationKind.Hold ? "hold" : target.kind is StationKind.Rhythm or StationKind.Action or StationKind.Aed ? "treat" : "interact";
                Bar(new Rect(383, 389, 514, 72), Navy);
                Text(new Rect(395, 393, 490, 37), T(key), 21, Teal, false, true);
                Text(new Rect(398, 426, 484, 25), T(verb), 15, White, false, true);
                if (game.HoldFraction > 0)
                {
                    Meter(new Rect(395, 456, 490, 5), game.HoldFraction);
                    Text(new Rect(379, 472, 522, 54), T(target.key == "cool" ? "coolInfo" : "pressureInfo"), 16, White, true, true);
                }
            }
            if (!string.IsNullOrEmpty(game.Subtitle))
                Text(new Rect(235, 518, 810, 45), T(game.Subtitle), 19, White, true, true);
            Bar(new Rect(23, 563, 1234, 132), Navy);
            Text(new Rect(42, 572, 1196, 74), T(game.Feedback), 19, White, true);
            string footer = game.Room >= 1 ? T("phoneKey") + "   •   " + T("controls") : T("controls");
            Text(new Rect(42, 650, 1196, 40), footer, 15, Quiet, true);
            if (game.Room == 2 && game.Attempt.Blows > 0)
                Text(Mirror(new Rect(39, 170, 428, 54)), T("blow") + "  " + game.Attempt.Blows + "/5   •   " + T("thrust") + "  " + game.Attempt.Thrusts, 17, Teal, true);
            if (game.Room == 4 && game.AnalysisRemaining > 0)
                Meter(Mirror(new Rect(39, 175, 434, 6)), 1 - game.AnalysisRemaining / 3f);
            if (game.InRoom && game.Attempt.Equipment != null)
                Text(Mirror(new Rect(806, 37, 434, 44)), T("equipment") + "   " + T(game.Attempt.Equipment), 17, White, true);
        }
    }
}
