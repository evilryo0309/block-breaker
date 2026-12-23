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
        private Vector2Int screen;
        private Vector2 mouse;
        private bool mouseLeads, probed;

        private View View
        {
            get
            {
                var field = stage.Session.Round.Field;
                return View.Fit(screen.x, screen.y, field.Width, field.Height);
            }
        }

        private void Awake()
        {
            screen = new Vector2Int(Screen.width, Screen.height);
            mouse = Input.mousePosition;
            var calm = WebPage.ReducedMotion;
            var words = WebPage.Query("lang") == "en" ? Words.En : Words.Zh;
            var seed = (uint)DateTime.Now.Ticks;
            var session = new Session(Levels.All, Field.Fit(screen.x, screen.y), seed, PlayerPrefs.GetInt(BestKey), calm);
            stage = new Stage(session, words, calm) { Touch = WebPage.FingerFirst, Muted = PlayerPrefs.GetInt(MutedKey) == 1 };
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
            var controls = ReadControls(out var press);
            stage.Advance(Time.unscaledDeltaTime, controls, press);
            if (press) speaker.PlayMusic(Sounds.Music, MusicVolume);
            PlaySounds();
            if (probed) WebPage.ShareState(Probe.Describe(stage));
        }

        private void OnPostRender() => painter.Paint(View, () => look.Draw(painter, stage));

        private void FollowScreen()
        {
            var now = new Vector2Int(Screen.width, Screen.height);
            if (now == screen) return;
            screen = now;
            stage.Session.Resize(Field.Fit(now.x, now.y));
        }

        private Controls ReadControls(out bool press)
        {
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            var pointer = Pointer.Read();
            var forButton = pointer.Began && OnButton(pointer.BeganAt);
            if (forButton) ToggleSound();
            if (pointer.Began) stage.Touch = pointer.Touch;
            press = pointer.Began && !forButton || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);

            var steer = Steer();
            FollowMouse(pointer, steer);
            var led = pointer.Touch ? pointer.Held && !OnButton(pointer.At) : mouseLeads;
            View.ToField(pointer.At.x, pointer.At.y, out var x, out _);
            return led ? new Controls(target: x) : new Controls(steer);
        }

        private bool OnButton(Vector2 at)
        {
            View.ToField(at.x, at.y, out var x, out var y);
            return MuteButton.Holds(View, x, y);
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
                if (happening.What != What.LevelCleared && happening.What != What.LevelLost) continue;
                PlayerPrefs.SetInt(BestKey, stage.Session.Score.Best);
                PlayerPrefs.Save();
            }
        }
    }
}
