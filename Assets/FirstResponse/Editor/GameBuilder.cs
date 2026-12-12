using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace FirstResponse
{
    public static partial class GameBuilder
    {
        const string Generated = "Assets/FirstResponse/Generated";
        const string SceneFile = Generated + "/Training.unity";
        const string RootName = "First Response • Generated";
        static Material navy, chalk, teal, metal, warmWood, paper, ruby, dark, glass, concrete, gold;
        static PanelSettings overlayPanel, worldPanel;
        static GameObject doorPrefab, dressingPrefab, aedPrefab;
        static RuntimeAnimatorController poses;

        [MenuItem("First Response/Generate Game")]
        public static void Generate()
        {
            // The named root and generated assets are owned by this authoring tool.
            // All unrelated roots and scenes are retained.
            Directory.CreateDirectory(Generated);
            AssetDatabase.Refresh();
            Scene scene = SceneManager.GetSceneByPath(SceneFile);
            if (!scene.IsValid())
                {
                bool untitled = SceneManager.GetActiveScene().path == "";
                if (untitled && !Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = File.Exists(SceneFile)
                    ? EditorSceneManager.OpenScene(SceneFile, untitled ? OpenSceneMode.Single : OpenSceneMode.Additive)
                    : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, untitled ? NewSceneMode.Single : NewSceneMode.Additive);
            }
            SceneManager.SetActiveScene(scene);
            var old = scene.GetRootGameObjects().FirstOrDefault(item => item.name == RootName && item.GetComponent<TrainingGame>());
            if (old) Object.DestroyImmediate(old);

            Palette();
            BeginLibrary();
            CreatePanels();
            CreatePrefabs();
            poses = BuildAnimator();
            var root = new GameObject(RootName);
            var game = root.AddComponent<TrainingGame>();
            var overlay = Node(root.transform, "Screen interface", Vector3.zero).gameObject.AddComponent<UIDocument>();
            overlay.panelSettings = overlayPanel;
            root.AddComponent<TrainingInterface>().document = overlay;
            var signOutput = Node(root.transform, "Sign atlas output", Vector3.zero).gameObject.AddComponent<UIDocument>();
            signOutput.panelSettings = worldPanel;
            game.signAtlas = root.AddComponent<SignAtlas>();
            game.signAtlas.document = signOutput;
            var player = Node(root.transform, "First-person player", Vector3.zero);
            player.gameObject.tag = "Player";
            player.gameObject.layer = 2;
            var motor = player.gameObject.AddComponent<CharacterController>();
            motor.height = 1.76f;
            motor.center = new Vector3(0, .9f, 0);
            motor.radius = .32f;
            motor.stepOffset = .26f;
            var eye = Node(player, "Main Camera", new Vector3(0, 1.65f, 0));
            eye.gameObject.tag = "MainCamera";
            var camera = eye.gameObject.AddComponent<Camera>();
            camera.fieldOfView = 66;
            camera.nearClipPlane = .045f;
            camera.farClipPlane = 80;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.06f, .10f, .14f);
            eye.gameObject.AddComponent<AudioListener>();
            game.player = player.gameObject.AddComponent<TrainingPlayer>();
            game.player.eyes = camera;
            HandMaterials();
            CheckHandFrame();
            game.player.gloveView = Node(eye, "Put on nitrile gloves", Spot(0, -.25f, .47f));
            for (int side = -1; side <= 1; side += 2)
                ResponderHand(game.player.gloveView, "Responder glove", "Relaxed", side < 0, Spot(side * .108f, 0, 0),
                    Quaternion.Euler(-56, side * -9, side * -8), true);
            game.player.gloveView.gameObject.SetActive(false);
            const int rooms = TrainingProgress.RoomCount;
            game.roomSpawns = new Transform[rooms];
            game.casualties = new CasualtyActor[rooms];
            game.doors = new Station[rooms];
            game.ambience = new AudioSource[rooms + 1];
            Hub(root.transform, game);
            player.SetPositionAndRotation(game.hub.position, game.hub.rotation);
            for (int i = 0; i < rooms; i++)
            {
                var room = Node(root.transform, "Simulation " + (i + 1), new Vector3(28 * (i + 1), 0, 0));
                SetRoom(room, i, game);
            }
            Dress(root.transform, game);
            CameraPost(camera, root.transform);
            game.signs = root.GetComponentsInChildren<LocalSign>(true);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.53f, .54f, .58f);
            RenderSettings.reflectionIntensity = .25f;
            RenderingSettings();
            PlayerSettings.companyName = "University of Jeddah";
            PlayerSettings.productName = "First Response";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SceneFile)) throw new InvalidOperationException("Training scene could not be saved.");
            var scenes = EditorBuildSettings.scenes.Where(item => item.path != SceneFile).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(SceneFile, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("First Response generated " + game.signs.Length + " signs and " + root.GetComponentsInChildren<Station>().Length + " stations.");
        }

        [MenuItem("First Response/Validate Game")]
        public static void Validate()
        {
            Scene scene = SceneManager.GetSceneByPath(SceneFile);
            bool loadedHere = !scene.IsValid();
            if (loadedHere) scene = EditorSceneManager.OpenScene(SceneFile, OpenSceneMode.Additive);
            try
            {
                var game = scene.GetRootGameObjects().Select(x => x.GetComponent<TrainingGame>()).Single(x => x);
                var loc = new Localization(Resources.Load<TextAsset>("Strings.tsv"));
                Require(Resources.Load<Font>("NotoSansArabic"), "Noto font");
                Require(game.GetComponent<TrainingInterface>().document.panelSettings, "UI Toolkit overlay panel");
                Require(game.player && game.player.eyes && game.player.GetComponent<CharacterController>(), "player rig");
                const int rooms = TrainingProgress.RoomCount;
                Require(game.roomSpawns.Length == rooms && game.casualties.Length == rooms && game.doors.Length == rooms &&
                    game.ambience.Length == rooms + 1 && ScenarioLesson.Rooms.Length == rooms, "room binding");
                var shockRoom = game.roomSpawns[5].parent;
                var supply = shockRoom.GetComponentInChildren<PowerIsolation>(true);
                Require(supply && supply.mainSwitch && supply.hum && supply.arc && shockRoom.GetComponentsInChildren<Station>(true).Any(s => s.key == "isolate") &&
                    game.casualties[5].pourJug && game.casualties[5].pourStream && game.casualties[5].injuryContact && game.casualties[5].dressing, "electric shock room binding");
                var allergy = game.casualties[6];
                Require(allergy.thighContact && allergy.injectorAtThigh && allergy.usedInjector &&
                    new[] { "injector", "autoCap", "autoThigh", "autoHold", "autoTime", "position" }.All(key =>
                        game.roomSpawns[6].parent.GetComponentsInChildren<Station>(true).Any(s => s.key == key)), "anaphylaxis room binding");
                foreach (var key in new[] { "room", "intro", "book" })
                    for (int i = 0; i < rooms; i++) Require(loc.Has(key + i), "room text " + key + i);
                var aed = game.aedTrainer.GetComponent<AedTrainer>();
                Require(game.faucet.water && aed && aed.prep && aed.pickup && aed.cursorPad && aed.sites.Length == 2 &&
                    aed.sites.All(site => site) && aed.outlines.All(outline => outline) &&
                    aed.attached.All(pad => pad) && aed.leads.Length == 2 && aed.leads.All(lead => lead) &&
                    game.gymResponse && game.gymBreathing && game.gymCompression, "water or AED binding");
                foreach (var spawn in game.roomSpawns.Concat(new[] { game.hub }))
                    Require(spawn && spawn.position.y >= 0 && spawn.position.y < .25f, "spawn elevation");
                foreach (var door in game.doors)
                    Require(PrefabUtility.IsPartOfPrefabInstance(door) && door.movingDoor && door.GetComponents<Collider>().Any(c => c.isTrigger), "door prefab");
                foreach (var casualty in game.casualties)
                    Require(casualty.animator && casualty.animator.runtimeAnimatorController && casualty.sound.spatialBlend == 1, "casualty setup");
                foreach (var clip in new[] { "TapWater", "RinseWater", "RegularAirway", "AgonalAirway", "Wheeze", "Cough", "MainsHum", "ElectricCrackle" })
                {
                    var recorded = Resources.Load<AudioClip>(clip);
                    var importer = (AudioImporter)AssetImporter.GetAtPath("Assets/FirstResponse/Resources/" + clip + ".wav");
                    Require(recorded && recorded.length > 1 && importer && !new SerializedObject(importer).FindProperty("m_Normalize").boolValue, "recorded clip " + clip);
                }
                foreach (var station in game.GetComponentsInChildren<Station>(true))
                {
                    Require(station.GetComponentInChildren<Collider>(), "station collider " + station.key);
                    Require(station.cue && station.cue.spatialBlend == 1, "station audio " + station.key);
                    Require(loc.Has(station.key), "station localization " + station.key);
                }
                foreach (var sign in game.signs)
                    Require(loc.Has(sign.key) && sign.surface, "sign setup " + sign.key);
                foreach (var lesson in ScenarioLesson.Rooms)
                    Require(lesson.Diagnoses.All(loc.Has) && loc.Has(lesson.Treatment) &&
                        loc.Has(lesson.WrongTreatment) && loc.Has("preview." + lesson.WrongTreatment),
                        "lesson " + lesson.CorrectDiagnosis);
                foreach (var renderer in game.GetComponentsInChildren<Renderer>(true))
                    Require(renderer is PanelRenderer || renderer.sharedMaterials.All(material => material && material.shader), "renderer " + renderer.name);
                foreach (var obj in game.GetComponentsInChildren<Transform>(true))
                    Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj.gameObject) == 0, "missing script " + obj.name);
                Debug.Log("First Response scene validation passed.");
            }
            finally { if (loadedHere) EditorSceneManager.CloseScene(scene, true); }
        }

        static void Require(bool valid, string context)
        {
            if (!valid) throw new InvalidOperationException("First Response validation failed: " + context);
        }

        [MenuItem("First Response/Build Windows")]
        public static void BuildWindows()
        {
            Validate();
            Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64), "Windows x86-64 module");
            Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneFile },
                target = BuildTarget.StandaloneWindows64,
                locationPathName = "Builds/Windows/FirstResponse.exe",
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Windows build " + report.summary.result + " with " + report.summary.totalErrors + " errors.");
            Debug.Log("First Response Windows build succeeded: " + report.summary.totalSize + " bytes.");
        }

        public static void GenerateValidateBuild()
        {
            Generate();
            Validate();
            BuildWindows();
        }

        static void Palette()
        {
            navy = Mat("Midnight", 0x253c4b); chalk = Mat("Chalk", 0xe1e3da); teal = Mat("Clinical teal", 0x248c80);
            metal = Mat("Satin aluminum", 0x7d909a, .5f); warmWood = Mat("Oak", 0xa67451);
            paper = Mat("Paper", 0xf5f1db); ruby = Mat("Emergency coral", 0xb4493d);
            dark = Mat("Rubber", 0x19242a); glass = Mat("Enamel blue", 0x54a8ba, .52f);
            concrete = Mat("Concrete", 0x7e8990); gold = Mat("Ochre", 0xd7a33c);

        }

        static Material Mat(string name, int hex, float gloss = .18f, string shader = "Standard")
        {
            string path = Generated + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            m = new Material(Shader.Find(shader)) { name = name };
            m.color = Color32From(hex);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Color Color32From(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        static Transform Node(Transform parent, string name, Vector3 at)
        {
            var obj = new GameObject(name).transform;
            if (parent) obj.SetParent(parent, false);
            obj.localPosition = at;
            return obj;
        }

        static Transform Shape(Transform parent, string name, Vector3 at, Vector3 size, Material material,
            PrimitiveType shape = PrimitiveType.Cube, bool solid = false)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = at;
            obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj.transform;
        }

        static Transform Box(Transform parent, string name, float x, float y, float z, float width, float height, float depth, Material material, bool solid = false)
            => Shape(parent, name, new Vector3(x, y, z), new Vector3(width, height, depth), material, PrimitiveType.Cube, solid);

        static AudioSource Spatial(Transform parent, float distance = 9f, float volume = .66f)
        {
            var audio = parent.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 1;
            audio.minDistance = .6f;
            audio.maxDistance = distance;
            audio.rolloffMode = AudioRolloffMode.Linear;
            audio.dopplerLevel = 0;
            audio.volume = volume;
            return audio;
        }

        static Station StationAt(Transform parent, string key, Vector3 point, StationKind kind,
            Vector3 size)
        {
            var t = Node(parent, key, point);
            t.gameObject.AddComponent<BoxCollider>().size = size;
            var station = t.gameObject.AddComponent<Station>();
            station.key = key;
            station.kind = kind;
            station.cue = Spatial(t);
            return station;
        }

        static void CreatePanels()
        {
            overlayPanel = Panel("Training HUD", PanelRenderMode.ScreenSpaceOverlay);
            worldPanel = Panel("Facility signs", PanelRenderMode.ScreenSpaceOverlay);
        }

        static PanelSettings Panel(string name, PanelRenderMode renderMode)
        {
            string path = Generated + "/" + name + ".asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (!panel)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, path);
            }
            panel.renderMode = renderMode;
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        static LocalSign Sign(Transform parent, string key, Vector3 position, float size = .045f, bool status = false, int room = -1)
        {
            var t = Node(parent, key + " sign", position);
            var quad = Shape(t, "Localized sign face", new Vector3(0, 0, -.019f), new Vector3(size * 80, size * 20, 1),
                Mat("World sign transparent", 0xffffff, 0, "Unlit/Transparent"), PrimitiveType.Quad);
            var sign = t.gameObject.AddComponent<LocalSign>();
            sign.surface = quad.GetComponent<Renderer>();
            sign.key = key;
            sign.showStatus = status;
            sign.room = room;
            return sign;
        }

        static void Lamp(Transform parent, Vector3 at, Color tint, float intensity = 2.45f, float range = 10)
        {
            Box(parent, "Recessed light well", at.x, at.y + .11f, at.z, 1.5f, .11f, .46f, metal);
            Box(parent, "Diffuser", at.x, at.y + .04f, at.z, 1.36f, .055f, .34f, Mat("Luminaire diffuser", 0xe8f8f7, 0, "Unlit/Color"));
            var light = Node(parent, "Ceiling light", at).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = tint;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = .42f;
            light.renderMode = LightRenderMode.ForcePixel;
        }

        static void Shell(Transform root, float width, float depth, Material floor, Material accent, Color tint)
        {
            string texture = floor.name == "Pale terrazzo" || floor.name == "Surface 0" ? "Terrazzo" :
                floor.name == "Surface 4" ? "Rubber" : floor.name == "Surface 1" ? "Stone" : "Oak";
            Surface(floor, texture, new Vector2(width / 1.8f, depth / 1.8f));
            Box(root, "Floor slab", 0, -.14f, 0, width, .28f, depth, floor, true);
            Box(root, "Ceiling", 0, 3.35f, 0, width + .2f, .16f, depth + .2f, chalk);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(root, "End wall", 0, 1.6f, side * depth / 2, width, 3.25f, .2f, side == 1 ? accent : chalk, true);
                Box(root, "Side wall", side * width / 2, 1.6f, 0, .2f, 3.25f, depth, chalk, true);
                Box(root, "Baseboard", side * (width / 2 - .13f), .09f, 0, .06f, .18f, depth, navy);
                Box(root, "Baseboard", 0, .09f, side * (depth / 2 - .13f), width, .18f, .06f, navy);
                Box(root, "Wall band", side * (width / 2 - .14f), 1.13f, 0, .03f, .12f, depth - .24f, accent);
                Lamp(root, new Vector3(side * width * .27f, 3.14f, -.3f), tint);
            }
        }

        static void Table(Transform room, Vector3 pos, float width, float depth, Material surface, float height = .82f)
        {
            Box(room, "Work surface", pos.x, height, pos.z, width, .10f, depth, surface, true);
            foreach (float dx in new[] { -.43f, .43f })
                foreach (float dz in new[] { -.39f, .39f })
                    Box(room, "Table leg", pos.x + width * dx, (height - .05f) / 2, pos.z + depth * dz, .085f, height - .05f, .085f, navy);
        }

        static void Cabinet(Transform p, Vector3 at, float width, float height, Material finish)
        {
            Box(p, "Cabinet carcass", at.x, at.y + height / 2, at.z, width, height, .53f, finish, true);
            for (int i = -1; i <= 1; i += 2)
            {
                Box(p, "Door slab", at.x + i * width * .25f, at.y + height * .5f, at.z - .285f, width * .47f, height * .91f, .04f, finish);
                Box(p, "Pull handle", at.x + i * width * .075f, at.y + height * .68f, at.z - .32f, .035f, .13f, .045f, metal);
            }
        }

        static void Seat(Transform p, Vector3 at, Material upholstery)
        {
            Table(p, at, .57f, .58f, upholstery, .45f);
            Box(p, "Seat back", at.x, .73f, at.z + .26f, .55f, .55f, .09f, upholstery, true);
        }

        static void Cross(Transform p, Vector3 at, float size, Material material)
        {
            Box(p, "Cross vertical", at.x, at.y, at.z, size * .3f, size, .025f, material);
            Box(p, "Cross horizontal", at.x, at.y, at.z, size, size * .3f, .026f, material);
        }

        static AudioSource Ambience(Transform parent)
        {
            var audio = Spatial(Node(parent, "Room ambience", new Vector3(0, 2.3f, 2)), 14, .25f);
            audio.loop = true;
            return audio;
        }
    }
}


