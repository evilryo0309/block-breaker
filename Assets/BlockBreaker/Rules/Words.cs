using System.Collections.Generic;
using Kit;

namespace BlockBreaker
{
    /// <summary>Every text on screen. After a change here, run tools/fonts.py so the fonts hold the new characters.</summary>
    public sealed class Words
    {
        public string Subtitle, Start, HowToTouch, HowToKeys, LaunchTouch, LaunchKeys;
        public string Level, Cleared, Lost, Won;
        public string Best, Record, TryAgain, PlayAgain;
        public IReadOnlyList<string> LevelNames;
        public PauseWords Pause;

        /// <summary>True when the words are Chinese and need the Chinese title font.</summary>
        public bool Chinese;

        public const string Name = "BLOCK BREAKER";
        public static readonly IReadOnlyList<string> NameLines = Name.Split(' ');

        public static readonly Words Zh = new Words
        {
            Chinese = true,
            Subtitle = "2018 年的練習作，2026 年重做",
            Start = "按一下開始",
            HowToTouch = "左右拖曳移動 點一下發球",
            HowToKeys = "滑鼠或 ← → 移動 點一下或空白鍵發球",
            LaunchTouch = "點一下發球",
            LaunchKeys = "點一下或按空白鍵發球",
            Level = "第 {0} 關",
            LevelNames = new[] { "雙環", "內環", "轉動的牆", "鐘擺" },
            Cleared = "過關",
            Lost = "遊戲結束",
            Won = "全部打完",
            Best = "最高分",
            Record = "新紀錄",
            TryAgain = "再試一次",
            PlayAgain = "再玩一次",
            Pause = PauseWords.Zh,
        };

        public static readonly Words En = new Words
        {
            Subtitle = "A 2018 practice game, remade in 2026",
            Start = "Press to start",
            HowToTouch = "Drag to move, tap to launch",
            HowToKeys = "Mouse or ← → to move, click or space to launch",
            LaunchTouch = "Tap to launch",
            LaunchKeys = "Click or press space",
            Level = "LEVEL {0}",
            LevelNames = new[] { "Two rings", "The inner ring", "Turning walls", "The pendulum" },
            Cleared = "CLEARED",
            Lost = "GAME OVER",
            Won = "ALL DOWN",
            Best = "Best",
            Record = "New best",
            TryAgain = "Try again",
            PlayAgain = "Play again",
            Pause = PauseWords.En,
        };
    }
}
