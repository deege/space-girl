using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Artwork shared by the record selector, flight and Short Garden.</summary>
    internal sealed class ShortGardenArt : ScriptableObject
    {
        [Tooltip("Sky and two repeating Flower Power strips.")]
        public Sprite night, daisies, waves;
        [Tooltip("Record shop background, spinning disc and gold button.")]
        public Texture2D recordShop, vinyl, playButton;
        [Tooltip("One row of three square sleeve illustrations in heroine order.")]
        public Texture2D sleeves;
        [Tooltip("Stolen Sun prototype atlas. Clear to go straight from the campaign record to flight.")]
        public Texture2D opening;
        [Tooltip("Shot durations in seconds. X theft, Y disco reveal, Z chase and dissolve.")]
        public Vector3 openingSeconds = new(4, 4, 4);
        [Tooltip("Last Dance prototype layers. The finale also uses the orbit and ballroom from Stolen Sun.")]
        public Texture2D ending;
        [Tooltip("Seconds for the sunrise, blackout and credit roll respectively.")]
        public Vector3 endingSeconds = new(5, 5, 12);
        [Tooltip("Optional back sleeve credits in reading order. Leave empty to roll the campaign track list.")]
        public SleeveCredit[] credits;
        [Tooltip("Receiver and alien layers for the campaign loss scorecard.")]
        public Texture2D signalLost;
        [Range(2, 3), Tooltip("Seconds of animation before the campaign loss choices appear.")]
        public float signalSeconds = 2.6f;
        [Tooltip("Six columns. Five rows of continuous flight, one hit reaction and one firing gesture, then optional cape.")]
        public Texture2D[] cels;
        [Tooltip("Additive vertex colors for the pilots' boot trails and stardust.")]
        public Shader flightMagic;
        [Tooltip("From bottom to top, projectiles, signature effects and beam animation.")]
        public Texture2D attacks;
    }

    /// <summary>Owns the sliced sprites for one heroine. The menu and flight use the same chest pivot.</summary>
    internal sealed class FlightCels : System.IDisposable
    {
        private const int Columns = 6, FlightFrames = 30;
        private readonly Sprite[,] poses;
        internal readonly Sprite Bolt, Bomb, Trail, Ground, Shield, Beam, Taper, Ripple;
        private readonly Sprite[] waves = new Sprite[10];
        private readonly Sprite[] fan;
        internal readonly Heroine Heroine;
        internal readonly Shader MagicShader;

        /// <summary>Reads the authored rows from top to bottom, with two texture pixels per playfield pixel.</summary>
        internal FlightCels(ShortGardenArt art, Heroine heroine)
        {
            Heroine = heroine;
            MagicShader = art.flightMagic;
            var sheet = art.cels[(int)heroine];
            poses = new Sprite[heroine == Heroine.DiscoQueen ? 8 : 7, FlightFrames];
            for (int row = 0; row < poses.GetLength(0); row++)
            {
                // Steering banks the same continuous flight cycle. Keep action names for replay diagnostics.
                int count = row < 5 ? FlightFrames : Columns;
                for (int frame = 0; frame < count; frame++)
                {
                    int strip = row < 5 ? frame / Columns : row;
                    var cell = new Rect(frame % Columns * 384, sheet.height - (strip + 1) * 224, 384, 224);
                    var sprite = Sprite.Create(sheet, cell, new Vector2(118f / 192, .5f), 200, 0, SpriteMeshType.FullRect);
                    sprite.name = $"{heroine}-{row}-{frame}";
                    poses[row, frame] = sprite;
                }
            }
            Bolt = Attack(art.attacks, (int)heroine);
            Bomb = Attack(art.attacks, (int)heroine + 3);
            Trail = Attack(art.attacks, (int)heroine, 1);
            Ground = Attack(art.attacks, (int)heroine + 3, 1);
            Shield = Attack(art.attacks, (int)heroine + 6, 1);
            Beam = Attack(art.attacks, (int)heroine + 9, 1);
            for (int i = 0; i < waves.Length; i++) waves[i] = Attack(art.attacks, i, 2);
            Taper = Attack(art.attacks, 10, 2);
            Ripple = Attack(art.attacks, 11, 2);
            if (heroine != Heroine.DiscoQueen) return;
            fan = new Sprite[6];
            for (int i = 0; i < fan.Length; i++) fan[i] = Attack(art.attacks, 6 + i);
        }

        /// <summary>Maps the fan's upper and lower lanes to the six extra rainbow cels.</summary>
        internal Sprite ForwardShot(float verticalSpeed)
        {
            if (fan == null || verticalSpeed == 0) return Bolt;
            int lane = Mathf.RoundToInt(verticalSpeed / 180);
            return fan[lane < 0 ? 3 + lane : 2 + lane];
        }

        /// <summary>Slices a single attack icon from the shared sheet.</summary>
        private static Sprite Attack(Texture2D sheet, int column, int row = 0) =>
            Sprite.Create(sheet, new Rect(column * 64, row * 64, 64, 64), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);

        /// <summary>One repeating wavelength, advanced by the simulation clock.</summary>
        internal Sprite Wave(int tick) => waves[tick % waves.Length];

        /// <summary>Keep the far arm between the mirrored pleats and the stationary shoulder.</summary>
        internal Sprite Cape(int tick) => Heroine == Heroine.DiscoQueen ? poses[7, FlightFrame(tick) / 5] : null;

        /// <summary>Keeps the hair and kick cycle running through changes of direction.</summary>
        internal int FlightFrame(int tick)
        {
            int period = Heroine == Heroine.SpaceRacer ? 44 : Heroine == Heroine.DiscoQueen ? 52 : 60;
            return tick % period * FlightFrames / period;
        }

        /// <summary>Only the six-frame wince restarts on entry. It lasts eighteen ticks.</summary>
        internal Sprite Body(int row, int tick, int sinceHit = 0) =>
            poses[row, row == 5 ? Mathf.Clamp(sinceHit / 3, 0, Columns - 1) : FlightFrame(tick)];

        /// <summary>Returns to the ready pose after the brief flash and recoil.</summary>
        internal Sprite Arm(int age)
        {
            int duration = Heroine == Heroine.DiscoQueen ? 12 : Heroine == Heroine.SpaceRacer ? 15 : 8;
            return poses[6, age >= 0 && age < duration ? 1 + age * 5 / duration : 0];
        }

        /// <summary>Releases only runtime slices. Unity owns the imported textures.</summary>
        public void Dispose()
        {
            foreach (var pose in poses) Object.Destroy(pose);
            if (fan != null)
                foreach (var ray in fan) Object.Destroy(ray);
            Object.Destroy(Bolt);
            Object.Destroy(Bomb);
            Object.Destroy(Trail);
            Object.Destroy(Ground);
            Object.Destroy(Shield);
            Object.Destroy(Beam);
            Object.Destroy(Taper);
            Object.Destroy(Ripple);
            foreach (var wave in waves) Object.Destroy(wave);
        }
    }
}
