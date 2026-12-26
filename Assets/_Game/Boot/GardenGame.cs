using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceGirl
{
    /// <summary>Owns scene adapters and the active Garden run for the player and development routes.</summary>
    [RequireComponent(typeof(Camera))]
    internal sealed partial class GardenGame : MonoBehaviour
    {
        [SerializeField, Tooltip("Gameplay bindings. Menu navigation uses the project's UI actions.")]
        private InputActionAsset controls;
        [SerializeField, Tooltip("Campaign stages in play order. Each owns its timeline, artwork, and boss name.")]
        private CampaignStage[] campaign;
        [SerializeField, Tooltip("Standalone boss pairs for future stages, outside Campaign saves and unlocks.")]
        private CampaignStage[] bossPreviews;
        [SerializeField, Tooltip("Set on the generated one-stage demo scene to isolate it from campaign progress.")]
        private bool singleStageDemo;
        [SerializeField, Tooltip("Short verified Garden encounter retained as a development fallback.")]
        private TextAsset shortStage;
        [SerializeField, Tooltip("Vinyl sleeves, heroine cels and the Short Garden scenery.")]
        private ShortGardenArt shortArt;
        private FlightCels[] collection;
        private FlightCels selectedAlbum;
        [SerializeField, Tooltip("Development-only Prism experiment in the same Garden playfield.")]
        private TextAsset prismTest;
        [SerializeField, Tooltip("Canvas that presents the campaign menus and flight HUD.")]
        private GardenMenu menuView;
        private OnlineRecords online;
        [SerializeField] private GardenArt art;
        [SerializeField, Tooltip("Shared menu music and gameplay cues. Edit via Space Girl → Sound Library.")]
        private SoundLibrary sounds;

        // Tests supply an isolated slot before Start. A standalone player uses its local profile.
        internal IRunSaveStore SaveStore { private get; set; }
        internal IDisplaySettingsStore DisplayStore { private get; set; }
        internal IAudioSettingsStore AudioStore { private get; set; }
        internal IBindingStore BindingStore { private get; set; }
        private IGardenControls input;
        private IFlightInput pilot;
        private FlightReplay replay;
        private GardenPlaytest playtest;
        private bool replayRequested;
        private CampaignRunIdentity campaignIdentity;
        private bool ranked;
        private int prismMask, consecutive;
        internal bool Ranked => CampaignRun && ranked;
        private IGardenMenu menu;
        private GameText text;
        private IGardenField field;
        private IGardenAudio sound;
        private GardenStageData stageData;
        private StageEntry stageEntry;
        private int stageIndex;
        private enum RunKind { Campaign, Practice, Development, Demo, Tutorial, BossRush, ScoreAttack, BossPractice }
        private RunKind runKind;
        private bool CampaignRun => runKind == RunKind.Campaign;
        private bool RecordsEligible => CampaignRun && campaignIdentity.Eligible;
        private PracticeDifficulty difficulty;
        private bool sceneryTour;
        internal IPracticeUnlockStore PracticeStore { private get; set; }
        private readonly HashSet<string> reached = new();
        private readonly HashSet<string> savedUnlocks = new();
        private string unlockMessage;
        private GardenStageData activeStage, shortStageData;
#if UNITY_EDITOR
        private CanyonRehearsal rehearsal;
#endif
        private IGardenRun run;
        private bool flying, finishingBoss;
        /// <summary>Frozen during boss fireworks, then null when flight stops. Boss Rush can advance directly to the next arena.</summary>
        internal int? FlightTick => FlightWorld?.Tick;
        internal IGardenWorldView FlightWorld => flying ? run.World : null;
        private bool captureSceneryJoins;
        private int nextSceneryCapture;
        private static readonly int[] SceneryOffsets = { -160, 0, 160 };
        private double remainder;
        private float bank;
        private float? timeScaleBeforePause;
        private int width, height, enteredFrame;
        private Rect safeArea;

        /// <summary>Loads the authored routes, wires the scene adapters, and opens the main menu.</summary>
        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int language = Array.IndexOf(args, "-sg-language");
            string launchLanguage = language >= 0 && language + 1 < args.Length ? args[language + 1] : null;
            int replayArg = Array.IndexOf(args, "-sg-replay");
            replayRequested = Debug.isDebugBuild && replayArg >= 0;
            string scratch = Debug.isDebugBuild ? Environment.GetEnvironmentVariable("SPACE_GIRL_SAVE_DIRECTORY") : null;
            int testArg = Array.IndexOf(args, "-sg-garden-test");
            if (Debug.isDebugBuild && !Application.isEditor && testArg >= 0)
            {
                if (singleStageDemo || campaign[0].stageId != "midnight-garden" || string.IsNullOrEmpty(scratch))
                    throw new InvalidOperationException("Garden playtests require the full player and a scratch directory.");
                playtest = new GardenPlaytest(scratch, int.Parse(args[testArg + 1]), !replayRequested);
                Application.runInBackground = true;
            }
            string directory = string.IsNullOrEmpty(scratch) ? Application.persistentDataPath : scratch;
            if (replayRequested && string.IsNullOrEmpty(scratch)) directory = Path.Combine(directory, "Replay");
            if (singleStageDemo) directory = Path.Combine(directory, "Demo", campaign[0].stageId);
#if UNITY_EDITOR
            if (!singleStageDemo) rehearsal = CanyonRehearsal.TakeLaunch();
            if (rehearsal != null)
            {
                SaveStore = rehearsal;
                PracticeStore = rehearsal;
            }
#endif
            DisplayStore ??= new EasySaveDisplayStore(directory);
            AudioStore ??= new EasySaveAudioStore(directory);
            BindingStore ??= new EasySaveBindingStore(directory);
            if (singleStageDemo) stageData = campaign[0].Load();
            if (!singleStageDemo && Debug.isDebugBuild && Array.IndexOf(args, "-sg-scenery-tour") >= 0)
            {
                sceneryTour = true;
                var garden = campaign[0].Load();
                stageData = new GardenStageData
                {
                    seed = garden.seed,
                    sections = garden.sections,
                    minimumTicks = 280 * GardenTuning.Hz
                };
                Application.runInBackground = true;
                captureSceneryJoins = Array.IndexOf(args, "-sg-scenery-captures") >= 0;
            }
            if (replayRequested && replayArg + 1 < args.Length)
            {
                try
                {
                    replay = JsonUtility.FromJson<FlightReplay>(File.ReadAllText(args[replayArg + 1]));
                    Application.runInBackground = true;
                }
                catch (Exception error) { Debug.LogWarning($"Could not load flight replay: {error.Message}"); }
            }
            input = new GardenInput(controls, BindingStore, menuView.Touch);
            menu = menuView;
            field = new GardenField(GetComponent<Camera>(), art, campaign[0].scenery);
            sound = new GardenAudio(gameObject, sounds, AudioStore);
            var display = new DisplaySettings(DisplayStore, prefs =>
            {
                menu.ScaleHud(prefs.hudPercent);
                field.SetDisplay(prefs);
            });
            menuView.LanguageSelected = ApplyLanguage;
            ApplyLanguage(launchLanguage ?? display.Current.language);
            menu.SetSettings(input.Bindings, sound, display);
            // Injected profiles must never submit records through the player's live account.
            bool useDefaultProfile = SaveStore == null && Scores == null;
            if (!singleStageDemo) LoadProgression(directory);
            if (useDefaultProfile && !singleStageDemo && !replayRequested && !sceneryTour && playtest == null &&
                string.IsNullOrEmpty(scratch) && SaveStore is ICampaignProgressStore progress)
            {
                online = OnlineRecords.Connect(directory, progress, Scores, CampaignClearLedger.StageIds.ToArray());
                menuView.Online = online;
            }
            Resize();
#if UNITY_EDITOR
            if (rehearsal != null)
            {
                stageIndex = Array.FindIndex(campaign, stage => stage.stageId == CanyonRehearsal.StageId);
                var stage = campaign[stageIndex];
                activeStage = stage.Load();
                stageEntry = stage.PracticeEntry;
                runKind = RunKind.Development;
                NewRun();
                return;
            }
#endif
            MainMenu();
            if (playtest != null)
            {
                selectedAlbum = Albums[(int)Heroine.GlamRock];
                campaignIdentity = CampaignRunIdentity.Start(true);
                EnterStage(0, StageEntry.Starter);
            }
        }

        /// <summary>Apply the launch override or profile choice without restarting a paused run.</summary>
        private void ApplyLanguage(string language)
        {
            bool automatic = string.IsNullOrEmpty(language);
            string requested = automatic ? System.Globalization.CultureInfo.CurrentUICulture.Name : language;
            text = new GameText(requested, tag => Resources.Load<TextAsset>("Localization/" + tag)?.text);
            menuView.SetText(text, automatic);
            if (run != null) RefreshStageTitle();
        }

        /// <summary>Rebuild the current stage and boss captions on entry or a language change during pause.</summary>
        private void RefreshStageTitle()
        {
            var stage = FlightStage;
            string title = text.FromSource(stage.title);
            string label = CampaignRun ? text.Format("hud.level", stageIndex + 1, title) : title;
            if (runKind == RunKind.Practice) label = text.Format("hud.practice", text["practice." + difficulty], title);
            if (Challenge) label = text.Format("challenge.hud", ChallengeTitle, text["practice." + difficulty], stageIndex + 1);
            if (runKind == RunKind.Tutorial) label = text["menu.tutorial"];
            menu.SetStage(label, stage.bossTitle, stage.midBossTitle);
        }

        /// <summary>Opens the campaign and Practice stores for the full player.</summary>
        private void LoadProgression(string directory)
        {
            SaveStore ??= new EasySaveRunStore(directory);
            PracticeStore ??= new EasySavePracticeStore(directory);
            Scores ??= new ArcadeScores(directory);
            try
            {
                savedUnlocks.UnionWith(PracticeStore.Load());
                reached.UnionWith(savedUnlocks);
            }
            catch (Exception error)
            {
                unlockMessage = text["practice.loadFailed"];
                Debug.LogWarning($"{unlockMessage} {error.Message}");
            }
        }

        /// <summary>Ends the current run and restores the Garden title screen.</summary>
        private void MainMenu()
        {
#if UNITY_EDITOR
            if (rehearsal != null)
            {
                UnityEditor.EditorApplication.ExitPlaymode();
                return;
            }
#endif
            RestoreClock();
            StopFlight();
            sound.StartPlaylist(sounds.menu.Gain, sounds.menu.Clip);
            sound.Section(null);
            run = null;
            selectedAlbum = null;
            field.Attract(campaign[0].scenery);
            Action resume = null;
            Func<string> slotMessage = null;
            if (!sceneryTour && !singleStageDemo)
            {
                try
                {
                    var save = SaveStore.Load();
                    if (save != null)
                    {
                        int index = Array.FindIndex(campaign, stage => stage.stageId == save.stageId);
                        if (index > 0 && StageEntry.TryRestore(save, out var entry) && HasValidAllies(index, entry.Kittens))
                        {
                            // An older checkpoint proves arrival at every preceding stage.
                            for (int prior = 0; prior < index; prior++) RememberStage(campaign[prior].stageId);
                            resume = () => ContinueCampaign(index, entry, save);
                            slotMessage = () => text.Format("menu.resumeStage", text.FromSource(campaign[index].title));
                        }
                        else slotMessage = () => text["save.incompatible"];
                    }
                }
                catch (Exception error)
                {
                    Debug.LogWarning($"Could not load the campaign checkpoint: {error.Message}");
                    slotMessage = () => text["save.unreadable"];
                }
            }
            menu.MainMenu(StartPlay, resume, slotMessage, singleStageDemo ? null : ShowPractice,
                Application.Quit, singleStageDemo ? campaign[0].title : null, singleStageDemo ? null : Arcade);
        }

        /// <summary>Restore Arcade scenery and music on entry or return from a flight.</summary>
        private void PrepareArcadeMenu()
        {
            RestoreClock();
            StopFlight();
            field.Attract(campaign[0].scenery);
            sound.StartPlaylist(sounds.menu.Gain, sounds.menu.Clip);
        }

        /// <summary>Return to the optional activities without reading or writing a campaign entrance.</summary>
        private void Arcade()
        {
            PrepareArcadeMenu();
            CampaignClearLedger ledger = null;
            try { ledger = (SaveStore as ICampaignProgressStore)?.LoadLedger() ?? new CampaignClearLedger(); }
            catch (Exception error) { Debug.LogWarning($"Could not read local records: {error.Message}"); }
            menu.Arcade(Tutorial, MainMenu, ledger, campaign, ShowScoreAttack,
                ledger?.unlocked.Contains(CampaignClearLedger.Campaign) == true ? ChooseBossRush : null, ShowBossPairs);
        }

        /// <summary>Use an empty Garden timeline and the standard first kit for each lesson.</summary>
        private void Tutorial()
        {
            stageIndex = 0;
            selectedAlbum = Albums[0];
            stageEntry = StageEntry.Starter;
            activeStage = new GardenStageData { waves = Array.Empty<Wave>(), sections = campaign[0].Load().sections, minimumTicks = int.MaxValue };
            runKind = RunKind.Tutorial;
            difficulty = PracticeDifficulty.Normal;
            NewRun();
        }

        /// <summary>Records a campaign arrival once and keeps the stage available this session if writing fails.</summary>
        private void RememberStage(string id)
        {
            reached.Add(id);
            if (savedUnlocks.Contains(id)) return;
            try
            {
                PracticeStore.Unlock(id);
                savedUnlocks.Add(id);
            }
            catch (Exception error)
            {
                unlockMessage = text["practice.saveFailed"];
                Debug.LogWarning($"{unlockMessage} {error.Message}");
            }
        }

        /// <summary>Allows every stage in the Editor and development builds without granting campaign unlocks.</summary>
        private bool CanPractice(CampaignStage stage) => Debug.isDebugBuild || reached.Contains(stage.stageId);

        /// <summary>Offers available Practice stages in campaign order.</summary>
        private void ShowPractice() => menu.Practice(Array.FindAll(campaign, CanPractice),
            sound.Preview, StartPractice, ChooseAlbum, MainMenu, unlockMessage);

        /// <summary>Starts a single-stage attempt from its authored kit on the selected difficulty.</summary>
        private void StartPractice(CampaignStage stage, PracticeDifficulty selected)
        {
            stageIndex = Array.IndexOf(campaign, stage);
            stageEntry = stage.PracticeEntry;
            activeStage = stage.Load();
            runKind = RunKind.Practice;
            difficulty = selected;
            NewRun();
        }

        /// <summary>Checks the saved allies against the rescue capacity of the stages already cleared.</summary>
        private bool HasValidAllies(int destination, int kittens)
        {
            int capacity = 0;
            for (int index = 0; index < destination; index++)
                capacity = Math.Max(capacity, campaign[index].Load().EffectiveKittenCap);
            return kittens <= capacity;
        }

        /// <summary>Starts the selected demo, the scenery tour, or a fresh campaign through the same Play action.</summary>
        private void StartPlay()
        {
            if (singleStageDemo)
            {
                stageIndex = 0;
                activeStage = stageData;
                stageEntry = campaign[0].PracticeEntry;
                runKind = RunKind.Demo;
                difficulty = PracticeDifficulty.Normal;
                NewRun();
            }
            else if (sceneryTour) StartRoute(stageData);
            else menu.ChooseRecord(shortArt, Albums, text["menu.campaign"], album =>
            {
                selectedAlbum = album;
                campaignIdentity = CampaignRunIdentity.Start(replayRequested);
                ranked = campaignIdentity.Eligible;
                prismMask = consecutive = 0;
                EnterStage(0, StageEntry.Fresh(difficulty), showOpening: !replayRequested && shortArt.opening);
            }, MainMenu, level => difficulty = level);
        }

        /// <summary>Opens the short encounter for record tests without changing the campaign save.</summary>
        internal void StartShortGarden()
        {
            shortStageData ??= JsonUtility.FromJson<GardenStageData>(shortStage.text);
            ChooseAlbum(_ => StartRoute(shortStageData), MainMenu);
        }

        /// <summary>Reuses the same slices on Retry, Next Level and Continue.</summary>
        private FlightCels[] Albums => collection ??= new[]
            {
                new FlightCels(shortArt, Heroine.GlamRock),
                new FlightCels(shortArt, Heroine.DiscoQueen),
                new FlightCels(shortArt, Heroine.SpaceRacer)
            };

        /// <summary>Commits a record only on confirmation. Browsing never writes campaign progress.</summary>
        private void ChooseAlbum(Action<Heroine> ready, Action back)
        {
            menu.ChooseRecord(shortArt, Albums, text["menu.practice"], album =>
            {
                selectedAlbum = album;
                ready(album.Heroine);
            }, back);
        }

        /// <summary>Starts the development route for exercising Prism progression.</summary>
        internal void StartPrismTest() => StartRoute(JsonUtility.FromJson<GardenStageData>(prismTest.text));

        /// <summary>Starts a development route with a fresh loadout and the authored enemy timing.</summary>
        private void StartRoute(GardenStageData route)
        {
            stageIndex = 0;
            route.enemyRadii ??= (stageData ??= campaign[0].Load()).enemyRadii;
            stageEntry = StageEntry.Starter;
            activeStage = route;
            runKind = RunKind.Development;
            difficulty = PracticeDifficulty.Normal;
            NewRun();
        }

        /// <summary>Transfers the cleared stage's exit loadout once and starts the next authored encounter.</summary>
        private void NextStage()
        {
            if (flying || !CampaignRun || !run.Cleared || stageIndex + 1 >= campaign.Length) return;
            EnterStage(stageIndex + 1, run.Result.Exit);
        }

        /// <summary>Restores the campaign's identity before entering a saved destination.</summary>
        private void ContinueCampaign(int index, StageEntry entry, RunCheckpoint checkpoint)
        {
            selectedAlbum = Albums[(int)entry.Heroine];
            campaignIdentity = CampaignRunIdentity.Resume(checkpoint, replayRequested);
            ranked = campaignIdentity.Eligible && checkpoint.version >= 6 && checkpoint.ranked;
            prismMask = checkpoint.prismMask;
            consecutive = checkpoint.consecutive;
            EnterStage(index, entry);
        }

        /// <summary>Starts Next Level or Continue from the same entrance snapshot and resets the retry point.</summary>
        private void EnterStage(int index, StageEntry entry, bool showOpening = false)
        {
            runKind = RunKind.Campaign;
            difficulty = entry.Difficulty;
            if (index > 0 && (ranked || consecutive > 0)) ConsumeRankedEntrance(index);
            RememberStage(campaign[index].stageId);
            stageEntry = entry;
            stageIndex = index;
            activeStage = campaign[index].Load();
            if (playtest != null) activeStage.seed = playtest.Seed;
            NewRun(showOpening);
        }

        /// <summary>Mark the saved entrance as used before play. The live attempt retains its eligibility.</summary>
        private void ConsumeRankedEntrance(int index)
        {
            try
            {
                if (SaveStore is ICampaignProgressStore progress &&
                    progress.TryConsumeEntrance(campaignIdentity.Id, campaign[index].stageId, ranked, consecutive)) return;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Could not verify ranked entrance: {error.Message}");
            }
            ranked = false;
            consecutive = 0;
        }

        /// <summary>Restarts at the original loadout and disqualifies even a retry from a clear screen.</summary>
        private void Retry()
        {
            if (CampaignRun)
            {
                if (run.Cleared && stageIndex + 1 < campaign.Length) ConsumeRankedEntrance(stageIndex + 1);
                consecutive = 0;
                ranked = false;
            }
            NewRun();
        }

        /// <summary>Resets the simulation, scenery, and camera bank for the selected route.</summary>
        private void NewRun(bool showOpening = false)
        {
            var stage = FlightStage;
            var track = CampaignRun || runKind == RunKind.Demo ? replay?.Open(stage.stageId) : null;
            pilot = track ?? input;
            bank = 0;
#if UNITY_EDITOR
            if (rehearsal != null) run = rehearsal.Prepare(activeStage, stageEntry, out bank);
            else
#endif
            {
                var encounter = new GardenEncounter(activeStage, stageEntry, difficulty, selectedAlbum?.Heroine ?? Heroine.GlamRock);
                run = encounter;
                if (CampaignRun) encounter.Feats.prismMask = prismMask;
                if (runKind == RunKind.Tutorial) encounter.BeginLesson();
                if (playtest != null) pilot = playtest.Begin(encounter, track);
            }
            if (pilot != input) Debug.Log($"Replay entered {stage.stageId} at score {run.Score}, hearts {run.Hearts}.");
            RefreshStageTitle();
            field.BeginRun(activeStage.sections, stage.scenery, selectedAlbum, activeStage == shortStageData ? shortArt : null);
            nextSceneryCapture = 0;
            if (showOpening)
            {
                // Hold the actual entrance at tick zero underneath the final dissolve.
                RenderFlight();
                menu.Opening(shortArt, selectedAlbum, run.World.Torso, sound, StartFlight);
            }
            else StartFlight();
        }

        /// <summary>Starts the stage playlist and enables input once, including after a skip.</summary>
        private void StartFlight()
        {
            var stage = FlightStage;
            if (runKind == RunKind.BossPractice && stage.musicPlaylist.Length == 0)
                sound.StartPlaylist(sounds.menu.Gain, sounds.menu.Clip);
            else sound.StartPlaylist(stage.musicLevel * .01f, stage.musicPlaylist);
            Resume();
        }

        /// <summary>Returns control to the pilot and discards accumulated menu time.</summary>
        private void Resume()
        {
            RestoreClock();
            enteredFrame = Time.frameCount;
            if (!flying) input.EnterFlight();
            flying = true;
            remainder = 0;
            menu.Flight();
            menu.Read(run);
            RenderFlight();
            sound.Mix(true);
            sound.Section(run.World.Section?.Id);
        }

        /// <summary>Disables gameplay input and switches to the menu music level.</summary>
        private void StopFlight()
        {
            flying = false;
            input.LeaveFlight();
            field.ClearShake();
            sound.Mix(false);
        }

        /// <summary>Freezes the clock and opens the in-flight menu.</summary>
        private void Pause()
        {
            SaveAttemptAwards();
            StopFlight();
            timeScaleBeforePause = Time.timeScale;
            Time.timeScale = 0;
            menu.Pause(Resume, Challenge ? StartChallenge : Retry, MainMenu, Challenge);
        }

        /// <summary>Stops the simulation on the deciding tick and finishes the last-heart sequence before stats.</summary>
        private IEnumerator Finish()
        {
            if (run.Cleared)
            {
                finishingBoss = true;
                yield return field.FinishBoss(run.World.Tick);
                finishingBoss = false;
            }
            if (Rush && run.Cleared && stageIndex + 1 < campaign.Length)
            {
                AdvanceRush();
                yield break;
            }
            StopFlight();
            bool liveCampaign = CampaignRun && pilot == input && !replayRequested && playtest == null;
            bool signalLost = !run.Cleared && liveCampaign;
            if (!run.Cleared)
            {
                SaveAttemptAwards();
                // Hold the impact pose briefly so the player can see what hit them.
                yield return new WaitForSecondsRealtime(.1f);
                sound.Play(new GardenEvent(Cue.Defeat, run.World.Torso, null), stageEntry.Heroine);
                yield return field.ExplodePilot(run.World);
                if (!signalLost) yield return menu.Defeated();
            }
            if (Challenge)
            {
                ShowBoard(new ArcadeScore { heroine = run.Heroine.ToString(), points = run.Score, cleared = run.Cleared });
                yield break;
            }
            bool hasNext = run.Cleared && CampaignRun && stageIndex + 1 < campaign.Length;
            if (pilot != input) Debug.Log($"Replay result {campaign[stageIndex].stageId} clear={run.Cleared} tick={run.World.Tick} score={run.Score} hits={run.Result.Level.HitsTaken}.");
            string saveMessage = null;
            if (CampaignRun && run.Cleared)
            {
                try
                {
                    bool firstLight = CommitCampaignClear(hasNext);
                    if (hasNext) saveMessage = text["save.saved"];
                    else if (ranked) saveMessage = text["results.oneCredit"];
                    if (firstLight)
                        saveMessage = text["save.firstLight"] + (hasNext ? "\n" + saveMessage : "");
                }
                catch (Exception error)
                {
                    Debug.LogWarning($"Could not update the campaign checkpoint: {error.Message}");
                    saveMessage = text[hasNext ? "save.failed" : "save.clearFailed"];
                }
                if (!hasNext && liveCampaign)
                    yield return menu.Ending(shortArt, selectedAlbum, campaign);
            }
            menu.Results(run.Result, run.Cleared, CampaignRun, FlightStage.title, hasNext ? campaign[stageIndex + 1].title : null,
                hasNext ? NextStage : null, Retry, MainMenu, hasNext ? Application.Quit : null, saveMessage,
                runKind == RunKind.Practice ? ShowPractice : runKind == RunKind.BossPractice ? ShowBossPairs : null, difficulty);
            if (signalLost) yield return menu.SignalLost(shortArt);
            playtest?.Results();
        }

        /// <summary>Take a stage-local snapshot without counting the entrance history twice.</summary>
        private CampaignStageClear AttemptStats(StageResult result) => new CampaignStageClear
        {
            runId = campaignIdentity.Id, stageId = campaign[stageIndex].stageId, difficulty = difficulty.ToString(),
            heroine = result.Exit.Heroine.ToString(), totalScore = result.Exit.Score,
            score = result.ScoreEarned, ticks = result.Level.Ticks, enemiesDefeated = result.Level.EnemiesDefeated,
            hitsTaken = result.Level.HitsTaken, rescues = result.Level.Rescues,
            grazes = result.Level.Grazes, recordsCollected = result.Level.RecordsCollected,
            hasWeaponAccuracy = result.Level.Accuracy.HasValue, accuracy = result.Level.Accuracy.GetValueOrDefault()
        };

        /// <summary>Flush earned pickups and combat goals outside the live simulation, even on defeat.</summary>
        private void SaveAttemptAwards()
        {
            if (!RecordsEligible || run is not GardenEncounter encounter || SaveStore is not ICampaignProgressStore progress) return;
            prismMask = encounter.Feats.prismMask;
            try
            {
                progress.RecordAttempt(AttemptStats(run.Result), encounter.Feats);
                online?.Changed();
            }
            catch (Exception error) { Debug.LogWarning($"Could not save achievements: {error.Message}"); }
        }

        /// <summary>Keep a live pilot paused after an interruption, without interrupting the boss exit sequence.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!paused) return;
            input?.StopRumble();
            if (!flying) return;
            if (pilot == input && !finishingBoss && !sceneryTour && !replayRequested) Pause();
            else SaveAttemptAwards();
        }

        /// <summary>Release the active controller when switching away during a pulse.</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) input?.StopRumble();
        }

        /// <summary>Motor timeouts need an active frame loop.</summary>
        private void OnDisable()
        {
            input?.StopRumble();
        }

        /// <summary>Preserve live achievements when quitting directly from gameplay.</summary>
        private void OnApplicationQuit()
        {
            if (flying) SaveAttemptAwards();
        }

        /// <summary>Saves a confirmed campaign clear with its next entrance, or removes the entrance after the finale.</summary>
        private bool CommitCampaignClear(bool hasNext)
        {
            var result = run.Result;
            bool eligible = RecordsEligible;
            var feats = (run as GardenEncounter)?.Feats;
            if (eligible && feats != null)
            {
                prismMask = feats.prismMask;
                feats.finalKittens = result.Exit.Kittens;
                feats.consecutive = ++consecutive;
            }
            var next = hasNext ? result.Exit.Checkpoint(campaign[stageIndex + 1].stageId) : null;
            if (next != null)
            {
                next.runId = campaignIdentity.Id;
                next.recordsEligible = eligible;
                next.ranked = eligible && ranked;
                next.prismMask = prismMask;
                next.consecutive = consecutive;
            }
            if (eligible && SaveStore is ICampaignProgressStore progress)
            {
                var clear = AttemptStats(result);
                clear.ranked = ranked && !hasNext;
                bool first = progress.RecordClear(clear, next, feats);
                online?.Changed();
                return first;
            }
            if (next != null) SaveStore.Save(next);
            else SaveStore.Clear();
            return false;
        }

        /// <summary>Fits the world camera and UI frame to the current window.</summary>
        private void Resize()
            => Layout(Screen.width, Screen.height, Screen.safeArea);

        /// <summary>Applies the same layout to the active window and offscreen test surfaces.</summary>
        internal void Layout(int surfaceWidth, int surfaceHeight, Rect? safe = null)
        {
            width = Mathf.Max(1, surfaceWidth);
            height = Mathf.Max(1, surfaceHeight);
            safeArea = safe ?? new Rect(0, 0, width, height);
            field.Layout(width, height);
            menu.Layout(width, height, safeArea);
        }

        /// <summary>Preserves the pilot’s bank across the handoff from a recorded route to live flight.</summary>
        internal static float AdvanceBank(float bank, float deltaY) => Mathf.Lerp(bank, deltaY * 1.65f, .25f);

        /// <summary>Samples one frame of input and presents the results of each elapsed simulation tick.</summary>
        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            input.UpdateRumble(now);
            online?.Tick(now, !flying);
            sound.UpdateMusic();
            if (width != Screen.width || height != Screen.height || safeArea != Screen.safeArea) Resize();
            if (!flying || finishingBoss || Time.frameCount == enteredFrame) return;
            if (playtest == null)
            {
                input.Sample();
                if (pilot == input && input.ControllerLost)
                {
                    Pause();
                    return;
                }
                if (input.PausePressed)
                {
                    if (runKind == RunKind.Tutorial) Arcade();
                    else Pause();
                    return;
                }
                if (input.CapturePressed) StartCoroutine(Capture());
                remainder += Math.Min(Time.unscaledDeltaTime, 0.2f);
            }
            else remainder += 2.0; // Batch normal ticks per render. The encounter still owns the clock.
            const double step = 1.0 / GardenTuning.Hz;
            while (remainder >= step)
            {
                remainder -= step;
                float y = run.World.Torso.Y;
                run.Step(pilot);
                playtest?.AfterTick();
                bank = AdvanceBank(bank, run.World.Torso.Y - y);
                foreach (var evt in run.Events)
                {
                    if (pilot != input && (evt.Cue == Cue.Hurt || evt.Cue == Cue.BossPhase))
                        Debug.Log($"Replay {evt.Cue} {evt.Source} at tick {run.World.Tick}.");
                    if (evt.Cue == Cue.BossEnter && FlightStage.bossMusic)
                        sound.StartPlaylist(FlightStage.bossLevel * .01f, FlightStage.bossMusic);
                    sound.Play(evt, run.Heroine, run.World.RecordsCollected == GardenTuning.AlbumSize);
                    if (pilot == input && Application.isFocused) input.Rumble(evt, now);
                    field.Feedback(evt, run.World.Tick);
                    menu.Feedback(evt, run);
                    if (evt.Cue == Cue.Section) sound.Section(run.World.Section.Id);
                }
                if (runKind == RunKind.Tutorial && run is GardenEncounter lesson)
                {
                    lesson.Teach();
                    if (lesson.LessonStep > 9)
                    {
                        Arcade();
                        return;
                    }
                }
                if (run.Cleared || run.Hearts == 0) break;
            }
            RenderFlight();
            menu.Read(run);
            if (captureSceneryJoins && activeStage == stageData) CaptureSceneryJoin();
            if (run.Cleared || run.Hearts == 0) StartCoroutine(Finish());
        }

        /// <summary>Samples the soundtrack only for stages with music-driven scenery.</summary>
        private void RenderFlight() => field.Render(run.World, bank,
            FlightStage.scenery.skylinePulse > 0 ? sound.MusicSeconds : null);

        /// <summary>Saves the approach, center, and exit of each authored panorama join in a scenery tour.</summary>
        private void CaptureSceneryJoin()
        {
            int join = nextSceneryCapture / SceneryOffsets.Length;
            int sample = nextSceneryCapture % SceneryOffsets.Length;
            if (join >= field.PanoramaJoins.Count)
            {
                if (join == field.PanoramaJoins.Count && sample == 0 &&
                    run.World.Tick >= stageData.minimumTicks - 12)
                {
                    nextSceneryCapture++;
                    StartCoroutine(Capture("GardenScenery-Clearing"));
                }
                return;
            }
            if (run.World.MiddleScroll < field.PanoramaJoins[join] + SceneryOffsets[sample]) return;
            nextSceneryCapture++;
            StartCoroutine(Capture($"GardenScenery-{join + 1}-{sample + 1}-tick{run.World.Tick:00000}"));
        }

        /// <summary>Wait for the HUD to render before encoding. Only the next frame shows confirmation.</summary>
        private IEnumerator Capture(string sceneryCapture = null)
        {
            yield return new WaitForEndOfFrame();
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                var folder = Path.Combine(Application.persistentDataPath, "Screenshots");
                Directory.CreateDirectory(folder);
                var prefix = sceneryCapture ?? campaign[stageIndex].stageId;
                var filename = $"{prefix}-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Time.frameCount}.png";
                File.WriteAllBytes(Path.Combine(folder, filename), texture.EncodeToPNG());
                if (sceneryCapture == null) menu.Notify(text["notice.saved"]);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Screenshot failed: {error.Message}");
                menu.Notify(text["notice.failed"]);
            }
            finally { Destroy(texture); }
        }

        /// <summary>Restores the time scale saved when this run entered pause.</summary>
        private void RestoreClock()
        {
            if (timeScaleBeforePause.HasValue) Time.timeScale = timeScaleBeforePause.Value;
            timeScaleBeforePause = null;
        }

        /// <summary>Restores the clock and releases the input and rendering resources owned by this scene.</summary>
        private void OnDestroy()
        {
            RestoreClock();
            online?.Dispose();
            playtest?.Dispose();
            input?.Dispose();
            field?.Dispose();
            if (collection != null)
                foreach (var album in collection) album.Dispose();
        }
    }
}
