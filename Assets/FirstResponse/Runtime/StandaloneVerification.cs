using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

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
            game.SetMode(ScreenMode.Credits);
            Check((Resources.Load<TextAsset>("AssetCredits")?.text ?? "").Split('\n').Length > 20, "asset credits list");
            yield return Snapshot("credits-ar.png");
            game.Language(false);
            yield return Snapshot("credits-en.png");
            var shown = game.GetComponent<TrainingInterface>().document.rootVisualElement.Q<ScrollView>().Q<Label>().text;
            Check(TrainingInterface.Creators.Length == 5 && TrainingInterface.Creators.All(shown.Contains), "all five creators listed");
            var creditsPage = game.GetComponent<TrainingInterface>().document.rootVisualElement.Q<ScrollView>();
            Check(creditsPage != null, "scrollable credits page");
            creditsPage.scrollOffset = new Vector2(0, creditsPage.contentContainer.layout.height * .45f);
            yield return Snapshot("credits-models-en.png");
            creditsPage.scrollOffset = new Vector2(0, creditsPage.contentContainer.layout.height);
            yield return Snapshot("credits-textures-en.png");
            creditsPage.scrollOffset = Vector2.zero;
            game.Language(true);
            game.Back();
            Check(game.Mode == ScreenMode.Menu, "credits back to menu");
            game.ReturnHub();
            Check(game.Hint == game.doors[0] && game.Feedback == "hubTutorial", "hub tutorial and next-room hint");
            yield return ArrivalCapture("hub");
            foreach (var entrance in game.doors)
                foreach (int side in new[] {-1,1})
                {
                    Vector3 wall = entrance.transform.position + Vector3.right * side * 1.13f;
                    MoveTo(wall + Vector3.back + Vector3.up * .04f, wall + Vector3.up);
                    for (int step=0; step<35; step++) game.player.Move(Vector3.forward,.02f);
                    Check(game.player.transform.position.z < entrance.transform.position.z, "sealed side of " + entrance.key);
                }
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
            CheckHint("stove");
            yield return ArrivalCapture("room0");
            Check(game.ActiveCasualty.model, "rigged adult mesh");
            Check(game.GetComponent<TrainingInterface>().document.rootVisualElement != null, "UI Toolkit root initialized");
            Vector3 start = game.player.transform.position;
            for (int i = 0; i < 35; i++) game.player.Move(Vector3.back, .02f);
            Check(game.player.transform.position.z < start.z - .7f && game.player.transform.position.z > game.roomSpawns[0].position.z - 1.5f, "player movement and back-wall collision");
            yield return Snapshot("04-kitchen-ar.png");
            yield return CheckHands("burn");
            Check(game.stoveLight.enabled, "hot-hob lamp lit on arrival");
            yield return PropCapture("Range body", new Vector3(.35f, .55f, -1.55f), "r4-16-range-cooker");
            yield return PropCapture("Hot oil", new Vector3(.22f, .32f, -.30f), "r4-17-pan-hot-oil");
            yield return PropCapture("Gauze swab pouches", new Vector3(.10f, .26f, -.22f), "r4-18-gauze-pack");
            yield return PropCapture("Toothpaste tube", new Vector3(.08f, .17f, -.17f), "r4-19-toothpaste-tube");
            At("stove");
            CheckHint("spillBarrier");
            At("spillBarrier");
            Check(game.Attempt.Has("spillBarrier"), "spill barrier moved to the dry edge");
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
            yield return CloseCapture(game.ActiveCasualty.injuryContact.position, game.ActiveCasualty.injuryContact.up * .15f + Vector3.up * .05f, "04d-scald.png");
            yield return ReviewCapture(game.ActiveCasualty.injuryContact.position, game.ActiveCasualty.injuryContact.up * .2f + Vector3.up * .06f, "r4-01-toothpaste");
            Check(Mathf.Approximately(game.Attempt.Condition.Elapsed, frozen) && game.Attempt.Mistakes == 2 && !game.Attempt.Has("cool"),
                "preview freezes clock and preserves live treatment");
            game.Back();
            game.Choose("cool");
            Check(game.Mode == ScreenMode.Play && !game.Attempt.Has("cool"), "treatment selection requires real interaction");
            At("faucet"); At("faucet");
            Check(!game.faucet.water.isPlaying, "tap switched off"); At("faucet");
            Check(game.faucet.water.isPlaying && game.faucet.cue.isPlaying, "faucet particles and audio");
            Check(game.faucet.cue.clip.name == "TapWater" && game.faucet.cue.clip.length > 10, "recorded tap loop");
            var cool = Find("cool");
            game.TickHold(cool, true, 4f);
            Check(game.HoldFraction == 0, "cooling cannot progress before skin contact");
            Check(game.CloseView && game.player.FindStation() == cool, "sink camera aims at actual treatment collider");
            yield return new WaitForSeconds(1.2f);
            yield return Snapshot("05a-contact-check.png");
            var actor = game.ActiveCasualty;
            yield return SideCapture(actor.transform.position, "sink-clearance.png");
            Check(actor.CoolingContact, "injured skin aligned with the stream: " +
                Vector3.Distance(actor.injuryContact.position, actor.coolingTarget.position).ToString("F3") + " m; " +
                "shoulder-to-stream " + Vector3.Distance(actor.upperArm.position, actor.coolingTarget.position).ToString("F3") +
                " m, joint " + actor.injuryContact.position.ToString("F3") + ", target " + actor.coolingTarget.position.ToString("F3"));
            game.TickHold(cool, true, 4f);
            yield return Snapshot("05-cooling-ar.png");
            Check(actor.woundDecal && actor.woundDecal.gameObject.activeInHierarchy, "scald decal on the forearm");
            Check(game.faucet.water.transform.Find("Water swirling into the drain").GetComponent<ParticleSystem>().isPlaying, "water swirls into the drain");
            Check(actor.waterImpact.gameObject.activeInHierarchy, "foam where the stream meets the skin");
            yield return CloseCapture(actor.injuryContact.position, actor.injuryContact.up * .15f + Vector3.up * .12f, "05e-stream-on-burn.png");
            Check(actor.Wetness > .5f, "skin under the stream is wet (" + actor.Wetness.ToString("F2") + ")");
            yield return ReviewCapture(actor.injuryContact.position, actor.injuryContact.up * .2f + Vector3.up * .06f, "r4-02-burn-cooling");
            var swirl = game.faucet.water.transform.Find("Water swirling into the drain");
            yield return CloseCapture(swirl.position, new Vector3(.12f, .38f, -.10f), "05f-drain-swirl.png");
            yield return ReviewCapture(swirl.position, new Vector3(.10f, .30f, -.12f), "r4-03-drain-vortex");
            game.TickHold(cool, true, 8.2f);
            Check(game.Attempt.Has("cool") && !game.faucet.water.isPlaying, "cooling ends at the physical timer");
            Check(actor.Wetness > .3f, "cooled skin stays wet (" + actor.Wetness.ToString("F2") + ")");

            Check(actor.jewelry != null && actor.jewelry.Length == 2 && Array.TrueForAll(actor.jewelry, item => item.activeInHierarchy) &&
                !actor.removedJewelry.activeSelf, "bracelet and ring visible on the casualty before removal");
            yield return CloseCapture(actor.wrist.position, new Vector3(.32f, .22f, -.32f), "05b-jewelry-worn-a.png");
            yield return CloseCapture(actor.wrist.position, new Vector3(-.32f, .22f, .32f), "05b-jewelry-worn-b.png");
            At("jewelry");
            yield return null;
            Check(Array.TrueForAll(actor.jewelry, item => !item.activeSelf) && actor.removedJewelry.activeInHierarchy,
                "removed jewelry leaves the wrist and appears in the dish");
            yield return CloseCapture(actor.removedJewelry.transform.position, new Vector3(.22f, .30f, -.22f), "05c-jewelry-dish.png");
            CheckHint("coverpack");
            var covering = At("coverpack");
            Check(covering.pickup.isKinematic && !covering.pickup.detectCollisions, "rigidbody equipment pickup");
            yield return new WaitForFixedUpdate();
            At("cover");
            Check(!game.CloseView, "covering leaves player in first person");
            yield return null;
            Check(actor.dressing.gameObject.activeInHierarchy && actor.dressing.GetComponentInChildren<SkinnedMeshRenderer>(), "skinned gauze wrap on the burnt forearm");
            yield return ReviewCapture(actor.injuryContact.position, actor.injuryContact.up * .22f + Vector3.up * .08f, "r4-04-burn-dressing");
            yield return ReviewCapture(actor.injuryContact.position, -actor.injuryContact.up * .2f + Vector3.up * .12f, "r4-05-burn-dressing-under");
            At("assessment");
            Finish(0);
            yield return ResultsCapture(0);
            Check(game.Data.best[0] == 88, "corrected mistake score");
            bool arabicRun = Array.IndexOf(Environment.GetCommandLineArgs(), "-fr-arabic-playthrough") >= 0;
            game.Language(arabicRun);
            game.Enter(1);
            CheckHint("machineStop");
            yield return ArrivalCapture("room1");
            yield return PropCapture("Saw cabinet and table", new Vector3(.75f, .75f, -1.45f), "r4-20-table-saw");
            yield return PropCapture("Switch box with emergency stop", new Vector3(.12f, .10f, -.38f), "r4-21-emergency-stop");
            Check(game.ActiveCasualty.bleeding, "workshop wound VFX configured");
            yield return new WaitForSeconds(.35f);
            Check(game.ActiveCasualty.bleeding.isPlaying, "workshop blood droplets active");
            Find("pressure");
            yield return Snapshot("06a-workshop-bleed.png");
            yield return CheckHands("bleeding");
            game.AdvanceScenario(34);
            Check(game.Attempt.Condition.Delayed && game.Attempt.Condition.Stage == 1, "simulated untreated bleeding deterioration");
            yield return new WaitForSeconds(2f);
            var workshop = game.ActiveCasualty;
            Check(workshop.bloodPool && workshop.bloodPool.gameObject.activeSelf, "blood collects on the floor while bleeding is uncontrolled");
            yield return CloseCapture(workshop.injuryContact.position, workshop.injuryContact.up * .17f + Vector3.up * .05f, "06c-laceration.png");
            yield return ReviewCapture(workshop.injuryContact.position, workshop.injuryContact.up * .2f + Vector3.up * .06f, "r4-06-laceration");
            yield return CloseCapture(workshop.bloodPool.position, new Vector3(.35f, .55f, -.35f), "06d-blood-pool.png");
            At("gloves");
            Check(game.Attempt.GlovesWorn && game.player.FirstPersonGlovesVisible, "gloves are visibly equipped");
            At("pressure", hold: true);
            Check(!game.Attempt.Has("pressure") && game.Feedback == "need.dressing", "gloves alone cannot supply gauze");
            At("dressing");
            var pressure = Find("pressure");
            game.TickHold(pressure, true, .35f);
            yield return Snapshot("06b-gloved-pressure.png");
            game.TickHold(pressure, true, pressure.seconds);
            Check(game.Attempt.Has("pressure") && !game.Attempt.Has("call") && game.Attempt.Condition.Controlled, "direct pressure available immediately");
            yield return null;
            Check(workshop.dressing.gameObject.activeInHierarchy, "pressure bandage shown");
            yield return ReviewCapture(workshop.injuryContact.position, workshop.injuryContact.up * .24f + Vector3.up * .1f, "r4-07-pressure-bandage");
            var poolScale = workshop.bloodPool.localScale.x;
            yield return new WaitForSeconds(.5f);
            Check(Mathf.Approximately(poolScale, workshop.bloodPool.localScale.x), "pool stops growing once pressure is applied");
            At("call"); At("machineStop"); At("inspect"); game.Choose("severeBleeding"); game.Choose("pressure"); At("monitor");
            yield return Snapshot("06-workshop-en.png");
            Finish(1);
            yield return ResultsCapture(1);

            game.Enter(2);
            CheckHint("clearChair");
            yield return ArrivalCapture("room2");
            yield return CheckHands("choking");
            At("call");
            At("blow");
            Check(game.Attempt.Blows == 0 && game.Feedback == "need.chair", "chair blocks unsafe back blows while calling remains available");
            At("clearChair");
            At("airway"); game.Choose("severeChoking"); game.Choose("water");
            Check(game.Mode == ScreenMode.Consequence && game.Feedback == "wrong.water", "choking wrong-action feedback");
            game.Back(); game.Choose("blow");
            At("thrust");
            Check(game.Attempt.Thrusts == 0 && game.Feedback == "need.blow", "invalid early thrust blocked");
            for (int i = 0; i < 5; i++) At("blow");
            var choking = game.ActiveCasualty;
            yield return null;
            Check(choking.backBlowHand.activeSelf, "back blow shows the heel of the responder's hand");
            Vector3 behind = choking.rig.forward, flank = Vector3.Cross(Vector3.up, behind).normalized;
            yield return CloseCapture(choking.backContact.position, behind * .55f + flank * .28f + Vector3.up * .12f, "07a-back-blow.png");
            At("thrust");
            yield return null;
            Check(choking.thrustHands.activeSelf, "abdominal thrust shows fist and covering hand");
            yield return CloseCapture(choking.thrustHands.transform.position, -behind * .75f + flank * .85f + Vector3.up * .25f, "07b-abdominal-thrust.png");
            for (int i = 0; i < 2; i++) At("thrust");
            At("blow");
            Check(game.Attempt.Has("clear") && game.Attempt.Blows == 5 && game.Feedback == "need.stop", "choking treatment stops after clearance");
            At("monitor");
            yield return Snapshot("07-restaurant-en.png");
            Finish(2);
            yield return ResultsCapture(2);

            game.Enter(3);
            CheckHint("clearTable");
            yield return ArrivalCapture("room3");
            yield return CheckHands("breathing");
            At("call"); At("response");
            At("breathing");
            Check(game.Mode == ScreenMode.Breathing && game.CloseView, "breathing inspection opens a face-and-chest view");
            yield return Snapshot("08a-breathing.png");
            game.FinishBreathing(); game.Choose("normal"); game.Choose("wrongcpr");
            Check(game.Mode == ScreenMode.Consequence && game.Feedback == "wrong.wrongcpr", "normal-breathing CPR feedback");
            game.Back(); game.Choose("recovery");
            At("recovery");
            Check(!game.Attempt.Has("recovery") && game.Feedback == "need.table", "table blocks unsafe roll");
            At("clearTable"); At("recovery");
            yield return new WaitForSeconds(.8f);
            Check(game.casualties[3].animator.GetCurrentAnimatorStateInfo(0).IsName("Recovery"), "Animator recovery transition");
            yield return SideCapture(game.ActiveCasualty.transform.position + Vector3.forward*.92f, "sofa-clearance.png");
            At("monitor");
            yield return Snapshot("08-recovery-en.png");
            yield return CheckHands("recovery");
            Finish(3);
            yield return ResultsCapture(3);

            game.Enter(4);
            CheckHint("clearWeights");
            Check(game.Attempt.Condition.Breathing == "sign.unchecked" && game.Attempt.Condition.Responsive == "sign.unchecked",
                "signs stay hidden until checked");
            yield return ArrivalCapture("room4");
            yield return CheckHands("arrest");
            At("response");
            At("breathing"); game.FinishBreathing(); game.Back();
            At("call");
            At("cpr");
            Check(game.Mode == ScreenMode.Placement && game.CloseView, "CPR available before AED pickup and diagnosis choice");
            yield return Snapshot("09a-placement.png");
            VerifyPlacement();
            yield return null;
            var gymCasualty = game.ActiveCasualty;
            Check(gymCasualty.rescuerHands.gameObject.activeSelf, "hands placed for compressions");
            yield return CloseCapture(gymCasualty.sternum.position, gymCasualty.sternum.right * .42f + Vector3.up * .30f, "09a2-cpr-hands.png");
            Vector3 kneelingPosition = game.player.eyes.transform.position;
            game.ApplyCompression(0);
            game.ApplyCompression(.83f);
            Check(game.Rhythm.Rate < 100, "slow CPR feedback rate");
            for (int i = 0; i < 10; i++) game.ApplyCompression(2.5f + i * 60f / 110);
            Check(game.Attempt.Has("cpr") && game.Mode == ScreenMode.AedWork && game.CloseView && Mathf.Abs(game.Rhythm.Rate - 110) < .5f, "CPR rhythm completion");
            AedPoint("aedPowerButton");
            AedPoint("aed");
            Check(game.Attempt.Aed == AedPhase.Pads && game.Feedback == "need.pads", "AED rejects missing pads");
            yield return null;
            AedPoint("bareChest");
            Check(game.Feedback == "need.weights" && !game.Attempt.Has("bareChest"), "weights block chest preparation while CPR remains available");
            game.Back(); At("clearWeights"); At("aed");
            yield return null;
            AedPoint("bareChest");
            yield return null;
            Check(!game.ActiveCasualty.removableShirt.enabled, "chest exposed before pad placement");
            AedPoint("pickPad");
            var eye = game.player.eyes.transform;
            Check(!game.UseAedPointer(new Ray(eye.position, Vector3.up)) && game.HasPadInHand, "missed pad placement retains the pad");
            yield return Snapshot("09b-pad-outlines.png");
            var trainer = game.aedTrainer.GetComponent<AedTrainer>();
            trainer.AimPad(new Ray(eye.position, trainer.sites[0].position - eye.position), game.Attempt);
            Check(trainer.cursorPad.gameObject.activeSelf, "electrode held over the chest");
            yield return CloseCapture(trainer.sites[0].position, trainer.sites[0].up * .42f + Vector3.up * .15f + trainer.transform.right * .2f, "09b2-pad-in-hand.png");
            for (int i = 0; i < 2; i++)
            {
                if (i > 0) { yield return null; AedPoint("pickPad"); }
                var site = game.Device.sites[i];
                Check(game.UseAedPointer(new Ray(eye.position, site.position - eye.position))
                    && game.Device.attached[i].activeSelf, "anatomical AED pad contact " + i);
            }
            yield return null;
            yield return Snapshot("09c-attached.png");
            AedPoint("aed"); AedPoint("aed");
            Check(game.Attempt.Aed == AedPhase.Analyzing && !game.Attempt.Has("shock"), "AED analysis interlock");
            yield return new WaitForSeconds(3.2f);
            Check(game.Attempt.Aed == AedPhase.ClearShock && !game.Attempt.Has("shock"), "shock advice requires clearance");
            AedPoint("aed"); AedPoint("aedShockButton");
            Check(game.Attempt.Aed == AedPhase.Resume && game.Mode == ScreenMode.Rhythm && game.CloseView &&
                Vector3.Distance(kneelingPosition, game.player.eyes.transform.position) < .01f, "shock resumes CPR in the same kneeling view");
            yield return Snapshot("09d-resumed-cpr.png");
            for (int i = 0; i < 8; i++) game.ApplyCompression(i * 60f / 110);
            Check(game.Attempt.Has("resume"), "post-shock CPR");
            Finish(4);
            yield return ResultsCapture(4);

            game.Enter(5);
            CheckHint("isolate");
            yield return ArrivalCapture("room5");
            yield return PropCapture("Appliance model", new Vector3(.35f, .45f, -1.35f), "r4-22-washing-machine");
            yield return PropCapture("Damaged lead with exposed conductors", new Vector3(.07f, .20f, -.14f), "r4-23-damaged-lead");
            yield return PropCapture("Extension socket block", new Vector3(.10f, .30f, -.26f), "r4-24-extension-block");
            var supply = game.roomSpawns[5].parent.GetComponentInChildren<PowerIsolation>();
            var shock = game.ActiveCasualty;
            Check(supply && supply.Live && supply.hum.isPlaying, "faulty appliance is live on arrival");
            At("response");
            Check(!game.Attempt.Has("response") && game.Feedback == "wrong.live" && game.Attempt.Mistakes == 2,
                "touching the casualty before isolation is refused and scored as a serious error");
            At("response");
            Check(game.Attempt.Mistakes == 2, "live-contact penalty counted once");
            yield return Snapshot("12a-shock-live-warning.png");
            At("isolate");
            Check(!supply.Live && !supply.hum.isPlaying && game.Attempt.Has("isolate"), "supply isolated at the consumer unit");
            At("response");
            Check(game.Attempt.Has("response") && game.Feedback == "ok.response5", "drowsy casualty responds after isolation");
            At("breathing");
            Check(game.Mode == ScreenMode.Breathing && game.CloseView, "shock casualty breathing check");
            game.FinishBreathing();
            Check(game.Mode == ScreenMode.Play && !game.CloseView && game.Attempt.Has("breathing"), "normal breathing recorded");
            var order = new Attempt(5);
            foreach (var done in new[] { "isolate", "response", "breathing", "electrical" }) order.Actions.Add(done);
            Check(order.Act("rinse") == "need.call5", "the electrical burn is cooled only after 997 is called");
            At("call");
            CheckHint("inspect");
            At("inspect");
            Check(game.Mode == ScreenMode.Identify, "electrical injury assessment");
            game.Choose("faint");
            Check(game.DiagnosisFeedback == "wrong.faint", "faint is rejected for an electrical injury");
            game.Choose("electrical");
            Check(game.Mode == ScreenMode.Treatment, "electrical injury opens treatment choices");
            game.Choose("ice");
            Check(game.Mode == ScreenMode.Consequence && game.Feedback == "wrong.ice", "ice on an electrical burn is rejected");
            game.Back(); game.Choose("coolHand");
            Check(game.Mode == ScreenMode.Play && game.PlannedStation == "rinse", "cooling plan for the hand burn");
            var rinse = Find("rinse");
            game.TickHold(rinse, true, .4f);
            yield return new WaitForSeconds(.4f);
            Check(shock.pourJug.gameObject.activeSelf && game.CloseView, "clean water poured slowly over the electrical burn");
            Check(shock.pourJug.GetComponent<AudioSource>().isPlaying && shock.pourJug.GetComponent<AudioSource>().clip.name == "RinseWater", "soft recorded rinse plays at the hand");
            yield return Snapshot("12b-shock-rinse.png");
            game.TickHold(rinse, true, rinse.seconds);
            Check(game.Attempt.Has("rinse") && game.Attempt.Condition.Controlled, "hand burn cooled");
            yield return CloseCapture(shock.injuryContact.position, shock.injuryContact.up * .13f + Vector3.up * .04f, "12d-entry-burn.png");
            yield return ReviewCapture(shock.injuryContact.position, shock.injuryContact.up * .14f + Vector3.up * .03f, "r4-08-entry-burn");
            var exitMark = shock.rig.Find("Electrical exit wound");
            yield return ReviewCapture(exitMark.position, exitMark.up * .14f + Vector3.up * .03f, "r4-09-exit-burn");
            yield return null;
            At("cover");
            Check(game.Feedback == "need.coverpack" && !game.Attempt.Has("cover"), "covering needs the non-adherent dressing");
            At("coverpack");
            yield return new WaitForFixedUpdate();
            At("cover");
            Check(game.Attempt.Has("cover"), "hand burn covering recorded (" + game.Feedback + ")");
            yield return null;
            Check(shock.dressing.gameObject.activeSelf, "hand burn covering shown");
            var exit = shock.rig.Find("Electrical exit wound");
            Check(exit && exit.GetComponentInChildren<SkinnedMeshRenderer>(), "exit burn skinned to the back of the hand");
            yield return CloseCapture(exit.position, exit.up * .13f + Vector3.up * .04f, "12e-exit-burn.png");
            yield return ReviewCapture(shock.injuryContact.position, new Vector3(.22f, .26f, -.2f), "r4-10-hand-dressing");

            yield return CloseCapture(shock.injuryContact.position, new Vector3(.34f, .40f, -.30f), "12c-shock-covered.png");
            At("monitor");
            Finish(5);
            yield return ResultsCapture(5);
            Check(game.Data.best[5] == 76, "serious live-contact error weighs on the score (" + game.Data.best[5] + ")");

            game.Enter(6);
            CheckHint("inspect");
            yield return ArrivalCapture("room6");
            yield return CheckHands("wheeze");
            yield return PropCapture("Biscuit packet", new Vector3(.12f, .28f, -.24f), "r4-25-snack-packet");
            var allergic = game.ActiveCasualty;
            At("inspect");
            yield return null;
            Check(allergic.Wheezing, "recorded wheeze audible before adrenaline");
            Check(game.Mode == ScreenMode.Identify, "anaphylaxis assessment");
            game.Choose("asthma");
            Check(game.DiagnosisFeedback == "wrong.asthma", "asthma is rejected for hives and swelling after food");
            game.Choose("anaphylaxis");
            Check(game.Mode == ScreenMode.Treatment, "anaphylaxis opens treatment choices");
            game.Choose("inhaler");
            Check(game.Mode == ScreenMode.Consequence && game.Feedback == "wrong.inhaler", "inhaler first is rejected");
            game.Back(); game.Choose("injector");
            Check(game.Mode == ScreenMode.Play && game.PlannedStation == "injector", "adrenaline plan");
            At("call");
            CheckHint("position");
            At("position");
            yield return new WaitForSeconds(1.4f);
            Check(allergic.animator.GetCurrentAnimatorStateInfo(0).IsName("Seated"), "casualty helped to sit down, never left standing");
            yield return Snapshot("13a-anaphylaxis-seated.png");
            yield return CheckHands("seated");
            Check(allergic.hives != null && allergic.hives.Length == 3 && Array.TrueForAll(allergic.hives, h => h is SkinnedMeshRenderer && h.gameObject.activeInHierarchy),
                "hives skinned to the neck and both forearms");
            var hives = allergic.hives[0].transform.parent;
            yield return CloseCapture(hives.position, hives.up * .28f + Vector3.up * .05f, "13c-hives.png");
            yield return ReviewCapture(hives.position, hives.up * .25f + Vector3.up * .04f, "r4-11-hives-neck");
            var armHives = allergic.hives[1].transform.parent;
            yield return ReviewCapture(armHives.position, armHives.up * .25f + Vector3.up * .08f, "r4-12-hives-forearm");
            Check(allergic.face && allergic.swellingShape >= 0 && allergic.face.GetBlendShapeWeight(allergic.swellingShape) > 80 && allergic.flush,
                "lips and eyelids swollen, face flushed before adrenaline");
            var faceBone = allergic.flush.transform.parent;
            Vector3 faceFront = -allergic.rig.forward;
            Vector3 faceCentre = faceBone.position + faceBone.up * .05f + faceFront * .08f;
            yield return ReviewCapture(faceCentre, faceFront * .42f + Vector3.up * .03f, "r4-13-face-swelling");
            yield return ReviewCapture(faceCentre, faceFront * .30f + allergic.rig.right * .28f, "r4-14-face-swelling-side");
            CheckHint("injector");
            At("autoCap");
            Check(game.Feedback == "need.injector" && !game.Attempt.Has("autoCap"), "cap step needs the casualty's own pen");
            var pen = At("injector");
            Check(game.Attempt.Equipment == "injector" && pen.pickup.isKinematic, "auto-injector taken from the bag");
            yield return new WaitForFixedUpdate();
            At("autoCap");
            Check(game.Attempt.Has("autoCap") && !pen.transform.Find("Blue safety cap").gameObject.activeSelf, "safety cap removed");
            At("autoThigh");
            yield return null;
            Check(game.Attempt.Has("autoThigh") && allergic.injectorAtThigh.activeSelf, "pen placed on the outer mid-thigh");
            yield return CloseCapture(allergic.thighContact.position, new Vector3(.45f, .40f, -.35f), "13b-injector-thigh.png");
            At("autoHold", hold: true);
            Check(game.Attempt.Has("autoHold") && game.Attempt.Condition.Controlled, "pen held for the stated time");
            yield return null;
            Check(!allergic.Wheezing, "wheeze stops once adrenaline is given");
            float swollen = allergic.face.GetBlendShapeWeight(allergic.swellingShape);
            yield return new WaitForSeconds(9f);
            Check(allergic.face.GetBlendShapeWeight(allergic.swellingShape) < swollen - 25, "swelling settles after adrenaline (" +
                swollen.ToString("F0") + " -> " + allergic.face.GetBlendShapeWeight(allergic.swellingShape).ToString("F0") + ")");
            yield return ReviewCapture(faceCentre, faceFront * .42f + Vector3.up * .03f, "r4-15-face-after-adrenaline");
            At("autoTime");
            yield return null;
            Check(game.Attempt.Has("autoTime") && allergic.usedInjector.activeSelf && !allergic.injectorAtThigh.activeSelf, "pen removed and time noted");
            At("monitor");
            Finish(6);
            yield return ResultsCapture(6);
            Check(game.Data.best[6] == 88, "anaphylaxis score (" + game.Data.best[6] + ")");
            yield return Snapshot("10-results-en.png");
            Check(TrainingProgress.Load().Complete, "completion persisted to disk");
            game.OpenHandbook();
            yield return Snapshot("11-handbook.png");
            game.Back();
            game.Enter(2);
            At("clearChair"); At("airway"); game.Choose("severeChoking"); game.Choose("blow"); At("call");
            for (int i = 0; i < 5; i++) At("blow");
            At("thrust"); At("thrust"); At("thrust");
            Check(game.Attempt.ChokingUnresponsive && game.Attempt.Thrusts == 2, "unresponsive choking interlock");
            At("chokeCpr"); VerifyPlacement();
            for (int i = 0; i < 10; i++) game.ApplyCompression(i * 60f / 110);
            Check(game.Attempt.Has("chokeCpr"), "choking collapse CPR");
            Finish(2);
            yield return ResultsCapture(2);
            game.Enter(0);
            Check(game.Attempt.Progress == 0 && game.Data.best[0] == 88 && game.Data.finished[0], "room replay preserves record");
            game.ResetProgress();
            Check(!TrainingProgress.Load().finished[0] && game.Data.Unlocked(0) && !game.Data.Unlocked(1), "confirmed reset state persists");
        }

        void CheckHint(string key) =>
            Check(game.Hint && game.Hint.key == key, "next-action hint " + key + " (got " + (game.Hint ? game.Hint.key : "none") + ")");

        IEnumerator ArrivalCapture(string name)
        {
            bool arabic = game.Text.Arabic;
            game.Language(false);
            yield return Snapshot("arrival-" + name + "-en.png");
            game.Language(true);
            yield return Snapshot("arrival-" + name + "-ar.png");
            game.Language(arabic);
            yield return ReviewViews(name);
        }

        // Art review stills without the interface: the arrival view, two wide views and the main work area.
        IEnumerator ReviewViews(string name)
        {
            var ui = game.GetComponent<TrainingInterface>().document.rootVisualElement;
            Transform eye = game.player.eyes.transform;
            ui.style.display = DisplayStyle.None;
            yield return ReviewShot("review-" + name + "-arrival.png", eye.position, eye.position + eye.forward);
            if (name == "hub")
            {
                yield return ReviewShot("review-hub-reception.png", new Vector3(-1.5f, 1.65f, -4.2f), new Vector3(-7, .9f, -.6f));
                yield return ReviewShot("review-hub-waiting.png", new Vector3(1.5f, 1.65f, -4.2f), new Vector3(7.5f, .9f, .5f));
            }
            else
            {
                Vector3 origin = game.roomSpawns[game.Room].parent.position;
                Vector3 casualty = game.ActiveCasualty.transform.position;
                yield return ReviewShot("review-" + name + "-left.png", origin + new Vector3(4.6f, 1.65f, -4.6f), origin + new Vector3(-3, 1, 3.5f));
                yield return ReviewShot("review-" + name + "-right.png", origin + new Vector3(-4.6f, 1.65f, -4.6f), origin + new Vector3(3.5f, 1, 3));
                yield return ReviewShot("review-" + name + "-main.png", casualty + new Vector3(-1.3f, 1.45f, -1.6f), casualty + new Vector3(0, .75f, 0));
            }
            ui.style.display = DisplayStyle.Flex;
        }

        IEnumerator ReviewShot(string name, Vector3 from, Vector3 at)
        {
            Transform eye = game.player.eyes.transform;
            var position = eye.position;
            var rotation = eye.rotation;
            eye.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return Snapshot(name);
            eye.SetPositionAndRotation(position, rotation);
        }

        void AedPoint(string key)
        {
            Physics.SyncTransforms();
            var station = game.roomSpawns[4].parent.GetComponentsInChildren<Station>(true).Single(item => item.key == key);
            var camera = game.player.eyes;
            Bounds bounds = station.GetComponent<Collider>().bounds;
            foreach (Vector3 sample in new[] { Vector3.zero, Vector3.up * .7f, Vector3.right * .5f, Vector3.left * .5f,
                         Vector3.forward * .5f, Vector3.back * .5f })
            {
                Vector3 point = camera.WorldToViewportPoint(bounds.center + Vector3.Scale(bounds.extents, sample));
                if (point.z <= 0 || point.x <= .04f || point.x >= .96f || point.y < .06f || point.y >= .96f) continue;
                if (point.x > 303f / 1280 && point.x < 977f / 1280 && point.y < 168f / 720) continue;
                Ray ray = camera.ViewportPointToRay(point);
                if (game.player.FindStation(ray) != station) continue;
                Check(game.UseAedPointer(ray), "AED pointer uses " + key);
                return;
            }
            throw new InvalidOperationException("AED kneeling view cannot aim at visible " + key + " from " +
                camera.WorldToViewportPoint(bounds.center));
        }

        void VerifyPlacement()
        {
            Vector3 origin = game.player.eyes.transform.position;
            var sternum = game.ActiveCasualty.sternum;
            Check(!game.TryPlaceHands(new Ray(origin, sternum.position + sternum.right * .20f - origin)), "incorrect hand placement rejected");
            Check(game.TryPlaceHands(new Ray(origin, sternum.position - origin)) && game.Mode == ScreenMode.Rhythm,
                "centered hand placement starts CPR");
        }

        IEnumerator ResultsCapture(int room)
        {
            bool arabic = game.Text.Arabic;
            string name = "results-" + room + (game.Attempt.ChokingUnresponsive ? "-replay" : "");
            game.Language(false);
            yield return Snapshot(name + "-en.png");
            game.Language(true);
            yield return Snapshot(name + "-ar.png");
            game.Language(arabic);
        }

        IEnumerator SideCapture(Vector3 feet,string name)
        {
            Transform eye = game.player.eyes.transform;
            var position=eye.position;
            var rotation=eye.rotation;
            eye.position=feet + new Vector3(2.4f,1.38f,-1.5f);
            eye.LookAt(feet + Vector3.up*.68f);
            yield return Snapshot(name);
            eye.SetPositionAndRotation(position,rotation);
        }

        // Review close-up with the interface hidden, once in the room's own light and once under a
        // neutral examination lamp beside the camera (the two lighting states the wounds are checked in).
        IEnumerator ReviewCapture(Vector3 target, Vector3 offset, string name)
        {
            var root = game.GetComponent<TrainingInterface>().document.rootVisualElement;
            var display = root.style.display;
            root.style.display = DisplayStyle.None;
            Transform eye = game.player.eyes.transform;
            var position = eye.position;
            var rotation = eye.rotation;
            eye.position = target + offset;
            eye.LookAt(target);
            yield return Snapshot(name + "-room.png");
            var lamp = new GameObject("Review examination lamp").AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 50;
            lamp.range = 3;
            lamp.intensity = 2.2f;
            lamp.color = new Color(1, .98f, .95f);
            lamp.transform.SetPositionAndRotation(eye.position + eye.right * .12f + eye.up * .1f, Quaternion.LookRotation(target - (eye.position + eye.right * .12f + eye.up * .1f)));
            yield return Snapshot(name + "-exam.png");
            Destroy(lamp.gameObject);
            eye.SetPositionAndRotation(position, rotation);
            root.style.display = display;
        }

        // Review close-up of a modelled prop in the current room, found by its part name.
        IEnumerator PropCapture(string part, Vector3 offset, string name)
        {
            var room = game.roomSpawns[game.Room].parent;
            var renderer = room.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == part);
            Check(renderer && renderer.enabled && renderer.gameObject.activeInHierarchy, "modelled " + part + " shown in room " + game.Room);
            yield return ReviewCapture(renderer.bounds.center, offset, name);
        }

        // Arms must rest against the body: sample each hand against rough torso, thigh and neck capsules,
        // and keep a front and side picture, since the capsules are narrower than the real body.
        IEnumerator CheckHands(string pose)
        {
            yield return new WaitForSeconds(.6f);
            var actor = game.ActiveCasualty;
            var bones = actor.GetComponentsInChildren<Transform>().GroupBy(x => x.name).ToDictionary(x => x.Key, x => x.First().position);
            Vector3 shoulders = (bones["upperarm_l"] + bones["upperarm_r"]) * .5f;
            var capsules = new[] { (bones["spine_01"], shoulders, .115f), (bones["thigh_l"], bones["calf_l"], .085f),
                (bones["thigh_r"], bones["calf_r"], .085f), (shoulders, bones["head"], .055f) };
            foreach (string side in new[] { "l", "r" })
            {
                Vector3 wrist = bones["hand_" + side], along = (wrist - bones["lowerarm_" + side]).normalized;
                float deepest = new[] { 0f, .07f, .15f }.Max(reach => capsules.Max(capsule =>
                {
                    Vector3 point = wrist + along * reach, axis = capsule.Item2 - capsule.Item1;
                    float t = Mathf.Clamp01(Vector3.Dot(point - capsule.Item1, axis) / axis.sqrMagnitude);
                    return capsule.Item3 - Vector3.Distance(point, capsule.Item1 + axis * t);
                }));
                Debug.Log("HANDS " + pose + " " + side + " inside by " + deepest.ToString("0.000") + " m");
                Check(deepest < .03f, pose + " " + side + " hand inside the body");
            }
            var ui = game.GetComponent<TrainingInterface>().document.rootVisualElement;
            ui.style.display = DisplayStyle.None;
            Vector3 centre = shoulders + (bones["spine_01"] - shoulders) * .5f;
            yield return ReviewShot("hands-" + pose + "-front.png", centre - actor.rig.forward * 1.25f + Vector3.up * .15f, centre);
            yield return ReviewShot("hands-" + pose + "-side.png", centre + actor.rig.right * 1.25f + Vector3.up * .45f, centre);
            ui.style.display = DisplayStyle.Flex;
        }

        IEnumerator CloseCapture(Vector3 target, Vector3 offset, string name)
        {
            Transform eye = game.player.eyes.transform;
            var position = eye.position;
            var rotation = eye.rotation;
            eye.position = target + offset;
            eye.LookAt(target);
            yield return Snapshot(name);
            eye.SetPositionAndRotation(position, rotation);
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
            if (room < TrainingProgress.RoomCount - 1) Check(game.Data.Unlocked(room + 1), "unlock next room");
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
