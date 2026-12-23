using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace TinyWorkshop.Editor
{
    // 04_MainGame redesign: painted workshop (Art/Main, cut by Tools/redesign_assets.py),
    // sprite-sheet animators, kit-style HUD with bottom-right menus. Lab scenes keep the old builder path.
    public static partial class WorkshopSceneBuilder
    {
        const string MainArt = Root + "Art/Main/", AnimFolder = Root + "Animation/";
        [Serializable] sealed class V2 { public float x, y; public Vector2 V => new Vector2(x, y); }
        [Serializable]
        sealed class Layout
        {
            public V2 machineCap, machineSpark, machineOutlet, machineSize, terminalSize, platformSize;
            public V2[] machineLamps, lamps;
            public float floorTopY, platformTopFromBottom;
        }
        static Layout layout;
        static GameObject robotMainPrefab, machineMainPrefab;
        static Gear gearMainPrefab;
        static Font fontBold, fontSemi;
        static readonly Color InkText = new Color(.23f, .16f, .11f), SoftText = new Color(.42f, .3f, .2f), White = new Color(1, .97f, .9f), OutlineColor = new Color(.07f, .16f, .15f, .95f);
        // Gameplay geometry relative to the painted floor (same heights as the original prototype).
        static readonly Vector3[] MainPlatforms = { new Vector3(-1.52f, 1.125f, 2.8f), new Vector3(.62f, 2.225f, 3.2f), new Vector3(3.37f, 1.375f, 3.1f) };

        static Sprite MainSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(MainArt + name + ".png");
        static Sprite UiSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(MainArt + "UI/" + name + ".png");

        static void CreateMainGameAssets()
        {
            layout = JsonUtility.FromJson<Layout>(File.ReadAllText(MainArt + "layout.json"));
            foreach (var file in Directory.GetFiles(MainArt, "*.png", SearchOption.AllDirectories))
                AssetDatabase.ImportAsset(file.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
            fontBold = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/Baloo2-ExtraBold.ttf");
            fontSemi = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/Baloo2-SemiBold.ttf");
            Directory.CreateDirectory(AnimFolder);
            AssetDatabase.Refresh();
            var idle = SpriteClip("Robot_Idle", new[] { "robot_idle_0", "robot_idle_1", "robot_idle_0", "robot_idle_5" }, 3, true);
            var walk = SpriteClip("Robot_Walk", Enumerable.Range(0, 6).Select(i => "robot_walk_" + i).ToArray(), 10, true);
            var happy = SpriteClip("Robot_Happy", new[] { "robot_idle_3", "robot_idle_3" }, 3, false);
            var robotController = RobotController(idle, walk, happy);
            var machineController = LoopController("Machine", SpriteClip("Machine_Idle", Enumerable.Range(0, 4).Select(i => "machine_" + i).ToArray(), 4, true));
            var terminalController = LoopController("Terminal", SpriteClip("Terminal_Idle", Enumerable.Range(0, 4).Select(i => "terminal_" + i).ToArray(), 4, true));

            // Robot
            var robot = new GameObject("Robot_Main");
            robot.layer = 10;
            var body = robot.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.gravityScale = 3.5f;
            var collider = robot.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(.56f, .88f);
            collider.sharedMaterial = robotPhysics;
            // Movement, input, look and carried-gear stack are separate components.
            robot.AddComponent<RobotController2D>().SetProfile(movement[0]);
            robot.AddComponent<RobotInput>();
            var visual = MainSpriteRenderer("Visual", "robot_idle_0", new Vector2(0, -.44f), 10, robot.transform);
            var robotLook = robot.AddComponent<RobotPresentation>();
            robotLook.visual = visual.transform;
            robotLook.bodySprite = visual;
            robotLook.animator = Animated(visual.gameObject, robotController);
            robotLook.emote = MainSpriteRenderer("HeartBubble", "bubble_heart", new Vector2(.62f, 1.3f), 12, robot.transform);
            robotLook.emote.transform.localScale = Vector3.one * .8f;
            var stack = robot.AddComponent<RobotCarryStack>();
            stack.anchor = visual.transform;
            stack.gearSprite = MainSprite("gear_part");
            stack.offset = new Vector2(.42f, .5f);
            stack.scale = .7f;
            robotMainPrefab = PrefabUtility.SaveAsPrefabAsset(robot, Root + "Prefabs/Robot_Main.prefab");
            UnityEngine.Object.DestroyImmediate(robot);

            // Gear (silver part): main game settles on platforms; labs use a prototype-sized collider.
            gearMainPrefab = GearPrefab("Gear_Main", .29f, .5f, .2f, 1);
            gearLabPrefab = GearPrefab("Gear_Lab", .25f, .44f, -.25f, .86f);

            // Production machine: animated body, separate red cap, charge-lamp glows, ready sparks.
            var machine = new GameObject("WorkshopMachine_Main");
            // Rules, input and look are separate components.
            var comp = machine.AddComponent<WorkshopMachine>();
            comp.SetProfile(production[0]);
            var input = machine.AddComponent<MachineInput>();
            var look = machine.AddComponent<MachinePresentation>();
            var machineBody = MainSpriteRenderer("Body", "machine_0", Vector2.zero, 3, machine.transform);
            Animated(machineBody.gameObject, machineController);
            look.bodyVisual = machineBody.transform;
            look.pressGlow = MainSpriteRenderer("PressGlow", "soft_glow", layout.machineCap.V + new Vector2(0, .3f), 4, machine.transform);
            look.pressGlow.transform.localScale = Vector3.one * 1.5f;
            look.pressGlow.color = Color.clear;
            look.buttonVisual = MainSpriteRenderer("RedButton", "machine_cap", layout.machineCap.V, 5, machine.transform).transform;
            look.pressDepth = .08f;
            look.readySpark = MainSpriteRenderer("ReadySpark", "machine_spark", layout.machineSpark.V, 6, machine.transform);
            look.glowColors = new[] { new Color(.5f, 1, .45f), new Color(1, .9f, .35f), new Color(1, .45f, .35f) };
            look.chargeLights = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                look.chargeLights[i] = MainSpriteRenderer("ChargeGlow_" + i, "soft_glow", layout.machineLamps[i].V, 6, machine.transform);
                look.chargeLights[i].transform.localScale = Vector3.one * .6f;
                look.chargeLights[i].color = Color.clear;
            }
            var click = machine.AddComponent<BoxCollider2D>();
            click.size = new Vector2(layout.machineSize.x * .92f, 3.7f);
            click.offset = new Vector2(0, 1.85f);
            click.isTrigger = true;
            input.clickArea = click;
            comp.interactionRange = 2.6f;
            comp.outlet = new GameObject("GearOutlet").transform;
            comp.outlet.SetParent(machine.transform, false);
            // Launch from just behind the conveyor end, above it: clears the low platform's edge.
            comp.outlet.localPosition = layout.machineOutlet.V + new Vector2(-.3f, .2f);
            machineMainPrefab = PrefabUtility.SaveAsPrefabAsset(machine, Root + "Prefabs/WorkshopMachine_Main.prefab");
            UnityEngine.Object.DestroyImmediate(machine);
            terminalAnimator = terminalController;
            machineAnimator = machineController;
        }
        static AnimatorController terminalAnimator, machineAnimator;
        static Gear gearLabPrefab;
        static Gear GearPrefab(string name, float radius, float pickupRadius, float unreachableAbove, float visualScale)
        {
            var gear = new GameObject(name);
            gear.layer = 9;
            var gearBody = gear.AddComponent<Rigidbody2D>();
            gearBody.gravityScale = 2.2f;
            gearBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            gearBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            var circle = gear.AddComponent<CircleCollider2D>();
            circle.radius = radius;
            circle.sharedMaterial = gearPhysics;
            var component = gear.AddComponent<Gear>();
            component.unreachableAbove = unreachableAbove;
            MainSpriteRenderer("Visual", "gear_part", Vector2.zero, 8, gear.transform).transform.localScale = Vector3.one * visualScale;
            var pickup = new GameObject("PickupTrigger");
            pickup.layer = 11;
            pickup.transform.SetParent(gear.transform, false);
            pickup.AddComponent<CircleCollider2D>().isTrigger = true;
            pickup.GetComponent<CircleCollider2D>().radius = pickupRadius;
            pickup.AddComponent<GearPickup>().gear = component;
            var prefab = PrefabUtility.SaveAsPrefabAsset(gear, Root + "Prefabs/" + name + ".prefab").GetComponent<Gear>();
            UnityEngine.Object.DestroyImmediate(gear);
            return prefab;
        }

        static SpriteRenderer MainSpriteRenderer(string name, string sprite, Vector2 position, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent)
                go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = MainSprite(sprite) ?? UiSprite(sprite);
            sr.sharedMaterial = spriteMaterial;
            sr.sortingOrder = order;
            return sr;
        }
        static Animator Animated(GameObject go, RuntimeAnimatorController controller)
        {
            var animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }
        static AnimationClip SpriteClip(string name, string[] frames, float fps, bool loop)
        {
            string path = AnimFolder + name + ".anim";
            AssetDatabase.DeleteAsset(path);
            var clip = new AnimationClip { frameRate = fps, name = name };
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i <= frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = MainSprite(frames[Mathf.Min(i, frames.Length - 1)]) };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }
        static AnimatorController LoopController(string name, AnimationClip clip)
        {
            string path = AnimFolder + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.layers[0].stateMachine.AddState("Idle").motion = clip;
            return controller;
        }
        // Idle <-> Walk on |velocity.x|, Happy (^^ face) on trigger for pickups / deliveries.
        static AnimatorController RobotController(AnimationClip idle, AnimationClip walk, AnimationClip happy)
        {
            string path = AnimFolder + "Robot.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Happy", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle");
            sIdle.motion = idle;
            var sWalk = sm.AddState("Walk");
            sWalk.motion = walk;
            var sHappy = sm.AddState("Happy");
            sHappy.motion = happy;
            sm.defaultState = sIdle;
            var toWalk = sIdle.AddTransition(sWalk);
            toWalk.hasExitTime = false;
            toWalk.duration = 0;
            toWalk.AddCondition(AnimatorConditionMode.Greater, .5f, "Speed");
            var toIdle = sWalk.AddTransition(sIdle);
            toIdle.hasExitTime = false;
            toIdle.duration = 0;
            toIdle.AddCondition(AnimatorConditionMode.Less, .5f, "Speed");
            var toHappy = sm.AddAnyStateTransition(sHappy);
            toHappy.hasExitTime = false;
            toHappy.duration = 0;
            toHappy.canTransitionToSelf = false;
            toHappy.AddCondition(AnimatorConditionMode.If, 0, "Happy");
            var back = sHappy.AddTransition(sIdle);
            back.hasExitTime = true;
            back.exitTime = 1;
            back.duration = 0;
            return controller;
        }

        // ---------------------------------------------------------------- scene
        static void BuildMainGameScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            float floor = layout.floorTopY;
            var session = BeginPaintedScene(WorkshopMode.MainGame, gearMainPrefab, out var level);
            string[] names = { "LowPlatform", "MiddlePlatform", "RightPlatform" };
            var drops = new Vector2[3];
            for (int i = 0; i < 3; i++)
            {
                var p = MainPlatforms[i];
                Ground(names[i], new Vector2(p.x, floor + p.y - .225f), new Vector2(p.z, .45f), true, level);
            }
            // Launch order: low, right, middle -> the player has to climb for the last one.
            drops[0] = new Vector2(MainPlatforms[0].x, floor + MainPlatforms[0].y + .31f);
            drops[1] = new Vector2(MainPlatforms[2].x, floor + MainPlatforms[2].y + .31f);
            drops[2] = new Vector2(MainPlatforms[1].x, floor + MainPlatforms[1].y + .31f);
            session.gearDrops = drops;
            session.safeGearPoint = new Vector2(5.3f, floor + .4f);

            PlaceMachine(session, new Vector3(-5.29f, floor));

            var station = MainSpriteRenderer("DeliveryTerminal", "terminal_0", new Vector2(6.81f, floor), 3).gameObject;
            Animated(station, terminalAnimator);
            session.Station = station.AddComponent<RepairStation>();
            session.Station.session = session;
            session.Station.interactionRange = 2;
            session.Station.callout = MainSpriteRenderer("TruckBubble", "truck_bubble", new Vector2(1.25f, 2.75f), 7, station.transform);
            session.Station.callout.transform.localScale = Vector3.one * .55f;
            session.Station.confirm = MainSpriteRenderer("DeliveredCheck", "node_done", new Vector2(-.2f, 3.3f), 9, station.transform);

            PlaceRobot(session, new Vector3(-8.6f, floor + .46f));

            BuildHud(session);
            EditorSceneManager.SaveScene(scene, Root + "Scenes/04_MainGame.unity");
        }

        // ---------------------------------------------------------------- HUD
        static RectTransform Anchored(RectTransform rt, Vector2 anchor, Vector2 pivot)
        {
            var pos = rt.anchoredPosition;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            return rt;
        }
        static Image Img(string name, Transform parent, string sprite, Vector2 pos, Vector2 size, float slicedPpu = 0)
        {
            var image = Rect(name, parent, pos, size).gameObject.AddComponent<Image>();
            image.sprite = UiSprite(sprite) ?? MainSprite(sprite);
            image.raycastTarget = false;
            if (slicedPpu > 0)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = slicedPpu;
            }
            else
                image.preserveAspect = true;
            return image;
        }
        static Text T(string name, Transform parent, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align, bool bold = true, bool outline = false)
        {
            var text = Label(name, parent, pos, size, fontSize, color, align);
            text.font = bold ? fontBold : fontSemi;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline)
            {
                var o = text.gameObject.AddComponent<UnityEngine.UI.Outline>();
                o.effectColor = OutlineColor;
                o.effectDistance = new Vector2(1.6f, -1.6f);
            }
            return text;
        }
        static Button Clickable(Image image, UnityAction action, bool press = true)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1, 1, .92f);
            colors.pressedColor = new Color(.85f, .82f, .75f);
            colors.fadeDuration = .06f;
            button.colors = colors;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
            if (press)
                image.gameObject.AddComponent<UiPress>();
            return button;
        }
        static Text KeyButton(string label, Transform parent, Vector2 pos, Vector2 size, UnityAction action, int fontSize = 17)
        {
            var image = Img(label, parent, "keycap_wide", pos, size, 1.3f);
            Clickable(image, action);
            var text = T("Label", image.transform, new Vector2(0, 1), size, fontSize, InkText, TextAnchor.MiddleCenter);
            text.text = label;
            return text;
        }
        static RectTransform Bar(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var track = Img(name, parent, "bar_track", pos, size, 28f / size.y);
            var fill = Img("Fill", track.transform, "bar_fill", Vector2.zero, Vector2.zero, 28f / size.y).rectTransform;
            fill.anchorMin = new Vector2(0, 0);
            fill.anchorMax = new Vector2(0, 1);
            fill.pivot = new Vector2(0, .5f);
            fill.anchoredPosition = Vector2.zero;
            fill.sizeDelta = new Vector2(size.y, 0);
            return fill;
        }
        static GameObject Window(string name, Transform parent, string sprite, Vector2 size, WorkshopHud hud, Vector2 closeAt)
        {
            var window = Img(name, parent, sprite, new Vector2(0, 20), size, sprite == "window_plain" ? 1.2f : 0);
            window.raycastTarget = true;
            var close = Img("Close", window.transform, "keycap", closeAt, new Vector2(40, 42), 1.2f);
            Clickable(close, hud.ClosePanels);
            T("X", close.transform, new Vector2(0, 2), new Vector2(40, 40), 26, InkText, TextAnchor.MiddleCenter).text = "×";
            window.gameObject.SetActive(false);
            return window.gameObject;
        }

        static void BuildMainHud(WorkshopSession session, Canvas canvas, WorkshopHud hud)
        {
            var root = canvas.transform;
            hud.floaterFont = fontBold;
            hud.goalPips = new Image[0];
            hud.nodeDone = UiSprite("node_done");
            hud.nodeCurrent = UiSprite("node_current");
            hud.nodeEmpty = UiSprite("node_empty");

            // Top-left: objective card.
            var card = Anchored(Img("ObjectiveCard", root, "card", new Vector2(8, -6), new Vector2(304, 102)).rectTransform, new Vector2(0, 1), new Vector2(0, 1));
            var cardContent = Anchored(Rect("Content", card, Vector2.zero, new Vector2(304, 102)), new Vector2(.5f, .5f), new Vector2(.5f, .5f));
            hud.objectiveCard = card;
            hud.objectiveTitle = T("Title", cardContent, new Vector2(40, 20), new Vector2(196, 26), 18, InkText, TextAnchor.MiddleLeft);
            hud.objectiveStep = T("Step", cardContent, new Vector2(40, -1), new Vector2(196, 22), 14, SoftText, TextAnchor.MiddleLeft, false);
            hud.objectiveFill = Bar("Progress", cardContent, new Vector2(38, -25), new Vector2(188, 16));

            // Top-centre: step track (Üret / Topla / Teslim) ending in the reward gift.
            var stage = Anchored(Rect("StageTrack", root, new Vector2(0, -38), new Vector2(460, 60)), new Vector2(.5f, 1), new Vector2(.5f, .5f));
            var track = Img("Track", stage, "stage_track", new Vector2(50, 0), new Vector2(300, 40));
            track.preserveAspect = false;
            var pill = Img("StagePill", stage, "stage_label", new Vector2(-150, 0), new Vector2(136, 48), 92f / 48);
            hud.stageLabel = T("Label", pill.transform, new Vector2(0, 1), new Vector2(130, 40), 19, White, TextAnchor.MiddleCenter, true, true);
            hud.stageNodes = new Image[3];
            string[] stepNames = { "Üret", "Topla", "Teslim" };
            for (int i = 0; i < 3; i++)
            {
                hud.stageNodes[i] = Img("Node_" + i, stage, "node_empty", new Vector2(-40 + i * 78, 0), new Vector2(42, 42));
                T("Caption", hud.stageNodes[i].transform, new Vector2(0, -32), new Vector2(80, 18), 12, White, TextAnchor.MiddleCenter, true, true).text = stepNames[i];
            }
            hud.gift = Img("Gift", stage, "gift", new Vector2(198, 2), new Vector2(54, 48)).rectTransform;

            // Top-right: coins + carried gears; the "+" opens the related window.
            var coin = Anchored(Img("CoinCounter", root, "counter_coin", new Vector2(-180, -8), new Vector2(172, 52)).rectTransform, new Vector2(1, 1), new Vector2(1, 1));
            hud.coinCounter = coin;
            hud.coinText = T("Value", coin, new Vector2(4, 1), new Vector2(90, 40), 24, White, TextAnchor.MiddleCenter, true, true);
            var coinPlus = Img("Plus", coin, "card", new Vector2(58, 1), new Vector2(38, 38));
            coinPlus.color = Color.clear;
            Clickable(coinPlus, hud.OpenUpgrades, false);
            var gearCounter = Anchored(Img("GearCounter", root, "counter_gear", new Vector2(-10, -8), new Vector2(158, 53)).rectTransform, new Vector2(1, 1), new Vector2(1, 1));
            hud.gearCounter = gearCounter;
            hud.gearText = T("Value", gearCounter, new Vector2(4, 1), new Vector2(70, 40), 24, White, TextAnchor.MiddleCenter, true, true);
            var gearPlus = Img("Plus", gearCounter, "card", new Vector2(52, 1), new Vector2(38, 38));
            gearPlus.color = Color.clear;
            Clickable(gearPlus, hud.OpenMissions, false);

            // Bottom bar: title, control chips, menu buttons.
            BottomBar(root, new[] { (new[] { "mouse" }, "Tıkla: Üret"), (new[] { "A", "D" }, "Hareket"), (new[] { "SPACE" }, "Zıpla"), (new[] { "E" }, "Etkileşim"), (new[] { "TAB" }, "Menü") },
                new (string, UnityAction)[] { ("btn_home", hud.OpenHome), ("btn_build", hud.OpenUpgrades), ("btn_box", hud.OpenMissions), ("btn_settings", hud.OpenSettings) });

            // World hint pill + toast.
            var hint = Img("InteractionHint", root, "stage_label", Vector2.zero, new Vector2(240, 40), 92f / 40);
            hud.hint = T("Hint", hint.transform, new Vector2(0, 1), new Vector2(232, 34), 17, new Color(1, .9f, .62f), TextAnchor.MiddleCenter, true, true);
            hud.toast = T("Toast", root, new Vector2(0, -240), new Vector2(900, 30), 18, White, TextAnchor.MiddleCenter, true, true);

            // Missions window (box button / gear +)
            var missions = Window("MissionsWindow", root, "window_missions", new Vector2(520, 336), hud, new Vector2(262, 72));
            hud.missionsPanel = missions;
            T("TabActive", missions.transform, new Vector2(-104, 122), new Vector2(200, 40), 23, InkText, TextAnchor.MiddleCenter).text = "Görevler";
            var toUpgrades = Img("TabUpgrades", missions.transform, "card", new Vector2(136, 116), new Vector2(220, 64));
            toUpgrades.color = Color.clear;
            Clickable(toUpgrades, hud.OpenUpgrades, false);
            T("Label", toUpgrades.transform, Vector2.zero, new Vector2(220, 40), 19, White, TextAnchor.MiddleCenter, true, true).text = "Geliştirmeler";
            // Names, icons and counts are filled at runtime from the quest tree (WorkshopHud.RefreshMissions).
            hud.objectiveIcons = new[] { UiSprite("icon_gear"), UiSprite("icon_crate"), UiSprite("icon_truck") };
            hud.missionNames = new Text[3];
            hud.missionIcons = new Image[3];
            hud.missionFills = new RectTransform[3];
            hud.missionCounts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var row = Img("Row_" + i, missions.transform, "row", new Vector2(0, 30 - i * 63), new Vector2(474, 58), 1.25f).rectTransform;
                hud.missionIcons[i] = Img("Icon", row, "icon_gear", new Vector2(-202, 0), new Vector2(46, 42));
                hud.missionNames[i] = T("Name", row, new Vector2(-52, 11), new Vector2(220, 24), 17, InkText, TextAnchor.MiddleLeft);
                hud.missionCounts[i] = T("Count", row, new Vector2(170, 11), new Vector2(90, 24), 16, SoftText, TextAnchor.MiddleRight);
                hud.missionFills[i] = Bar("Progress", row, new Vector2(30, -12), new Vector2(370, 14));
            }

            hud.missionTotal = T("Total", missions.transform, new Vector2(0, -140), new Vector2(460, 24), 16, InkText, TextAnchor.MiddleCenter);

            // Upgrades window (hammer button / coin +): one row per UpgradeKind, plus undo.
            var upgrades = Window("UpgradesWindow", root, "window_upgrades", new Vector2(520, 322), hud, new Vector2(262, 70));
            hud.upgradesPanel = upgrades;
            var toMissions = Img("TabMissions", upgrades.transform, "card", new Vector2(-146, 109), new Vector2(214, 62));
            toMissions.color = Color.clear;
            Clickable(toMissions, hud.OpenMissions, false);
            T("Label", toMissions.transform, Vector2.zero, new Vector2(214, 40), 19, White, TextAnchor.MiddleCenter, true, true).text = "Görevler";
            T("TabActive", upgrades.transform, new Vector2(128, 116), new Vector2(240, 40), 23, InkText, TextAnchor.MiddleCenter).text = "Geliştirmeler";
            (string icon, string name, UnityAction buy)[] ups = { ("icon_gear", "Üretim Hızı", hud.BuyProductionSpeed), ("icon_box", "Çanta Kapasitesi", hud.BuyBagCapacity) };
            hud.upgradeLevels = new Text[ups.Length];
            hud.upgradeInfos = new Text[ups.Length];
            hud.upgradeButtons = new Image[ups.Length];
            for (int i = 0; i < ups.Length; i++)
            {
                var row = Img("Upgrade_" + i, upgrades.transform, "row", new Vector2(0, 22 - i * 76), new Vector2(474, 68), 1.25f).rectTransform;
                Img("Icon", row, ups[i].icon, new Vector2(-200, 0), new Vector2(50, 48));
                T("Name", row, new Vector2(-28, 11), new Vector2(240, 26), 19, InkText, TextAnchor.MiddleLeft).text = ups[i].name;
                hud.upgradeInfos[i] = T("Info", row, new Vector2(-28, -13), new Vector2(240, 20), 13, SoftText, TextAnchor.MiddleLeft, false);
                var chip = Img("Level", row, "lv_chip", new Vector2(126, 0), new Vector2(60, 34), 1);
                hud.upgradeLevels[i] = T("Lv", chip.transform, new Vector2(0, 1), new Vector2(60, 30), 15, SoftText, TextAnchor.MiddleCenter);
                hud.upgradeButtons[i] = Img("UpgradeButton", row, "btn_up", new Vector2(190, 0), new Vector2(52, 50));
                Clickable(hud.upgradeButtons[i], ups[i].buy);
            }
            hud.undoLabel = KeyButton("Undo", upgrades.transform, new Vector2(0, -116), new Vector2(300, 38), hud.UndoUpgrade, 16);
            hud.undoButton = hud.undoLabel.transform.parent.GetComponent<Image>();

            HomeWindow(session, root, hud);
            SettingsWindow(session, root, hud);
            CompletionWindow(session, root, hud);
        }
        // One control hint: key caps (or the mouse icon) followed by a label. Returns the next x.
        static float Chip(Transform parent, float x, string[] keys, string label)
        {
            foreach (var key in keys)
            {
                if (key == "mouse")
                {
                    Img("Mouse", parent, "icon_mouse", new Vector2(x + 12, 0), new Vector2(24, 30));
                    x += 30;
                    continue;
                }
                float w = key.Length == 1 ? 30 : 16 + key.Length * 11;
                var cap = Img("Key_" + key, parent, key.Length == 1 ? "keycap" : "keycap_wide", new Vector2(x + w / 2, 0), new Vector2(w, 32), 1.6f);
                T("K", cap.transform, new Vector2(0, 1), new Vector2(w, 30), key.Length == 1 ? 16 : 13, InkText, TextAnchor.MiddleCenter).text = key;
                x += w + 3;
            }
            var text = T("Label_" + label, parent, new Vector2(x + 5, 1), new Vector2(160, 30), 16, White, TextAnchor.MiddleLeft, false, true);
            text.rectTransform.pivot = new Vector2(0, .5f);
            text.text = label;
            return x + 5 + text.preferredWidth + 18;
        }
    }
}
