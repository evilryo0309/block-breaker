namespace BlockBreaker
{
    /// <summary>Where the player wants the paddle in one moment: a direction from the keys, or a place from a finger or the mouse.</summary>
    public readonly struct Controls
    {
        public readonly float Steer;
        public readonly float? Target;

        public Controls(float steer = 0f, float? target = null)
        {
            Steer = steer;
            Target = target;
        }
    }
}
