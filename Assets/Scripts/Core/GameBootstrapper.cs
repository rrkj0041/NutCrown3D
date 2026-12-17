using NutCrown.Audio;
using NutCrown.Data;
using NutCrown.Gameplay;
using NutCrown.Monetization;
using NutCrown.Progression;
using NutCrown.UI;
using NutCrown.Visuals;
using UnityEngine;

namespace NutCrown.Core
{
    /// <summary>
    /// Composition root. Creates every system in a fixed order and wires dependencies
    /// explicitly. Put it on one GameObject in the Main scene (the editor setup does this);
    /// if a scene has none, <see cref="AutoCreate"/> adds one so pressing Play always works.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class GameBootstrapper : MonoBehaviour
    {
        private static GameBootstrapper _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (_instance != null) return;
#if UNITY_2023_1_OR_NEWER
            var existing = Object.FindObjectsByType<GameBootstrapper>(FindObjectsSortMode.None);
#else
            var existing = Object.FindObjectsOfType<GameBootstrapper>();
#endif
            if (existing.Length > 0) return;
            new GameObject("NutCrown Bootstrapper").AddComponent<GameBootstrapper>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Build();
        }

        private void Build()
        {
            GameConfig config = GameConfig.LoadOrDefault();
            MobileOptimizer.Apply(config.TargetFrameRate, config.EnableShadows);

            // Data
            var save = gameObject.AddComponent<SaveService>();
            save.Initialize(new FileSaveStorage());
            gameObject.AddComponent<SceneLoader>();

            // Visual foundation
            var materials = new MaterialLibrary();
            NutColorPalette palette = NutColorPalette.LoadOrDefault();
            var env = new EnvironmentBuilder();
            Camera cam = env.Build(transform, materials, config.EnableShadows);

            var fx = new GameObject("Effects").AddComponent<EffectsManager>();
            fx.transform.SetParent(transform, false);
            fx.Initialize(materials);

            var showcase = new GameObject("Showcase").AddComponent<ShowcaseRig>();
            showcase.transform.SetParent(transform, false);
            showcase.Build(materials, palette);

            var director = cam.gameObject.AddComponent<CameraDirector>();
            director.Initialize(cam, showcase.Anchor);

            // Audio
            var audio = new GameObject("Audio").AddComponent<AudioManager>();
            audio.transform.SetParent(transform, false);
            audio.Initialize(SoundSettings.LoadOrDefault(), save.Data.Settings);
            UIButtonFx.Audio = audio;

            // Gameplay
            var pool = new GameObject("NutPool").AddComponent<NutPool>();
            pool.transform.SetParent(transform, false);
            pool.Initialize(ProceduralMeshes.Nut(), 48);

            var puzzle = new GameObject("Puzzle").AddComponent<PuzzleManager>();
            puzzle.transform.SetParent(transform, false);
            puzzle.Initialize(materials, palette, pool, fx, audio, config, cam, director);

            var input = puzzle.gameObject.AddComponent<ObjectSelectionManager>();
            input.Initialize(puzzle, config.DragThresholdPixels);
            input.Enabled = false;

            var levels = new LevelManager(LevelCatalog.LoadOrDefault());

            // Ads (abstracted; simulated test provider by default)
            AdsConfig adsConfig = AdsConfig.LoadOrDefault();
            var ads = new GameObject("Ads").AddComponent<AdsManager>();
            ads.transform.SetParent(transform, false);

            // Game + UI
            var game = gameObject.AddComponent<GameManager>();
            var ui = new GameObject("UI").AddComponent<UIManager>();
            ui.transform.SetParent(transform, false);

            game.Initialize(new GameManager.Services
            {
                Config = config,
                Save = save,
                Clock = new DeviceClock(),
                LevelManager = levels,
                Audio = audio,
                Ads = ads,
                Puzzle = puzzle,
                UI = ui,
                CameraDirector = director,
                Showcase = showcase,
                Input = input
            });
            ads.Initialize(adsConfig, save.Data, config.AdFrequency, game.Clock, AdsManager.CreateProvider(adsConfig, transform));
            ui.Build(game);
            StartCoroutine(game.Boot());
        }
    }
}
