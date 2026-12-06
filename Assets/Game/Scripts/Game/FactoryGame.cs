using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CompressionFactory
{
    // Wspólny stan jednej zmiany (poziomu) przekazywany kolejnym stanowiskom fabryki.
    public class LevelContext
    {
        public int Index;
        public LevelDef Level;
        public Transform Root;
        public FactoryUI Ui;
        public MonoBehaviour Host;
        public int Mistakes;
        public int Lives = Progress.MaxLives;
        public bool Over, Failed;

        public List<Run> Runs;
        public SortedDictionary<char, int> Counts;
        public HuffNode Tree;
        public Dictionary<char, string> Codes;

        public const float SlideDistance = 22f;

        public bool Accepting => !Over && !FactoryGame.Paused;

        public bool KeyDown(Key key)
        {
            var kb = Keyboard.current;
            return Accepting && kb != null && kb[key].wasPressedThisFrame;
        }

        // Cyfra wciśnięta w tej klatce (górny rząd lub klawiatura numeryczna), -1 gdy żadna.
        public int DigitDown()
        {
            var kb = Keyboard.current;
            if (!Accepting || kb == null) return -1;
            for (int d = 0; d <= 9; d++)
                if (kb[Key.Digit0 + d].wasPressedThisFrame || kb[Key.Numpad0 + d].wasPressedThisFrame) return d;
            return -1;
        }

        public Coroutine Run(IEnumerator routine) => Host.StartCoroutine(routine);

        public void Mistake(string message, Transform shake = null)
        {
            if (Over) return;
            Mistakes++;
            Lives--;
            Ui.SetLives(Lives, true);
            Ui.Toast(message, false);
            if (shake) Run(Tween.Shake(shake));
            if (Lives <= 0) Over = Failed = true;
        }

        public Transform NewStageRoot(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Root, false);
            return t;
        }

        // Stanowisko wjeżdża z prawej, jakby hala przesuwała się na kolejny odcinek taśmy.
        public IEnumerator SlideIn(Transform stage)
        {
            stage.position = new Vector3(SlideDistance, 0, 0);
            yield return Tween.Move(stage, Vector3.zero, 0.9f, Tween.OutCubic);
        }

        public IEnumerator EndStage(Transform stage)
        {
            Ui.SetActions();
            Ui.SetObjective("");
            yield return Tween.Wait(0.5f);
            yield return Tween.Move(stage, new Vector3(-SlideDistance, 0, 0), 0.8f, Tween.InOutCubic);
            Object.Destroy(stage.gameObject);
        }
    }

    public class FactoryGame : MonoBehaviour
    {
        public static bool Paused { get; private set; }

        FactoryUI ui;
        Transform levelRoot;
        Showcase showcase;
        LevelContext ctx;
        Lesson lesson;

        void Start()
        {
            ui = FactoryUI.Instance ? FactoryUI.Instance : GetComponent<FactoryUI>();
            Backdrop.Build(transform);
            ui.PauseRequested += TogglePause;
            ui.HelpRequested += ShowHelp;
            ShowTitle();
        }

        void OnDestroy()
        {
            if (ui)
            {
                ui.PauseRequested -= TogglePause;
                ui.HelpRequested -= ShowHelp;
            }
            Time.timeScale = 1f;
            Paused = false;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (ui.BriefingVisible) ui.CloseBriefing();
                else if (ctx != null && !ctx.Over) TogglePause();
                else if (ui.LevelsVisible) ShowTitle();
            }

            if (ctx != null && ctx.Failed)
            {
                var failed = ctx;
                ctx = null;
                StopAllCoroutines();
                StartCoroutine(FailRoutine(failed));
            }
        }

        void ShowTitle()
        {
            StopLevel();
            EnsureShowcase();
            ui.ShowTitle(OpenLevels);
        }

        void OpenLevels()
        {
            StopLevel();
            EnsureShowcase();
            ui.ShowLevels(StartLevel, ShowTitle, () =>
            {
                Progress.ResetAll();
                OpenLevels();
            });
        }

        void EnsureShowcase()
        {
            if (!showcase) showcase = Showcase.Build(transform);
        }

        void StartLevel(int index)
        {
            StopLevel();
            if (showcase) Destroy(showcase.gameObject);
            showcase = null;
            StartCoroutine(PlayLevel(index));
        }

        void StopLevel()
        {
            SetPaused(false);
            StopAllCoroutines();
            ctx = null;
            lesson = null;
            if (levelRoot) Destroy(levelRoot.gameObject);
            levelRoot = null;
        }

        void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        void TogglePause()
        {
            if (ctx == null || ctx.Over || ui.BriefingVisible) return;
            if (Paused)
            {
                ui.HidePause();
                SetPaused(false);
                return;
            }
            SetPaused(true);
            int index = ctx.Index;
            ui.ShowPause(TogglePause, () => StartLevel(index), OpenLevels);
        }

        // Instrukcja bieżącego stanowiska w trakcie gry (gra stoi, dopóki okno jest otwarte).
        void ShowHelp()
        {
            if (ctx == null || ctx.Over || Paused || lesson == null || ui.BriefingVisible) return;
            SetPaused(true);
            ui.ShowBriefing(lesson, () => SetPaused(false));
        }

        static IEnumerator MakeStage(StageKind kind, LevelContext c)
        {
            switch (kind)
            {
                case StageKind.Rle: return new RleStage().Play(c);
                case StageKind.Count: return new SortStage().Play(c);
                case StageKind.Tree: return new MergeStage().Play(c);
                default: return new RouteStage().Play(c);
            }
        }

        IEnumerator PlayLevel(int index)
        {
            var def = LevelCatalog.Levels[index];
            levelRoot = new GameObject($"Level_{index + 1}").transform;
            levelRoot.SetParent(transform, false);

            ctx = new LevelContext { Index = index, Level = def, Root = levelRoot, Ui = ui, Host = this };
            var c = ctx;
            var kinds = def.Stages;
            ui.ShowHud(index, def, kinds);

            for (int i = 0; i < kinds.Length; i++)
            {
                lesson = Lesson.For(kinds[i]);
                ui.SetStage(i);
                if (!Progress.SeenLesson(kinds[i]))
                {
                    bool closed = false;
                    ui.ShowBriefing(lesson, () => closed = true);
                    while (!closed) yield return null;
                    Progress.MarkLesson(kinds[i]);
                }
                else ui.Banner(lesson.Banner);
                yield return MakeStage(kinds[i], c);
            }
            lesson = null;
            ui.SetStage(kinds.Length);
            c.Over = true;

            string seq = def.Sequence;
            int stars = Progress.StarsForMistakes(c.Mistakes);
            Progress.Submit(index, stars);

            var info = new ResultInfo
            {
                Stars = stars,
                Symbols = seq.Length,
                Rle = def.Rle ? Rle.ToText(c.Runs) : null,
                HuffBits = def.Huffman ? Huffman.EncodedBits(seq, c.Codes) : 0,
                Codes = def.Huffman ? c.Codes : null,
                Counts = c.Counts,
            };
            bool hasNext = index + 1 < LevelCatalog.Levels.Length;
            ui.ShowResult(info, hasNext, OpenLevels, () => StartLevel(index), () => StartLevel(index + 1));
        }

        IEnumerator FailRoutine(LevelContext failed)
        {
            ui.SetActions();
            yield return Tween.Wait(0.7f);
            ui.ShowFail(() => StartLevel(failed.Index), OpenLevels);
        }
    }
}
