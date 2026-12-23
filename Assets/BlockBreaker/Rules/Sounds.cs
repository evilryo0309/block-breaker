using System;
using System.Collections.Generic;
using System.Linq;
using Kit;

namespace BlockBreaker
{
    /// <summary>All sound in the game, written as notes. No sound file is needed.</summary>
    public static class Sounds
    {
        // Two octaves of A minor pentatonic, one note for each brick of a chain.
        private static readonly float[] Scale = { 440f, 523.3f, 587.3f, 659.3f, 784f, 880f, 1046.5f, 1174.7f, 1318.5f, 1568f };

        private static readonly Sound[] Breaks = Scale.Select(Break).ToArray();

        private static readonly IReadOnlyDictionary<What, Sound> Others = new Dictionary<What, Sound>
        {
            [What.Launched] = new Sound(0.2f, new Note(Timbre.Triangle, 0f, 0.18f, 330f, 880f, 0.2f)),
            [What.WallHit] = new Sound(0.07f, new Note(Timbre.Triangle, 0f, 0.06f, 330f, 300f, 0.13f)),
            [What.DialHit] = new Sound(0.3f,
                new Note(Timbre.Sine, 0f, 0.28f, 220f, volume: 0.24f),
                new Note(Timbre.Sine, 0f, 0.14f, 660f, volume: 0.08f)),
            [What.PaddleHit] = new Sound(0.14f,
                new Note(Timbre.Sine, 0f, 0.12f, 190f, 110f, 0.4f),
                new Note(Timbre.Triangle, 0f, 0.1f, 440f, volume: 0.16f)),
            [What.BrickHit] = new Sound(0.12f,
                new Note(Timbre.Noise, 0f, 0.04f, 6000f, volume: 0.2f),
                new Note(Timbre.Triangle, 0f, 0.11f, 392f, 330f, 0.24f)),
            [What.Blocked] = new Sound(0.24f,
                new Note(Timbre.Square, 0f, 0.05f, 1450f, 1200f, 0.1f),
                new Note(Timbre.Sine, 0f, 0.22f, 1870f, volume: 0.12f)),
            [What.BallLost] = new Sound(0.6f,
                new Note(Timbre.Sine, 0f, 0.56f, 300f, 55f, 0.5f),
                new Note(Timbre.Noise, 0f, 0.3f, 900f, 200f, 0.3f)),
            [What.LastBallLost] = new Sound(1f,
                new Note(Timbre.Noise, 0f, 0.8f, 900f, 90f, 0.4f),
                new Note(Timbre.Sine, 0f, 0.95f, 220f, 32f, 0.6f)),
            [What.LevelStarted] = new Sound(0.6f,
                new Note(Timbre.Triangle, 0f, 0.12f, 440f, volume: 0.18f),
                new Note(Timbre.Triangle, 0.12f, 0.12f, 440f, volume: 0.18f),
                new Note(Timbre.Triangle, 0.24f, 0.34f, 659.3f, volume: 0.22f)),
            [What.LevelCleared] = new Sound(1.1f,
                new Note(Timbre.Triangle, 0f, 0.3f, 440f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.1f, 0.3f, 523.3f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.2f, 0.3f, 659.3f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.3f, 0.8f, 880f, volume: 0.26f),
                new Note(Timbre.Sine, 0.3f, 0.8f, 440f, volume: 0.2f)),
            [What.LevelLost] = new Sound(1.4f,
                new Note(Timbre.Triangle, 0.3f, 0.35f, 392f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.5f, 0.35f, 329.6f, volume: 0.2f),
                new Note(Timbre.Triangle, 0.7f, 0.68f, 220f, volume: 0.26f)),
        };

        public static readonly IReadOnlyList<Sound> All = Others.Values.Concat(Breaks).ToArray();

        public static readonly Sound Music = Compose();

        /// <summary>A broken brick sounds higher the more it is worth, so a chain climbs.</summary>
        public static Sound For(in Happening happening) => happening.What == What.BrickDown
            ? Breaks[Math.Clamp(happening.Points / Round.BrickPoints, 1, Breaks.Length) - 1]
            : Others[happening.What];

        private static Sound Break(float pitch) => new Sound(0.45f,
            new Note(Timbre.Sine, 0f, 0.2f, 210f, 60f, 0.42f),
            new Note(Timbre.Noise, 0f, 0.1f, 3600f, 1200f, 0.2f),
            new Note(Timbre.Triangle, 0.02f, 0.4f, pitch, volume: 0.22f),
            new Note(Timbre.Sine, 0.02f, 0.3f, pitch * 2f, volume: 0.07f));

        /// <summary>Ten bars at 120 beats a minute, over the tick of a clock.</summary>
        private static Sound Compose()
        {
            const float beat = 0.5f, sixteenth = beat / 4f;
            const string bassSteps = "x..x..x...x..x..";
            // Dm Bb F C Dm Bb Gm A Dm A, as the bass note and three notes above it.
            var chords = new[]
            {
                new[] { 73.4f, 293.7f, 440f, 587.3f }, new[] { 116.5f, 293.7f, 466.2f, 587.3f },
                new[] { 87.3f, 349.2f, 440f, 523.3f }, new[] { 130.8f, 329.6f, 392f, 523.3f },
                new[] { 73.4f, 349.2f, 440f, 587.3f }, new[] { 116.5f, 349.2f, 466.2f, 587.3f },
                new[] { 98f, 293.7f, 392f, 466.2f }, new[] { 110f, 277.2f, 329.6f, 440f },
                new[] { 73.4f, 293.7f, 349.2f, 440f }, new[] { 110f, 277.2f, 440f, 554.4f },
            };
            var turn = new[] { 1, 3, 2, 3, 1, 2 };
            var notes = new List<Note>();
            for (var bar = 0; bar < chords.Length; bar++)
            for (var step = 0; step < 16; step++)
            {
                var at = (bar * 16 + step) * sixteenth;
                var chord = chords[bar];
                if (bassSteps[step] == 'x') notes.Add(new Note(Timbre.Triangle, at, 0.26f, chord[0], volume: 0.34f));
                if (step % 4 == 0) notes.Add(new Note(Timbre.Sine, at, 0.14f, 120f, 44f, 0.36f));
                if (step % 4 == 2) notes.Add(new Note(Timbre.Noise, at, 0.03f, 6500f, volume: 0.09f));
                if (step % 2 == 0) notes.Add(new Note(Timbre.Sine, at, 0.34f, chord[turn[step / 2 % turn.Length]], volume: 0.13f));
            }
            return new Sound(chords.Length * 4 * beat, notes.ToArray());
        }
    }
}
