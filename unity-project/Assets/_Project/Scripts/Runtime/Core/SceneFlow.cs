using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Undertow.Logic;

namespace Undertow
{
    /// <summary>
    /// Scene changes with a fade and a loading card. Scenes are near-empty shells: the world is
    /// built here after the scene loads, from the act data, so every scene works even if opened alone.
    /// </summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        GameState _pendingState;
        int _pendingSlot = -1;
        bool _busy;
        bool _firstScene = true;
        bool _prologueNext;     // set by NewGame: the prologue "Signal" plays before Act I's intro
        static readonly string[] TipKeys = { "tip.1", "tip.2", "tip.3", "tip.4", "tip.5", "tip.6", "tip.7", "tip.8", "tip.9", "tip.10", "tip.11", "tip.12" };

        public bool Busy => _busy;

        public void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!_firstScene) return;     // later loads are driven by the coroutine below
            _firstScene = false;
            StartCoroutine(FirstScene(scene.name));
        }

        IEnumerator FirstScene(string sceneName)
        {
            yield return null;
            var act = ContentDb.ActForScene(sceneName);
            if (act != null)
            {
                // Started directly in an act scene (editor): play that chapter without touching the save slots.
                _pendingState = ContentDb.ChapterStartState(act.Id);
                _pendingSlot = -1;
                Game.Saves.ActiveSlot = -1;
                TryBuild(sceneName);
                yield return Game.UI.Fade(0f, 1.2f);
                yield break;
            }
            if (sceneName == ContentDb.EndingsScene)
            {
                var s = ContentDb.ChapterStartState(4);
                s.Answered = 1;
                s.Altar = AltarChoice.Echo;
                s.Ending = EndingId.Surface;
                _pendingState = s;
                TryBuild(sceneName);
                yield return Game.UI.Fade(0f, 1.2f);
                yield break;
            }
            // Main menu (or an unknown scene): boot sequence, then the menu
            if (!TryBuild(ContentDb.MenuScene))
            {
                Game.UI.SetFade(0f);
                yield break;
            }
            // Guarded like a chapter build: whatever the opening throws, the player still reaches the menu
            // (unguarded, an exception left the fade at black with nothing on screen).
            yield return Guarded(BootSequence.Run(), BootFailed);
        }

        static readonly string[] BootLeftovers = { "Notice", "Letter", "StudioSplash", "Abyss", "TitleReveal" };

        /// <summary>The opening threw: log it, take down what it left on screen and open the main menu.</summary>
        static void BootFailed(System.Exception e)
        {
            Debug.LogException(e);
            // BootSequence.Done has a private setter, and the menu scene (MenuBackdrop.Create) only opens the main
            // menu by itself once it is true: without this, coming back from a chapter would show an empty menu scene.
            try
            {
                var done = typeof(BootSequence).GetProperty("Done", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var set = done != null ? done.GetSetMethod(true) : null;
                if (set != null) set.Invoke(null, new object[] { true });
            }
            catch (System.Exception e3)
            {
                Debug.LogException(e3);
            }
            try
            {
                var ui = Game.UI;
                foreach (string n in BootLeftovers)
                {
                    var t = ui.OverlayLayer != null ? ui.OverlayLayer.Find(n) : null;
                    if (t != null) Destroy(t.gameObject);
                }
                var curtain = ui.ScreenLayer != null ? ui.ScreenLayer.Find("BootCurtain") : null;
                if (curtain != null) Destroy(curtain.gameObject);
            }
            catch (System.Exception e2)
            {
                Debug.LogException(e2);
            }
            Time.timeScale = 1f;
            // each step on its own: a menu that fails to open must still not leave the fade at black
            try { Game.UI.Replace(new MainMenu()); }
            catch (System.Exception e4) { Debug.LogException(e4); }
            try { if (Game.Audio != null && !Game.Audio.MusicPlaying) Game.Audio.PlayMusic("mus_menu", 3f, 0.8f); }
            catch (System.Exception e5) { Debug.LogException(e5); }
            try { Game.UI.SetFade(0f); }
            catch (System.Exception e6) { Debug.LogException(e6); }
        }

        /// <summary>
        /// Builds the scene's world. If that throws, the player gets a readable screen with a way out
        /// instead of a black picture: the reason is shown, logged, and kept for the F3 overlay.
        /// </summary>
        bool TryBuild(string sceneName)
        {
            try
            {
                BuildForScene(sceneName);
                return true;
            }
            catch (System.Exception e)
            {
                BuildFailed(e, sceneName);
                return false;
            }
        }

        void BuildFailed(System.Exception e, string sceneName)
        {
            Debug.LogException(e);
            var half = Game.Act;
            Game.Act = null;
            if (half != null) Destroy(half.gameObject);
            _pendingState = null;
            Time.timeScale = 1f;
            Game.UI.InGame = false;
            Game.UI.Cinematic = false;
            Game.UI.PopAll();
            Game.UI.HideLoading();
            Game.UI.Push(new ErrorScreen(e, sceneName != ContentDb.MenuScene));
        }

        /// <summary>
        /// Runs a step list one MoveNext per frame and catches whatever any step throws (also in nested lists),
        /// so a failed chapter build ends on the error screen and never on a loading card that stays for ever.
        /// </summary>
        static IEnumerator Guarded(IEnumerator root, System.Action<System.Exception> failed)
        {
            var stack = new System.Collections.Generic.Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                bool moved;
                object current = null;
                try
                {
                    moved = top.MoveNext();
                    if (moved) current = top.Current;
                }
                catch (System.Exception e)
                {
                    failed(e);
                    yield break;
                }
                if (!moved) { stack.Pop(); continue; }
                if (current is IEnumerator nested) { stack.Push(nested); continue; }
                yield return current;
            }
        }

        /// <summary>
        /// A chapter, assembled over several frames behind the loading card: materials and textures, the world,
        /// its meshes, the short sounds, the fonts, and a few frames that look around once so the graphics card
        /// has compiled and uploaded everything before the player sees the first picture.
        /// </summary>
        IEnumerator BuildActSteps(ActDef act)
        {
            var ui = Game.UI;
            ui.SetLoadingProgress(0.03f);
            yield return null;
            var mats = MatLib.PreloadSteps(3);
            while (mats.MoveNext())
            {
                ui.SetLoadingProgress(0.03f + 0.27f * MatLib.PreloadProgress);
                yield return null;
            }
            var state = _pendingState ?? ContentDb.ChapterStartState(act.Id);
            _pendingState = null;
            ui.InGame = true;
            var rt = ActRuntime.Create(act, state, true);
            ui.SetLoadingProgress(0.42f);
            yield return null;
            yield return rt.FinishBuild(p => ui.SetLoadingProgress(0.42f + 0.28f * p));
            var sounds = Game.Audio.PreloadSteps();
            while (sounds.MoveNext())
            {
                ui.SetLoadingProgress(0.7f + 0.16f * Game.Audio.PreloadProgress);
                yield return null;
            }
            Game.Loc.PrewarmFonts();
            ui.SetLoadingProgress(0.88f);
            yield return null;
            // look around once behind the card (the card is drawn on top of the world)
            if (rt.Player != null)
            {
                float yaw = rt.Player.Yaw;
                const int looks = 8;
                for (int i = 0; i < looks; i++)
                {
                    rt.Player.Teleport(rt.Player.Feet, yaw + i * (360f / looks), i % 2 == 0 ? -12f : 14f);
                    ui.SetLoadingProgress(0.88f + 0.11f * (i + 1) / looks);
                    yield return null;
                }
                rt.Player.Teleport(rt.Player.Feet, yaw, 0f);
                yield return null;
            }
            ui.SetLoadingProgress(1f);
        }

        void BuildForScene(string sceneName)
        {
            var act = ContentDb.ActForScene(sceneName);
            if (act != null)
            {
                var state = _pendingState ?? ContentDb.ChapterStartState(act.Id);
                _pendingState = null;
                Game.UI.InGame = true;
                ActRuntime.Create(act, state);
                return;
            }
            Game.UI.InGame = false;
            Game.Act = null;
            if (sceneName == ContentDb.EndingsScene)
            {
                var state = _pendingState ?? ContentDb.ChapterStartState(4);
                _pendingState = null;
                EndingsDirector.Create(state);
                return;
            }
            MenuBackdrop.Create();
        }

        // ------------------------------------------------------------------ public flow
        public bool WriteSlot(int slot, GameState state)
        {
            if (slot < 0 || Game.Saves.Save(slot, state)) return true;
            Game.UI.Toasts.Show(Game.Loc["ui.save_failed"], Game.Loc["ui.save_retry"]);
            return false;
        }

        public void NewGame(int slot)
        {
            if (_busy) return;   // a scene change is already running: a second press must not rewrite a slot or the active slot
            var s = new GameState();
            s.BeginAct(1);
            s.Set("intro_pending");
            if (!WriteSlot(slot, s)) return;
            Game.Saves.ActiveSlot = slot;
            _prologueNext = true;
            Go(ContentDb.Act(1).SceneName, s, slot, 1, true);
        }

        public void LoadSlot(int slot)
        {
            if (_busy) return;   // a scene change is already running: a second press must not rewrite a slot or the active slot
            if (!Game.Saves.Load(slot, out var s))
            {
                Game.UI.Toasts.Show(Game.Loc["ui.load"], Game.Loc["ui.load_failed"]);
                return;
            }
            Game.Saves.ActiveSlot = slot;
            if (s.Act >= 5 || s.Ending != EndingId.None) Go(ContentDb.EndingsScene, s, slot);
            else if (s.Act >= 1 && s.Act <= 3 && s.Has(ContentDb.Act(s.Act).EndFlag))
                ActFinished(s);
            else
            {
                int act = Mathf.Clamp(s.Act, 1, 4);
                bool pending = s.Has("intro_pending");
                _prologueNext = pending && act == 1 && !s.Has(Prologue.SeenFlag);
                Go(ContentDb.Act(act).SceneName, s, slot, pending ? act : 0, _prologueNext);
            }
        }

        public void Continue()
        {
            int slot = Game.Saves.MostRecentSlot();
            if (slot >= 0) LoadSlot(slot);
        }

        public void StartChapter(int act, int slot)
        {
            if (_busy) return;   // a scene change is already running: a second press must not rewrite a slot or the active slot
            var s = Game.Saves.ChapterSnapshot(act) ?? ContentDb.ChapterStartState(act);
            s.BeginAct(act);
            s.Checkpoint = "start";
            s.Clear("intro_pending");
            if (!WriteSlot(slot, s)) return;
            Game.Saves.ActiveSlot = slot;
            Go(ContentDb.Act(act).SceneName, s, slot);
        }

        /// <summary>Called by an act when its end flag is reached.</summary>
        public void ActFinished(GameState s)
        {
            // a scene change (checkpoint reload, quit to menu) is already taking this act away: it wins, and the slot must
            // not be advanced to the next chapter behind its back
            if (_busy || s == null) return;
            if (s.Act >= 4)
            {
                s.Act = 5;
                s.Checkpoint = "ending";
                if (Game.Saves.ActiveSlot >= 0) WriteSlot(Game.Saves.ActiveSlot, s);
                Go(ContentDb.EndingsScene, s, Game.Saves.ActiveSlot);
                return;
            }
            int next = s.Act + 1;
            s.BeginAct(next);
            s.Checkpoint = "start";
            s.LanternLit = true;
            // the chapter's title card plays the first time this save reaches the act (never on a load)
            bool firstVisit = !s.Has(IntroFlag(next));
            if (firstVisit) s.Set("intro_pending");
            if (s.Oil < Balance.StartOil * 0.5f) s.Oil = Balance.StartOil * 0.5f; // never start a chapter in the dark
            Game.Saves.SaveChapterSnapshot(next, s);
            Game.Achievements.MarkActReached(next);
            if (Game.Saves.ActiveSlot >= 0) WriteSlot(Game.Saves.ActiveSlot, s);
            Go(ContentDb.Act(next).SceneName, s, Game.Saves.ActiveSlot, firstVisit ? next : 0, false);
        }

        public void ToMenu()
        {
            Go(ContentDb.MenuScene, null, -1);
        }

        public void ReloadCheckpoint()
        {
            if (_busy || Game.Act == null) return;
            int slot = Game.Saves.ActiveSlot;
            var act = Game.Act.Act;
            // The in-memory checkpoint can be newer than disk after a failed write.
            // Never reload the preceding act or detach the active slot on recovery.
            var checkpoint = Game.Act.CheckpointState;
            if (checkpoint != null && checkpoint.Act == act.Id)
            {
                Go(act.SceneName, checkpoint.Clone(), slot);
                return;
            }
            if (slot >= 0 && Game.Saves.Load(slot, out var saved) && saved.Act == act.Id)
            {
                Go(act.SceneName, saved, slot);
                return;
            }
            Game.UI.Toasts.Show(Game.Loc["ui.load"], Game.Loc["ui.load_failed"]);
        }

        public void Go(string scene, GameState state, int slot) => Go(scene, state, slot, 0, false);

        /// <summary>Save flag: the intro of this act has been shown in this save.</summary>
        static string IntroFlag(int act) => "intro_seen." + act;

        /// <summary>
        /// <paramref name="introAct"/> &gt; 0 plays that act's intro (<see cref="ChapterIntro"/>) after the loading card and
        /// before the act begins; <paramref name="fullIntro"/> adds the narration (new game). Only NewGame and ActFinished ask for one.
        /// </summary>
        void Go(string scene, GameState state, int slot, int introAct, bool fullIntro)
        {
            if (_busy) return;
            StartCoroutine(Guarded(GoCo(scene, state, slot, introAct, fullIntro), e => GoFailed(e, scene)));
        }

        /// <summary>
        /// Something in a scene change threw outside the guarded build (the act's Begin, an intro's clean-up, a UI call):
        /// without this the fade stayed black and _busy stayed set, so no button could start another scene.
        /// </summary>
        void GoFailed(System.Exception e, string scene)
        {
            _busy = false;
            try { ChapterIntro.Abort(); Prologue.Abort(); }
            catch (System.Exception e2) { Debug.LogException(e2); }
            try { BuildFailed(e, scene); }
            catch (System.Exception e3) { Debug.LogException(e); Debug.LogException(e3); }
            try { Game.UI.SetFade(0f); }
            catch (System.Exception e4) { Debug.LogException(e4); }
        }

        IEnumerator GoCo(string scene, GameState state, int slot, int introAct, bool fullIntro)
        {
            _busy = true;
            bool prologue = _prologueNext;
            _prologueNext = false;
            Game.UI.Cinematic = false;
            // whatever music belongs to the place we are leaving (the menu theme, the choir) fades with the picture
            Game.Audio.StopMusic(0.8f);
            yield return Game.UI.Fade(1f, 0.9f);
            Game.UI.PopAll();
            var act = ContentDb.ActForScene(scene);
            bool intro = act != null && introAct == act.Id;
            // with an intro to follow, the loading card keeps the chapter's name for the title card
            string title = act != null && !intro ? Game.Loc[act.NameKey] : "";
            string line = act != null && !intro ? Game.Loc[act.LineKey] : "";
            string tip = act != null ? Game.Loc[TipKeys[Random.Range(0, TipKeys.Length)]] : "";
            if (act != null) Game.UI.ShowLoading(title, line, tip);
            Game.Audio.StopAllWorld();
            Game.UI.Subtitles.Clear();
            Game.Act = null;
            Game.UI.InGame = false;
            Time.timeScale = 1f;
            _pendingState = state;
            _pendingSlot = slot;
            var op = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            while (op != null && !op.isDone) yield return null;
            yield return null;
            // the chapter we left is gone: free its models and their textures before the next one is read, so only one
            // chapter's worth is ever in memory (on a small graphics card the rest spilled into system memory and the
            // third chapter took minutes to open)
            ModelLib.UnloadAll();
            var unload = Resources.UnloadUnusedAssets();
            while (unload != null && !unload.isDone) yield return null;
            System.GC.Collect();
            yield return null;
            if (act == null)
            {
                if (!TryBuild(scene))
                {
                    // the error screen is up: free the flow first (its buttons start a new scene change), then show it
                    _busy = false;
                    yield return Game.UI.Fade(0f, 0.4f);
                    yield break;
                }
            }
            else
            {
                float shown = Time.realtimeSinceStartup;
                System.Exception error = null;
                yield return Guarded(BuildActSteps(act), e => error = e);
                if (error != null)
                {
                    BuildFailed(error, scene);
                    _busy = false;
                    yield return Game.UI.Fade(0f, 0.4f);
                    yield break;
                }
                // the card stays long enough to be read even when the chapter was ready at once
                float left = 2.2f - (Time.realtimeSinceStartup - shown);
                if (left > 0f) yield return new WaitForSecondsRealtime(left);
                if (intro && Game.Act != null)
                {
                    // the act is built but not begun: nothing of it runs yet. Cinematic keeps gameplay input off and the
                    // pause menu shut while the intro plays on black (it draws above the fade, which stays closed).
                    Game.UI.Cinematic = true;
                    Game.UI.HideLoading();
                    if (prologue && fullIntro && introAct == 1)
                    {
                        // 2026, the diver's helmet camera, then back to 1997 for the narration and the title card
                        yield return Guarded(Prologue.Play(), e => Debug.LogException(e));
                        Prologue.Abort();
                        Game.Achievements?.Unlock("prologue");
                    }
                    yield return Guarded(ChapterIntro.Play(introAct, fullIntro), e => Debug.LogException(e));
                    ChapterIntro.Abort();
                    state.Set(IntroFlag(introAct));
                    if (prologue) state.Set(Prologue.SeenFlag);
                    state.Clear("intro_pending");
                    Game.Act.CheckpointState = state.Clone();
                    WriteSlot(slot, state);
                    Game.UI.Cinematic = false;
                    Game.UI.RefreshMode();
                }
                else Game.UI.HideLoading();
                if (Game.Act != null) Game.Act.Begin();
            }
            yield return Game.UI.Fade(0f, 1.4f);
            _busy = false;
        }
    }
}
