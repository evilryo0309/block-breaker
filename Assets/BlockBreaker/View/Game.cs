using System;
using Kit;
using UnityEngine;

namespace BlockBreaker
{
    /// <summary>Connects the page, the fingers and the speaker to the rules, and the rules to a look.</summary>
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public sealed class Game : MonoBehaviour
    {
        private const string BestKey = "best", MutedKey = "muted";
        private const float MusicVolume = 0.4f;

        [SerializeField] private Look look;
        [SerializeField] private Shader paint;

        private Stage stage;
        private Painter painter;
        private Speaker speaker;
        private readonly PauseControls pauseControls = new PauseControls();
        /// <summary>Width and height in screen pixels, and how many of them are one pixel of the page.</summary>
        private Vector3 screen;
        private Vector2 mouse;
        private bool mouseLeads, probed;

        private static Vector3 ScreenNow => new Vector3(Screen.width, Screen.height, WebPage.PixelRatio);
        private Field FieldNow => Field.Fit(screen.x / screen.z, screen.y / screen.z);

        private View View
        {
            get
            {
                var field = stage.Session.Round.Field;
                return View.Fit(screen.x, screen.y, field.Width, field.Height, screen.z);
            }
        }

        private void Awake()
        {
            screen = ScreenNow;
            mouse = Input.mousePosition;
            var calm = WebPage.ReducedMotion;
            var words = WebPage.Query("lang") == "en" ? Words.En : Words.Zh;
            var seed = (uint)DateTime.Now.Ticks;
            var session = new Session(Levels.All, FieldNow, seed, PlayerPrefs.GetInt(BestKey), calm);
            stage = new Stage(session, words, calm) { Touch = WebPage.FingerFirst, Muted = PlayerPrefs.GetInt(MutedKey) == 1 };
            FitScreen();
            painter = new Painter(paint);
            speaker = new Speaker(gameObject) { Muted = stage.Muted };
            foreach (var sound in Sounds.All) speaker.Prepare(sound);
            speaker.Prepare(Sounds.Music, loop: true);
            probed = WebPage.Query("probe") != null;
            WebPage.SleepWhenHidden();
        }

        private void OnDestroy() => painter.Dispose();

        private void Update()
        {
            FollowScreen();
            if (WebPage.WasLeft() || PauseControls.Asked && !Pause.IsOn) stage.Session.Halt();
            else if (Pause.IsOn) ReadPause();
            else Play();
            speaker.Paused = Pause.IsOn;
            if (probed) WebPage.ShareState(Probe.Describe(stage, View));
        }

        private Pause Pause => stage.Session.Pause;

        private void ReadPause()
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            var pointer = Pointer.Read();
            if (pointer.Began && ButtonAt(pointer.BeganAt) == CornerButton.Sound) ToggleSound();
            var choice = pauseControls.Read(Pause, PauseScreen.Lay(Pause, stage.Words.Pause, View), View);
            stage.PauseDown = pauseControls.Down;
            if (choice == null) return;
            stage.Advance(Time.unscaledDeltaTime, default, press: false, choice);
            SaveBest();
            PlaySounds();
        }

        private void Play()
        {
            var controls = ReadControls(out var press);
            stage.Advance(Time.unscaledDeltaTime, controls, press);
            if (press) speaker.PlayMusic(Sounds.Music, MusicVolume);
            PlaySounds();
        }

        private void OnPostRender() => painter.Paint(View, () => look.Draw(painter, stage));

        private void FollowScreen()
        {
            var now = ScreenNow;
            if (now == screen) return;
            screen = now;
            FitScreen();
        }

        private void FitScreen() => stage.Session.Resize(FieldNow, Field.TooLow(screen.x / screen.z, screen.y / screen.z));

        private Controls ReadControls(out bool press)
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            var pointer = Pointer.Read();
            var button = pointer.Began ? ButtonAt(pointer.BeganAt) : null;
            if (button == CornerButton.Sound) ToggleSound();
            if (button == CornerButton.Pause) stage.Session.Halt();
            if (pointer.Began) stage.Touch = pointer.Touch;
            press = pointer.Began && button == null || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);

            var steer = Steer();
            FollowMouse(pointer, steer);
            var led = pointer.Touch ? pointer.Held && ButtonAt(pointer.At) == null : mouseLeads;
            View.ToField(pointer.At.x, pointer.At.y, out var x, out _);
            return led ? new Controls(target: x) : new Controls(steer);
        }

        private CornerButton? ButtonAt(Vector2 at)
        {
            View.ToField(at.x, at.y, out var x, out var y);
            return Corner.At(View, x, y, stage.Session.CanPause);
        }

        // The paddle follows the mouse without a press. An arrow key takes over until the mouse moves again.
        private void FollowMouse(in Pointer pointer, float steer)
        {
            if (pointer.Touch) return;
            if (pointer.At != mouse) mouseLeads = true;
            if (steer != 0f || stage.Touch) mouseLeads = false;
            mouse = pointer.At;
        }

        private static float Steer()
        {
            var left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            var right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            return (right ? 1f : 0f) - (left ? 1f : 0f);
        }

        private void ToggleSound()
        {
            stage.Muted = speaker.Muted = !speaker.Muted;
            PlayerPrefs.SetInt(MutedKey, stage.Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void PlaySounds()
        {
            // The game that plays itself behind the title is silent.
            if (stage.Session.Flow.Step == FlowStep.Title) return;
            foreach (var happening in stage.Session.Happenings)
            {
                speaker.Play(Sounds.For(happening));
                if (happening.What == What.LevelCleared || happening.What == What.LevelLost) SaveBest();
            }
        }

        private void SaveBest()
        {
            PlayerPrefs.SetInt(BestKey, stage.Session.Score.Best);
            PlayerPrefs.Save();
        }
    }
}
