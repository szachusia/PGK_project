using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace CompressionFactory
{
    public struct UiAction
    {
        public string Label;
        public Action OnClick;
        public string Cls;

        public UiAction(string label, Action onClick, string cls = "key")
        {
            Label = label;
            OnClick = onClick;
            Cls = cls;
        }
    }

    public class ResultInfo
    {
        public int Stars;
        public int Symbols;
        public string Rle;
        public int HuffBits;
        public Dictionary<char, string> Codes;
        public SortedDictionary<char, int> Counts;
    }

    [RequireComponent(typeof(UIDocument))]
    public class FactoryUI : MonoBehaviour
    {
        public static FactoryUI Instance { get; private set; }

        public VisualElement Root { get; private set; }
        public VisualElement WorldLayer { get; private set; }

        public event Action PauseRequested;
        public event Action HelpRequested;

        VisualElement hud, actions, titleScreen, levelsScreen, pauseScreen, failScreen, resultScreen, briefingScreen;
        VisualElement levelGrid, resultStars, resultCodes, resultTiles, resultRleRow, stagesBar;
        VisualElement briefBody, briefExample;
        Label levelNum, levelTitle, objective, toast, banner, starTotal, resultTitle, resultRle;
        Label briefTag, briefTitle, briefControls;
        Button resultNext;
        readonly List<Label> stages = new List<Label>();
        VisualElement[] lives;
        IVisualElementScheduledItem toastHide, bannerHide;

        Action onPlay, onLevelsBack, onReset, onResume, onRestart, onPauseLevels, onFailRetry, onFailLevels;
        Action onResultLevels, onResultRetry, onResultNext, onBriefingClose;
        Action<int> onPickLevel;

        VisualElement[] Screens => new[] { titleScreen, levelsScreen, pauseScreen, failScreen, resultScreen, briefingScreen };

        public bool LevelsVisible => Visible(levelsScreen);
        public bool TitleVisible => Visible(titleScreen);
        public bool BriefingVisible => Visible(briefingScreen);

        void OnEnable()
        {
            Instance = this;
            Root = GetComponent<UIDocument>().rootVisualElement;
            Root.pickingMode = PickingMode.Ignore;

            WorldLayer = Root.Q("world-layer");
            hud = Root.Q("hud");
            actions = Root.Q("actions");
            titleScreen = Root.Q("title-screen");
            levelsScreen = Root.Q("levels-screen");
            pauseScreen = Root.Q("pause-screen");
            failScreen = Root.Q("fail-screen");
            resultScreen = Root.Q("result-screen");
            briefingScreen = Root.Q("briefing-screen");
            levelGrid = Root.Q("level-grid");
            resultStars = Root.Q("result-stars");
            resultCodes = Root.Q("result-codes");
            resultTiles = Root.Q("result-tiles");
            resultRleRow = Root.Q("result-rle-row");
            stagesBar = Root.Q("stages");
            briefBody = Root.Q("brief-body");
            briefExample = Root.Q("brief-example");

            levelNum = Root.Q<Label>("level-num");
            levelTitle = Root.Q<Label>("level-title");
            objective = Root.Q<Label>("objective");
            toast = Root.Q<Label>("toast");
            banner = Root.Q<Label>("banner");
            starTotal = Root.Q<Label>("star-total");
            resultTitle = Root.Q<Label>("result-title");
            resultRle = Root.Q<Label>("result-rle");
            briefTag = Root.Q<Label>("brief-tag");
            briefTitle = Root.Q<Label>("brief-title");
            briefControls = Root.Q<Label>("brief-controls");
            resultNext = Root.Q<Button>("result-next");

            lives = Root.Q("lives").Children().ToArray();

            Bind("pause-button", () => PauseRequested?.Invoke());
            Bind("help-button", () => HelpRequested?.Invoke());
            Bind("brief-ok", CloseBriefing);
            Bind("play-button", () => onPlay?.Invoke());
            Bind("quit-button", Quit);
            Bind("levels-back", () => onLevelsBack?.Invoke());
            Bind("reset-progress", () => onReset?.Invoke());
            Bind("pause-resume", () => onResume?.Invoke());
            Bind("pause-restart", () => onRestart?.Invoke());
            Bind("pause-levels", () => onPauseLevels?.Invoke());
            Bind("fail-retry", () => onFailRetry?.Invoke());
            Bind("fail-levels", () => onFailLevels?.Invoke());
            Bind("result-levels", () => onResultLevels?.Invoke());
            Bind("result-retry", () => onResultRetry?.Invoke());
            Bind("result-next", () => onResultNext?.Invoke());
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        void Bind(string name, Action action)
        {
            var b = Root.Q<Button>(name);
            if (b != null) b.clicked += action;
        }

        // Enter/spacja zatwierdza główny przycisk otwartego okna.
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !(kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) return;
            Action primary = Visible(briefingScreen) ? CloseBriefing
                : Visible(titleScreen) ? onPlay
                : Visible(resultScreen) ? (resultNext.style.display == DisplayStyle.None ? onResultLevels : onResultNext)
                : Visible(failScreen) ? onFailRetry
                : Visible(pauseScreen) ? onResume
                : null;
            primary?.Invoke();
        }

        static bool Visible(VisualElement e) => e != null && !e.ClassListContains("hidden");

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Czy pozycja ekranowa (piksele, początek w lewym dolnym rogu) jest nad elementem UI, który łapie kliknięcia.
        public bool IsPointerOverUI(Vector2 screenPosition)
        {
            var panel = Root?.panel;
            if (panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            var picked = panel.Pick(p);
            for (var e = picked; e != null; e = e.parent)
                if (e == Root) return picked != Root;
            return false;
        }

        void ShowOnly(VisualElement screen, bool keepHud = false)
        {
            foreach (var s in Screens) s.EnableInClassList("hidden", s != screen);
            if (!keepHud) hud.AddToClassList("hidden");
        }

        void Open(VisualElement modal)
        {
            modal.RemoveFromClassList("hidden");
        }

        // ---------- Ekran tytułowy i wybór poziomu ----------

        public void ShowTitle(Action play)
        {
            onPlay = play;
            ShowOnly(titleScreen);
        }

        public void ShowLevels(Action<int> pick, Action back, Action reset)
        {
            onPickLevel = pick;
            onLevelsBack = back;
            onReset = reset;
            ShowOnly(levelsScreen);
            starTotal.text = $"{Progress.TotalStars()}/{LevelCatalog.Levels.Length * 3}";
            levelGrid.Clear();
            int next = Progress.NextRecommended();

            for (int i = 0; i < LevelCatalog.Levels.Length; i++)
            {
                int index = i;
                var def = LevelCatalog.Levels[i];
                var card = new Button(() => onPickLevel?.Invoke(index)) { text = "" };
                card.AddToClassList("level-card");
                if (i == next) card.AddToClassList("level-card--next");

                var top = new VisualElement { pickingMode = PickingMode.Ignore };
                top.AddToClassList("level-card-top");
                top.Add(MakeLabel((i + 1).ToString("00"), "lcd level-num"));
                if (i == next) top.Add(MakeElement("level-next"));
                card.Add(top);
                card.Add(MakeLabel(def.Title, "level-name"));
                card.Add(MakeLabel(def.Topic, "level-topic"));

                var syms = MakeElement("level-syms");
                foreach (char c in def.Sequence.Distinct().OrderBy(c => c))
                {
                    var s = MakeElement("level-sym");
                    var sprite = Kit.Block(c);
                    if (sprite) s.style.backgroundImage = new StyleBackground(sprite);
                    syms.Add(s);
                }
                card.Add(syms);
                card.Add(MakeStars(Progress.GetStars(i)));
                levelGrid.Add(card);
            }
        }

        // ---------- HUD ----------

        public void ShowHud(int levelIndex, LevelDef def, StageKind[] kinds)
        {
            ShowOnly(null);
            hud.RemoveFromClassList("hidden");
            levelNum.text = (levelIndex + 1).ToString("00");
            levelTitle.text = def.Title;
            BuildStages(kinds);
            SetStage(-1);
            SetLives(Progress.MaxLives, false);
            SetObjective("");
            SetActions();
            toast.AddToClassList("toast--hidden");
            banner.AddToClassList("banner--hidden");
        }

        // Etapy pogrupowane wg algorytmu, żeby było widać, której metody dotyczy bieżące stanowisko.
        void BuildStages(StageKind[] kinds)
        {
            stagesBar.Clear();
            stages.Clear();
            VisualElement row = null;
            string group = null;
            foreach (var kind in kinds)
            {
                var lesson = Lesson.For(kind);
                if (lesson.Algorithm != group)
                {
                    group = lesson.Algorithm;
                    var box = MakeElement("stage-group");
                    box.Add(MakeLabel(group, "stage-group-title"));
                    row = MakeElement("stage-group-row");
                    box.Add(row);
                    stagesBar.Add(box);
                }
                else row.Add(MakeElement("stage-link"));
                var chip = MakeLabel(lesson.Name, "stage");
                row.Add(chip);
                stages.Add(chip);
            }
        }

        public void SetStage(int active)
        {
            for (int i = 0; i < stages.Count; i++)
            {
                stages[i].EnableInClassList("stage--active", i == active);
                stages[i].EnableInClassList("stage--done", i < active);
            }
        }

        public void SetLives(int count, bool flash)
        {
            for (int i = 0; i < lives.Length; i++)
            {
                var life = lives[i];
                bool on = i < count;
                if (flash && i == count)
                {
                    life.AddToClassList("life--lost");
                    life.schedule.Execute(() =>
                    {
                        life.RemoveFromClassList("life--lost");
                        life.AddToClassList("life--off");
                    }).StartingIn(450);
                }
                else
                {
                    life.RemoveFromClassList("life--lost");
                    life.EnableInClassList("life--off", !on);
                }
            }
        }

        public void SetObjective(string text)
        {
            objective.text = text;
            objective.EnableInClassList("hidden", string.IsNullOrEmpty(text));
            objective.AddToClassList("lcd");
        }

        public void Toast(string message, bool? ok = null)
        {
            toast.text = message;
            toast.EnableInClassList("toast--ok", ok == true);
            toast.EnableInClassList("toast--error", ok == false);
            toast.RemoveFromClassList("toast--hidden");
            toastHide?.Pause();
            toastHide = toast.schedule.Execute(() => toast.AddToClassList("toast--hidden")).StartingIn(1600);
        }

        public void Banner(string text)
        {
            banner.text = text;
            banner.RemoveFromClassList("banner--hidden");
            bannerHide?.Pause();
            bannerHide = banner.schedule.Execute(() => banner.AddToClassList("banner--hidden")).StartingIn(1100);
        }

        public List<Button> SetActions(params UiAction[] list)
        {
            actions.Clear();
            var buttons = new List<Button>();
            foreach (var a in list)
            {
                var action = a;
                var b = new Button(() => action.OnClick?.Invoke()) { text = action.Label };
                foreach (var c in (action.Cls ?? "key").Split(' ', StringSplitOptions.RemoveEmptyEntries)) b.AddToClassList(c);
                actions.Add(b);
                buttons.Add(b);
            }
            actions.EnableInClassList("hidden", list.Length == 0);
            return buttons;
        }

        // Panel maszyny łączącej: dwa gniazda z wybranymi paczkami, suma i przycisk. Kliknięcie gniazda odznacza paczkę.
        public void SetMergeTray(HuffNode a, HuffNode b, Action merge, Action<HuffNode> remove)
        {
            actions.Clear();
            actions.Add(TraySlot(a, remove));
            actions.Add(MakeLabel("+", "tray-op"));
            actions.Add(TraySlot(b, remove));
            actions.Add(MakeLabel("=", "tray-op"));
            actions.Add(MakeLabel(a != null && b != null ? (a.Weight + b.Weight).ToString() : "", "lcd tray-sum"));
            var go = new Button(merge) { text = "POŁĄCZ" };
            go.AddToClassList("btn");
            go.AddToClassList("btn--primary");
            go.AddToClassList("tray-merge");
            go.SetEnabled(a != null && b != null);
            actions.Add(go);
            actions.RemoveFromClassList("hidden");
        }

        VisualElement TraySlot(HuffNode node, Action<HuffNode> remove)
        {
            var slot = new Button(() => { if (node != null) remove(node); }) { text = "" };
            slot.AddToClassList("tray-slot");
            if (node == null)
            {
                slot.AddToClassList("tray-slot--empty");
                return slot;
            }
            var icon = MakeElement("tray-icon");
            var sprite = node.IsLeaf ? Kit.Block(node.Symbol) : Kit.Img("crate_wood");
            if (sprite) icon.style.backgroundImage = new StyleBackground(sprite);
            slot.Add(icon);
            slot.Add(MakeLabel(node.Weight.ToString(), "tray-weight"));
            return slot;
        }

        // ---------- Instrukcja stanowiska ----------

        public void ShowBriefing(Lesson lesson, Action onClose)
        {
            onBriefingClose = onClose;
            briefTag.text = lesson.Tag;
            briefTitle.text = lesson.Title;
            briefBody.Clear();
            foreach (var line in lesson.Body) briefBody.Add(MakeLabel(line, "brief-line"));
            BuildExample(briefExample, lesson.Example);
            briefControls.text = lesson.Controls;
            Open(briefingScreen);
        }

        public void CloseBriefing()
        {
            if (!Visible(briefingScreen)) return;
            briefingScreen.AddToClassList("hidden");
            var close = onBriefingClose;
            onBriefingClose = null;
            close?.Invoke();
        }

        static void BuildExample(VisualElement row, string example)
        {
            row.Clear();
            foreach (var token in example.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (token == "->") row.Add(MakeElement("ex-arrow"));
                else if (token == "+" || token == "=") row.Add(MakeLabel(token, "ex-op"));
                else if (token.Length > 2 && token[1] == ':') row.Add(CodeChip(token[0], token.Substring(2), null));
                else if (token.All(c => c >= 'A' && c <= 'F'))
                {
                    var blocks = MakeElement("ex-blocks");
                    foreach (char c in token) blocks.Add(BlockIcon(c, "ex-block"));
                    row.Add(blocks);
                }
                else row.Add(MakeLabel(token, "lcd ex-lcd"));
            }
        }

        static VisualElement BlockIcon(char symbol, string cls)
        {
            var e = MakeElement(cls);
            var sprite = Kit.Block(symbol);
            if (sprite) e.style.backgroundImage = new StyleBackground(sprite);
            return e;
        }

        static VisualElement CodeChip(char symbol, string value, string note)
        {
            var chip = MakeElement("code-chip");
            chip.Add(BlockIcon(symbol, "code-sym"));
            chip.Add(MakeLabel(value, "lcd code-bits"));
            if (note != null) chip.Add(MakeLabel(note, "code-note"));
            return chip;
        }

        // ---------- Okna: pauza, porażka, wynik ----------

        public void ShowPause(Action resume, Action restart, Action levels)
        {
            onResume = resume;
            onRestart = restart;
            onPauseLevels = levels;
            Open(pauseScreen);
        }

        public void HidePause() => pauseScreen.AddToClassList("hidden");

        public void ShowFail(Action retry, Action levels)
        {
            onFailRetry = retry;
            onFailLevels = levels;
            SetActions();
            SetObjective("");
            Open(failScreen);
        }

        public void ShowResult(ResultInfo info, bool hasNext, Action levels, Action retry, Action next)
        {
            onResultLevels = levels;
            onResultRetry = retry;
            onResultNext = next;
            SetActions();
            SetObjective("");

            resultTitle.text = info.Stars == 3 ? "PERFEKCYJNA ZMIANA" : "ZMIANA ZALICZONA";
            resultStars.Clear();
            for (int i = 0; i < 3; i++)
            {
                var star = MakeElement("star");
                if (i == 1) star.AddToClassList("star--middle");
                star.AddToClassList("star--hidden");
                if (i < info.Stars) star.AddToClassList("star--on");
                resultStars.Add(star);
                star.schedule.Execute(() => star.RemoveFromClassList("star--hidden")).StartingIn(350 + i * 280);
            }

            int original = info.Symbols * 8;
            resultTiles.Clear();
            resultTiles.Add(Tile("ORYGINAŁ", original, $"{info.Symbols} {Plural(info.Symbols, "klocek", "klocki", "klocków")} x 8 bitów", null));
            resultTiles.Add(MakeElement("tile-arrow"));
            if (info.Rle != null)
            {
                int n = info.Rle.Length;
                resultTiles.Add(Tile("RLE", n * 8, $"{n} {Plural(n, "znak", "znaki", "znaków")} x 8 bitów", Saving(n * 8, original)));
            }
            if (info.Codes != null)
                resultTiles.Add(Tile("HUFFMAN", info.HuffBits, "długość kodu x wystąpienia", Saving(info.HuffBits, original)));

            resultCodes.Clear();
            resultCodes.EnableInClassList("hidden", info.Codes == null);
            if (info.Codes != null)
                foreach (var kv in info.Codes.OrderBy(k => k.Value.Length).ThenBy(k => k.Key))
                    resultCodes.Add(CodeChip(kv.Key, kv.Value, info.Counts != null ? $"x{info.Counts[kv.Key]}" : null));

            resultRleRow.EnableInClassList("hidden", info.Rle == null);
            resultRle.text = info.Rle ?? "";

            resultNext.style.display = hasNext ? DisplayStyle.Flex : DisplayStyle.None;
            Open(resultScreen);
        }

        // ---------- Pomocnicze ----------

        public static string BitsWord(int n) => Plural(n, "bit", "bity", "bitów");

        static string Plural(int n, string one, string few, string many)
        {
            if (n == 1) return one;
            int d = n % 10, t = n % 100;
            return d >= 2 && d <= 4 && (t < 12 || t > 14) ? few : many;
        }

        static string Saving(int bits, int original)
        {
            int pct = Mathf.RoundToInt(100f * (1f - (float)bits / original));
            return pct >= 0 ? $"-{pct}%" : $"+{-pct}%";
        }

        static VisualElement Tile(string caption, int bits, string unit, string badge)
        {
            var tile = MakeElement("tile");
            tile.Add(MakeLabel(caption, "tile-caption"));
            tile.Add(MakeLabel(bits.ToString(), badge != null ? "lcd tile-value tile-value--good" : "lcd tile-value"));
            tile.Add(MakeLabel(unit, "tile-unit"));
            if (badge != null) tile.Add(MakeLabel(badge, "tile-badge"));
            return tile;
        }

        static VisualElement MakeElement(string cls)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.AddToClassList(cls);
            return e;
        }

        static Label MakeLabel(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ', StringSplitOptions.RemoveEmptyEntries)) l.AddToClassList(c);
            return l;
        }

        static VisualElement MakeStars(int count)
        {
            var row = MakeElement("stars");
            for (int i = 0; i < 3; i++)
            {
                var s = MakeElement("star");
                if (i < count) s.AddToClassList("star--on");
                row.Add(s);
            }
            return row;
        }
    }

    // Napis UI Toolkit przyklejony do obiektu w świecie (litera na klocku, waga paczki, naklejka na skrzynce).
    public class WorldLabel : MonoBehaviour
    {
        static Camera cam;

        Label label;
        Vector3 offset;
        bool scaleWithObject;

        public Label Element => label;

        public string Text
        {
            get => label != null ? label.text : "";
            set { if (label != null) label.text = value; }
        }

        public static WorldLabel Attach(GameObject go, string text, Vector3 offset, string cssClasses, bool scaleWithObject = false)
        {
            var wl = go.AddComponent<WorldLabel>();
            wl.offset = offset;
            wl.scaleWithObject = scaleWithObject;
            wl.label = new Label(text) { pickingMode = PickingMode.Ignore };
            wl.label.AddToClassList("wl");
            if (!string.IsNullOrEmpty(cssClasses))
                foreach (var c in cssClasses.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    wl.label.AddToClassList(c);
            var layer = FactoryUI.Instance ? FactoryUI.Instance.WorldLayer : null;
            layer?.Add(wl.label);
            wl.label.style.display = go.activeInHierarchy ? DisplayStyle.Flex : DisplayStyle.None;
            wl.UpdatePosition();
            return wl;
        }

        public void SetClass(string cssClass, bool on) => label?.EnableInClassList(cssClass, on);

        void OnEnable()
        {
            if (label != null) label.style.display = DisplayStyle.Flex;
        }

        void OnDisable()
        {
            if (label != null) label.style.display = DisplayStyle.None;
        }

        void OnDestroy()
        {
            label?.RemoveFromHierarchy();
        }

        void LateUpdate() => UpdatePosition();

        void UpdatePosition()
        {
            if (label?.panel == null) return;
            if (!cam) cam = Camera.main;
            if (!cam) return;
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(label.panel, transform.position + offset, cam);
            label.style.left = p.x;
            label.style.top = p.y;
            if (scaleWithObject)
            {
                float s = Mathf.Abs(transform.lossyScale.x);
                label.style.scale = new Scale(new Vector3(s, s, 1f));
            }
        }
    }
}
