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
        [Tooltip("Six columns per action. The final row contains the independent firing arm.")]
        public Texture2D[] cels;
        [Tooltip("Three primary shots and three ground attacks in heroine order, then six fan colors.")]
        public Texture2D attacks;
    }

    /// <summary>Owns the sliced sprites for one heroine. The menu and flight use the same chest pivot.</summary>
    internal sealed class FlightCels : System.IDisposable
    {
        private const int Frames = 6;
        private readonly Sprite[,] poses = new Sprite[7, Frames];
        internal readonly Sprite Bolt, Bomb;
        private readonly Sprite[] fan;
        internal readonly Heroine Heroine;

        /// <summary>Reads the seven authored rows from top to bottom, with two texture pixels per playfield pixel.</summary>
        internal FlightCels(ShortGardenArt art, Heroine heroine)
        {
            Heroine = heroine;
            var sheet = art.cels[(int)heroine];
            for (int row = 0; row < 7; row++)
            {
                for (int frame = 0; frame < Frames; frame++)
                {
                    var cell = new Rect(frame * 384, (6 - row) * 224, 384, 224);
                    var sprite = Sprite.Create(sheet, cell, new Vector2(118f / 192, .5f), 200, 0, SpriteMeshType.FullRect);
                    sprite.name = $"{heroine}-{row}-{frame}";
                    poses[row, frame] = sprite;
                }
            }
            Bolt = Attack(art.attacks, (int)heroine);
            Bomb = Attack(art.attacks, (int)heroine + 3);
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
        private static Sprite Attack(Texture2D sheet, int column) =>
            Sprite.Create(sheet, new Rect(column * 64, 0, 64, 64), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);

        /// <summary>Times cruise and directional follow-through to each pilot's pace. A hit always lasts 18 ticks.</summary>
        internal Sprite Body(int row, int age)
        {
            int beat = Heroine == Heroine.SpaceRacer ? 4 : Heroine == Heroine.DiscoQueen ? 6 : 5;
            if (row == 0) return poses[row, age / beat % Frames];
            if (row == 5) return poses[row, Mathf.Min(age / 3, Frames - 1)];
            int frame = age / (beat - 2);
            return poses[row, frame < Frames ? frame : 5 - (age / beat % 2)];
        }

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
        }
    }
}
