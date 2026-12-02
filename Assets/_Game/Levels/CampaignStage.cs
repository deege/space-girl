using System;
using UnityEngine;

namespace SpaceGirl
{
    internal enum PracticeDifficulty { Easy, Normal, Hard }

    /// <summary>Stage-exclusive content selected by the campaign in play order.</summary>
    [CreateAssetMenu(menuName = "Space Girl/Campaign Stage")]
    internal sealed class CampaignStage : ScriptableObject
    {
        [Tooltip("Stable stage ID for authoring and replay receipts.")] public string stageId;
        [Tooltip("Stage name used by the HUD and results.")] public string title;
        [Tooltip("Name displayed above the boss health bar.")] public string bossTitle;
        [Tooltip("Seeded section, wave, terrain and rescue tracks.")] public TextAsset timeline;
        [Tooltip("Music clips in playback order. The list repeats after the last clip. Leave empty for silence.")]
        public AudioClip[] musicPlaylist = Array.Empty<AudioClip>();
        [SerializeField, Range(1, GardenTuning.MaxPower), Tooltip("Regular weapon power on every Practice attempt.")]
        private int practicePower = 1;
        [SerializeField, Tooltip("One starting charge in Practice. Power means no stored charge.")]
        private PrismKind practicePrism;
        public StageArt scenery;

        internal StageEntry PracticeEntry => StageEntry.Practice(practicePower, practicePrism);

        /// <summary>Loads this stage's authored tracks into a fresh, scene-independent definition.</summary>
        internal GardenStageData Load() => JsonUtility.FromJson<GardenStageData>(timeline.text);
    }

    [Serializable]
    internal sealed class StageArt
    {
        [Tooltip("Backdrop and optional sky used behind complete panoramas.")] public Sprite landscape, sky;
        [Tooltip("Repeating far, middle, and ground scenery strips.")] public Sprite farHills, midCanopy, groundEdge;
        [Tooltip("Solid obstacle and non-colliding section landmark.")] public Sprite island, distantPlanter;
        [Tooltip("Airborne enemy, attacking and resting turret, and boss sprites.")] public Sprite flyer, turret, turretRest, boss;
        [Tooltip("Optional ordered scenery panels indexed by section ID.")] public GardenPanorama[] panoramas;
    }
}
