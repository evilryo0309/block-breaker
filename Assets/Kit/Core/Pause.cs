using System;
using System.Collections.Generic;

namespace Kit
{
    public enum PauseStep
    {
        /// <summary>The game runs.</summary>
        Off,
        Menu,
        /// <summary>The phone was turned during a level, which cannot go on in the new shape.</summary>
        Turned,
        /// <summary>A phone is held sideways in a game that needs more height. Only turning it back ends this.</summary>
        Upright,
    }

    public enum PauseChoice { GoOn, StartAgain, Title }

    /// <summary>Whether the game waits, why, and what the player can choose. It knows nothing about the game behind it.</summary>
    public sealed class Pause
    {
        private static readonly IReadOnlyDictionary<PauseStep, IReadOnlyList<PauseChoice>> Offered = new Dictionary<PauseStep, IReadOnlyList<PauseChoice>>
        {
            [PauseStep.Off] = Array.Empty<PauseChoice>(),
            [PauseStep.Menu] = new[] { PauseChoice.GoOn, PauseChoice.StartAgain, PauseChoice.Title },
            [PauseStep.Turned] = new[] { PauseChoice.StartAgain },
            [PauseStep.Upright] = Array.Empty<PauseChoice>(),
        };

        private int picked;

        public PauseStep Step { get; private set; }
        public bool IsOn => Step != PauseStep.Off;
        public IReadOnlyList<PauseChoice> Choices => Offered[Step];

        /// <summary>The choice that the arrow keys are on, or null when there are none.</summary>
        public PauseChoice? Picked => Choices.Count > 0 ? Choices[picked] : (PauseChoice?)null;

        public void Open()
        {
            if (!IsOn) Enter(PauseStep.Menu);
        }

        /// <param name="away">True while the screen has another shape than the level, false once it fits again.</param>
        public void Turn(bool away)
        {
            if (away) Enter(PauseStep.Turned);
            else if (Step == PauseStep.Turned) Enter(PauseStep.Menu);
        }

        /// <summary>For a game that cannot be played on a phone held sideways. It holds every screen, the title too.</summary>
        /// <param name="inLevel">True when the player needs a moment before the level goes on.</param>
        public void KeepUpright(bool sideways, bool inLevel)
        {
            if (sideways) Enter(PauseStep.Upright);
            else if (Step == PauseStep.Upright) Enter(inLevel ? PauseStep.Menu : PauseStep.Off);
        }

        /// <summary>Goes up or down the choices, and round at the ends.</summary>
        public void Move(int way)
        {
            if (Choices.Count > 0) picked = (picked + way + Choices.Count) % Choices.Count;
        }

        /// <summary>Ends the pause. False when the choice is not on the screen.</summary>
        public bool Take(PauseChoice choice)
        {
            foreach (var offered in Choices)
            {
                if (offered != choice) continue;
                Enter(PauseStep.Off);
                return true;
            }
            return false;
        }

        private void Enter(PauseStep step)
        {
            Step = step;
            picked = 0;
        }
    }
}
