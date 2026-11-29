using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace FirstResponse
{
    // Opt-in standalone regression driver. It uses an isolated save directory and the
    // same camera, physics and interaction entry points as the retail controls.
    public sealed class StandaloneVerification : MonoBehaviour
    {
        TrainingGame game;
        string directory;

        internal static string OutputDirectory
        {
            get
            {
                string[] args = Environment.GetCommandLineArgs();
                int index = Array.IndexOf(args, "-fr-smoke");
                return index >= 0 && index + 1 < args.Length ? Path.GetFullPath(args[index + 1]) : null;
            }
        }

        internal static void Begin(TrainingGame game, string output)
        {
            var runner = game.gameObject.AddComponent<StandaloneVerification>();
            runner.game = game;
            runner.directory = output;
            runner.StartCoroutine(runner.Run());
        }

        IEnumerator Run()
        {
            var flow = PathThroughTraining();
            while (true)
            {
                object next;
                try
                {
                    if (!flow.MoveNext()) break;
                    next = flow.Current;
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                    Application.Quit(1);
                    yield break;
                }
                yield return next;
            }
            Debug.Log("FIRST RESPONSE SMOKE PASSED");
            Application.Quit(0);
        }

        IEnumerator PathThroughTraining()
        {
            Directory.CreateDirectory(directory);
            Check(game.Mode == ScreenMode.Language, "first launch language choice");
            Check(game.Data.Unlocked(0) && !game.Data.Unlocked(1), "initial progression");
            yield return Snapshot("01-language.png");
            game.Language(false);
            Check(game.Mode == ScreenMode.Menu, "English main menu");
            yield return Snapshot("02-menu-en.png");
            game.OpenSettings();
            game.Language(true);
            game.SetVolume(.67f);
            game.Back();
            Check(TrainingProgress.Load().language == "ar" && Mathf.Approximately(TrainingProgress.Load().volume, .67f), "settings round trip");
            yield return Snapshot("03-menu-ar.png");
            bool realistic = Environment.GetCommandLineArgs().Contains("-fr-realistic");
            game.ChangeDifficulty(realistic ? TrainingDifficulty.Realistic : TrainingDifficulty.Assisted);
            game.ReturnHub();
            Check(TrainingProgress.Load().difficulty == game.Data.difficulty, "difficulty preference persisted");
            var door = game.doors[0];
            MoveTo(door.transform.position + new Vector3(0, .04f, -1.7f), door.transform.position + new Vector3(0, 1.1f, 0));
            Check(game.player.FindStation() == door, "door camera raycast");
            game.Interact(door);
            yield return new WaitForSeconds(.85f);
            Check(Quaternion.Angle(door.movingDoor.localRotation, Quaternion.identity) > 80, "door hinge animation");
            for (int i = 0; i < 50 && !game.InRoom; i++)
            {
                game.player.Move(Vector3.forward, .02f);
                yield return new WaitForFixedUpdate();
            }
            Check(game.Room == 0, "player entered door trigger");
            Check(game.Assisted != realistic, "selected room difficulty");
            Check(game.ActiveCasualty.model, "rigged adult mesh");
            Check(game.GetComponent<TrainingInterface>().document.rootVisualElement != null, "UI Toolkit root initialized");
            Vector3 start = game.player.transform.position;
            for (int i = 0; i < 35; i++) game.player.Move(Vector3.back, .02f);
            Check(game.player.transform.position.z < start.z - .7f && game.player.transform.position.z > game.roomSpawns[0].position.z - 1.5f, "player movement and back-wall collision");
            yield return Snapshot("04-kitchen-ar.png");
            At("stove");
            At("inspect");
            Check(game.Mode == ScreenMode.Identify, "separate diagnosis screen");
            game.Choose("flame");
            Check(game.Mode == ScreenMode.Identify && game.DiagnosisFeedback == "wrong.flame", "incorrect diagnosis keeps assessment open");
            game.Choose("oil");
            Check(game.Mode == ScreenMode.Treatment, "correct diagnosis opens treatment screen");
            yield return Snapshot("04b-treatment-ar.png");
            game.Choose("paste");
            Check(game.Mode == ScreenMode.Consequence && game.ActiveCasualty.Preview, "toothpaste consequence preview");
            float frozen = game.Attempt.Condition.Elapsed;
            yield return Snapshot("04c-consequence-ar.png");
            Check(Mathf.Approximately(game.Attempt.Condition.Elapsed, frozen) && game.Attempt.Mistakes == 2 && !game.Attempt.Has("cool"),
                "preview freezes clock and preserves live treatment");
            game.Back();
            game.Choose("cool");
            Check(game.Mode == ScreenMode.Play && !game.Attempt.Has("cool"), "treatment selection requires real interaction");
            At("faucet");
            Check(game.faucet.water.isPlaying && game.faucet.cue.isPlaying, "faucet particles and audio");
            var cool = Find("cool");
            game.TickHold(cool, true, 4f);
            Check(game.HoldFraction == 0, "cooling cannot progress before skin contact");
            game.ToggleTreatmentView();
            Check(game.CloseView && game.player.FindStation() == cool, "sink camera aims at actual treatment collider");
            yield return new WaitForSeconds(1.2f);
            yield return Snapshot("05a-contact-check.png");
            var actor = game.ActiveCasualty;
            Check(actor.CoolingContact, "injured skin aligned with the stream: " +
                Vector3.Distance(actor.injuryContact.position, actor.coolingTarget.position).ToString("F3") + " m; " +
                "shoulder-to-stream " + Vector3.Distance(actor.upperArm.position, actor.coolingTarget.position).ToString("F3") +
                " m, joint " + actor.injuryContact.position.ToString("F3") + ", target " + actor.coolingTarget.position.ToString("F3"));
            game.TickHold(cool, true, 4f);
            yield return Snapshot("05-cooling-ar.png");
            game.TickHold(cool, true, 8.2f);
            Check(game.Attempt.Has("cool") && !game.faucet.water.isPlaying, "cooling ends at the physical timer");
            game.ToggleTreatmentView();
            At("jewelry");
            var covering = At("coverpack");
            Check(covering.pickup.isKinematic && !covering.pickup.detectCollisions, "rigidbody equipment pickup");
            yield return new WaitForFixedUpdate();
            At("cover");
            At("assessment");
            Finish(0);
            Check(game.Data.best[0] == 88, "corrected mistake score");
            game.Language(false);
            game.Enter(1);
            Check(game.ActiveCasualty.bleeding, "workshop wound VFX configured");
            yield return new WaitForSeconds(.35f);
            Check(game.ActiveCasualty.bleeding.isPlaying, "workshop blood droplets active");
            Find("pressure");
            game.ToggleTreatmentView();
            yield return Snapshot("06a-workshop-bleed.png");
            game.ToggleTreatmentView();
            game.AdvanceScenario(34);
            Check(game.Attempt.Condition.Delayed && game.Attempt.Condition.Stage == 1, "simulated untreated bleeding deterioration");
            At("pressure", hold: true);
            Check(game.Attempt.Has("pressure") && !game.Attempt.Has("call") && game.Attempt.Condition.Controlled, "direct pressure available immediately");
            At("call"); At("scene"); At("inspect"); game.Choose("severeBleeding"); game.Choose("pressure"); At("monitor");
            yield return Snapshot("06-workshop-en.png");
            Finish(1);

            game.Enter(2);
            At("scene");
            At("call");
            At("airway"); game.Choose("severeChoking"); game.Choose("water");
            Check(game.Mode == ScreenMode.Consequence && game.Feedback == "wrong.water", "choking wrong-action feedback");
            game.Back(); game.Choose("blow");
            At("thrust");
            Check(game.Attempt.Thrusts == 0 && game.Feedback == "need.blow", "invalid early thrust blocked");
            for (int i = 0; i < 5; i++) At("blow");
            for (int i = 0; i < 3; i++) At("thrust");
            At("blow");
            Check(game.Attempt.Has("clear") && game.Attempt.Blows == 5 && game.Feedback == "need.stop", "choking treatment stops after clearance");
            At("monitor");
            yield return Snapshot("07-restaurant-en.png");
            Finish(2);

            game.Enter(3);
            At("call"); At("scene"); At("response");
            At("breathing"); game.Choose("normal"); game.Choose("wrongcpr");
            Check(game.Mode == ScreenMode.Consequence && game.Feedback == "wrong.wrongcpr", "normal-breathing CPR feedback");
            game.Back(); game.Choose("recovery");
            At("recovery");
            yield return new WaitForSeconds(.8f);
            Check(game.casualties[3].animator.GetCurrentAnimatorStateInfo(0).IsName("Recovery"), "Animator recovery transition");
            At("monitor");
            yield return Snapshot("08-recovery-en.png");
            Finish(3);

            game.Enter(4);
            At("scene"); At("response");
            At("breathing"); game.Back();
            At("call");
            At("cpr");
            Check(game.Mode == ScreenMode.Placement && game.CloseView, "CPR available before AED pickup and diagnosis choice");
            Check(game.ActiveCasualty.placementOutline.gameObject.activeSelf == !realistic, "CPR outline is Assisted only");
            yield return Snapshot("09a-placement.png");
            VerifyPlacement();
            game.ApplyCompression(0);
            game.ApplyCompression(.83f);
            Check(game.Rhythm.Rate < 100, "slow CPR feedback rate");
            for (int i = 0; i < 10; i++) game.ApplyCompression(2.5f + i * 60f / 110);
            Check(game.Attempt.Has("cpr") && game.Mode == ScreenMode.Play && Mathf.Abs(game.Rhythm.Rate - 110) < .5f, "CPR rhythm completion");
            At("aed"); At("aedPowerButton"); At("aed");
            Check(game.Attempt.Aed == AedPhase.Pads && game.Feedback == "need.pads", "AED rejects missing pads");
            At("padA"); At("padB"); At("aed"); At("aed");
            Check(game.Attempt.Aed == AedPhase.Analyzing && !game.Attempt.Has("shock"), "AED analysis interlock");
            yield return new WaitForSeconds(3.2f);
            Check(game.Attempt.Aed == AedPhase.ClearShock && !game.Attempt.Has("shock"), "shock advice requires clearance");
            At("aed"); At("aedShockButton");
            Check(game.Attempt.Aed == AedPhase.Resume, "simulated shock");
            At("cpr");
            yield return Snapshot("09-cpr-en.png");
            for (int i = 0; i < 8; i++) game.ApplyCompression(i * 60f / 110);
            Check(game.Attempt.Has("resume"), "post-shock CPR");
            Finish(4);
            yield return Snapshot("10-results-en.png");
            Check(TrainingProgress.Load().Complete, "completion persisted to disk");
            game.Enter(2);
            At("scene"); At("airway"); game.Choose("severeChoking"); game.Choose("blow"); At("call");
            for (int i = 0; i < 5; i++) At("blow");
            At("thrust"); At("thrust"); At("thrust");
            Check(game.Attempt.ChokingUnresponsive && game.Attempt.Thrusts == 2, "unresponsive choking interlock");
            At("chokeCpr"); VerifyPlacement();
            for (int i = 0; i < 10; i++) game.ApplyCompression(i * 60f / 110);
            Check(game.Attempt.Has("chokeCpr"), "choking collapse CPR");
            Finish(2);
            game.Enter(0);
            Check(game.Attempt.Progress == 0 && game.Data.best[0] == 88 && game.Data.finished[0], "room replay preserves record");
            game.ResetProgress();
            Check(!TrainingProgress.Load().finished[0] && game.Data.Unlocked(0) && !game.Data.Unlocked(1), "confirmed reset state persists");
        }

        void VerifyPlacement()
        {
            Vector3 origin = game.player.eyes.transform.position;
            var sternum = game.ActiveCasualty.sternum;
            Check(!game.TryPlaceHands(new Ray(origin, sternum.position + sternum.right * .20f - origin)), "incorrect hand placement rejected");
            Check(game.TryPlaceHands(new Ray(origin, sternum.position - origin)) && game.Mode == ScreenMode.Rhythm,
                "centered hand placement starts CPR");
        }

        IEnumerator Snapshot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            if (screenshot) File.WriteAllBytes(Path.Combine(directory, name), screenshot.EncodeToPNG());
            else Debug.LogError("Screenshot unavailable: " + name);
            Destroy(screenshot);
            yield return new WaitForSeconds(.19f);
        }

        void Finish(int room)
        {
            At("handover");
            Check(game.Mode == ScreenMode.Results && game.Data.finished[room], "room " + (room + 1) + " handover");
            if (room < 4) Check(game.Data.Unlocked(room + 1), "unlock next room");
            Debug.Log("FIRST RESPONSE ROOM " + (room + 1) + " PASSED");
        }

        Station Find(string key)
        {
            var station = game.roomSpawns[game.Room].parent.GetComponentsInChildren<Station>()
                .Single(item => item.key == key);
            var region = game.roomSpawns[game.Room].parent.position;
            Physics.SyncTransforms();
            Vector3 center = station.GetComponent<Collider>().bounds.center;
            foreach (float radius in new[] { 1.26f, 1.85f, 2.5f })
            {
                foreach (float angle in new[] { 180, 156, 204, 132, 228, 90, 270, 45, 315, 0 })
                {
                    float rad = angle * Mathf.Deg2Rad;
                    Vector3 point = new(center.x + Mathf.Sin(rad) * radius, .04f, center.z + Mathf.Cos(rad) * radius);
                    if (Mathf.Abs(point.x - region.x) > 5.8f || Mathf.Abs(point.z - region.z) > 5.4f) continue;
                    if (Physics.CheckCapsule(point + Vector3.up * .33f, point + Vector3.up * 1.58f, .29f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                    MoveTo(point, center);
                    if (game.player.FindStation() == station)
                    {
                        game.player.RefreshFocus();
                        return station;
                    }
                }
            }
            throw new InvalidOperationException("No reachable camera ray for " + key + " in room " + game.Room + " at " + center + " (" + game.Attempt.Aed + ")");
        }

        Station At(string key, bool hold = false)
        {
            var station = Find(key);
            if (hold) game.TickHold(station, true, station.seconds + .1f);
            else game.Interact(station);
            return station;
        }

        void MoveTo(Vector3 location, Vector3 interest)
        {
            var player = game.player;
            var motor = player.GetComponent<CharacterController>();
            motor.enabled = false;
            player.transform.position = location;
            motor.enabled = true;
            Vector3 direction = interest - player.eyes.transform.position;
            player.transform.rotation = Quaternion.LookRotation(new Vector3(direction.x, 0, direction.z));
            player.eyes.transform.rotation = Quaternion.LookRotation(direction);
            Physics.SyncTransforms();
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("Standalone verification: " + message);
        }
    }
}
