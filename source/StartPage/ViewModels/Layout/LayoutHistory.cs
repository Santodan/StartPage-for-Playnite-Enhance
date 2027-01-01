using LandingPage.Models;
using LandingPage.Models.Layout;
using Newtonsoft.Json;
using System.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;

namespace LandingPage.ViewModels.Layout
{
    // Undo/redo for one Edit Mode session on one dashboard page (step 25.1).
    // A state is the page's layout tree (panels, sizes, alignment, padding, panel options, which widget sits where) plus
    // every built-in widget's settings, appearance and a shelf widget's shelves. Undo keeps a widget whose recorded data
    // still matches (its control stays in use) and rebuilds a widget whose settings differ from the recorded ones.
    // Extension widgets keep their settings inside their own extension, so only their place and appearance are undone.
    public sealed class LayoutHistory
    {
        internal sealed class State
        {
            public string Key;
            // Panels, sizes, widget identities and panel appearance only: cheap enough to compare every second.
            public string StructureKey;
            public string LayoutJson;
            public Dictionary<Guid, string> Shelves = new Dictionary<Guid, string>();
        }

        private readonly List<State> undo = new List<State>();
        private readonly List<State> redo = new List<State>();
        private State baseline;
        private State initial;
        public const int Limit = 100;

        public GridNodeViewModel Root { get; private set; }
        public bool IsRestoring { get; private set; }
        // While paused (a settings editor is open) automatic checkpoints wait, so the editor's changes become one step.
        public bool Paused { get; set; }
        public bool CanUndo => undo.Count > 0;
        public bool CanRedo => redo.Count > 0;
        public int UndoCount => undo.Count;
        public int RedoCount => redo.Count;
        // True when the layout differs from the state captured when the session started (compares every widget's
        // settings, so it is meant for occasional checks such as a confirmation, not for button states).
        public bool HasChanges => Root != null && initial != null && Capture(Root.GridNode, false).Key != initial.Key;
        public event Action Changed;

        // Settings that only switch an on-dashboard editor on or off, and shelf bookkeeping, are not edits.
        private static readonly HashSet<string> transient = new HashSet<string> { "EditSectionLayout", "EditCharts", "TTL" };

        public void Begin(GridNodeViewModel root)
        {
            Root = root; undo.Clear(); redo.Clear(); Paused = false;
            baseline = initial = root == null ? null : Capture(root.GridNode, true);
            Changed?.Invoke();
        }

        public void End() { Root = null; baseline = initial = null; undo.Clear(); redo.Clear(); Paused = false; Changed?.Invoke(); }

        // Records the current layout as a new undo step when it differs from the last recorded one; otherwise refreshes
        // the stored widget data. Returns true when a step was added.
        public bool Checkpoint() => Checkpoint(false);

        // The periodic check while editing: it only compares the cheap structure key, and does the full capture
        // (every widget's settings serialized) only when the structure changed. Widget settings edits are recorded
        // when their editor closes and before/after each layout command, which use the full Checkpoint.
        public bool CheckpointIfChanged()
        {
            if (Root == null || IsRestoring || Paused || baseline == null) return false;
            if (Mouse.LeftButton == MouseButtonState.Pressed && Mouse.Captured != null) return false;
            var structure = new StringBuilder();
            AppendKey(Root.GridNode, structure, false);
            if (structure.ToString() == baseline.StructureKey) return false;
            return Checkpoint(false);
        }

        internal bool Checkpoint(bool force)
        {
            if (Root == null || IsRestoring || (Paused && !force)) return false;
            if (!force && Mouse.LeftButton == MouseButtonState.Pressed && Mouse.Captured != null) return false;
            var current = Capture(Root.GridNode, true);
            if (baseline != null && current.Key == baseline.Key) { baseline = current; return false; }
            if (baseline != null) { undo.Add(baseline); if (undo.Count > Limit) undo.RemoveAt(0); }
            redo.Clear(); baseline = current;
            Changed?.Invoke();
            return true;
        }

        public bool Undo()
        {
            if (Root == null) return false;
            Checkpoint(true);
            if (undo.Count == 0) return false;
            var target = undo[undo.Count - 1]; undo.RemoveAt(undo.Count - 1);
            redo.Add(baseline);
            Restore(target);
            return true;
        }

        public bool Redo()
        {
            if (Root == null) return false;
            Checkpoint(true);
            if (redo.Count == 0) return false;
            var target = redo[redo.Count - 1]; redo.RemoveAt(redo.Count - 1);
            undo.Add(baseline);
            Restore(target);
            return true;
        }

        // Returns the layout to how it was when the session started. Undo can bring the discarded edits back.
        public bool Discard()
        {
            if (Root == null || initial == null) return false;
            Checkpoint(true);
            if (baseline.Key == initial.Key) return false;
            undo.Add(baseline); redo.Clear();
            Restore(initial);
            return true;
        }

        // A point to come back to with RevertTo (used by a settings editor's Revert button).
        internal State Mark() => Root == null ? null : Capture(Root.GridNode, true);

        // Returns to a marked state as one undo step; false when nothing changed since the mark.
        internal bool RevertTo(State mark)
        {
            if (Root == null || mark == null) return false;
            Checkpoint(true);
            if (baseline.Key == mark.Key) return false;
            undo.Add(baseline); redo.Clear();
            Restore(mark);
            return true;
        }

        private void Restore(State state)
        {
            IsRestoring = true;
            try { Apply(Root, state); }
            finally { IsRestoring = false; }
            baseline = Capture(Root.GridNode, true);
            Changed?.Invoke();
            CommandManager.InvalidateRequerySuggested();
        }

        // Omit transient flags when building the cached JSON contract. This
        // avoids allocating a second object tree for every widget on every edit.
        private sealed class ComparisonResolver : DashboardProfiles.ProfileResolver
        {
            protected override List<MemberInfo> GetSerializableMembers(Type type)
                => base.GetSerializableMembers(type).Where(member => !transient.Contains(member.Name)).ToList();
        }

        private static readonly ComparisonResolver comparisonResolver = new ComparisonResolver();

        internal static string Normalized(object value)
        {
            if (value == null) return string.Empty;
            var options = DashboardProfiles.JsonSettings();
            options.ContractResolver = comparisonResolver;
            return JsonConvert.SerializeObject(value, Formatting.None, options);
        }

        internal static Settings.ShelvesSettings LiveShelves(Guid id)
        {
            var plugin = LandingPageExtension.Instance;
            Settings.ShelvesSettings shelves = null;
            if (plugin?.shelvesViewModels != null && plugin.shelvesViewModels.TryGetValue(id, out var live)) shelves = live.Shelves;
            if (shelves == null) plugin?.Settings?.ShelveInstanceSettings?.TryGetValue(id, out shelves);
            return shelves;
        }

        internal static State Capture(GridNode root, bool full)
        {
            var state = new State();
            var key = new StringBuilder();
            AppendKey(root, key, true);
            state.Key = key.ToString();
            var structure = new StringBuilder();
            AppendKey(root, structure, false);
            state.StructureKey = structure.ToString();
            if (!full) return state;
            state.LayoutJson = JsonConvert.SerializeObject(root, DashboardProfiles.JsonSettings());
            foreach (var view in root.Enumerate().Select(node => node.ViewProperties).Where(view => view?.ViewId == "GameShelves"))
            {
                var shelves = LiveShelves(view.InstanceId);
                if (shelves != null) state.Shelves[view.InstanceId] = JsonConvert.SerializeObject(shelves, DashboardProfiles.JsonSettings());
            }
            return state;
        }

        private static void AppendKey(GridNode node, StringBuilder key, bool settings)
        {
            key.Append('(').Append((int)node.Orientation).Append(';').Append(node.Size.ToString()).Append(';')
               .Append((int)node.HorizontalAlignment).Append(';').Append((int)node.VerticalAlignment).Append(';').Append(node.Padding).Append(';')
               .Append(node.Locked).Append(';').Append(node.MinSize).Append(';').Append(node.MaxSize).Append(';')
               .Append(node.HideBelowWidth).Append(';').Append(node.HideBelowHeight).Append(';').Append(node.Name).Append(';').Append(node.PanelGap).Append(';').Append(node.BackgroundLayer);
            if (node.BackgroundChild != null) key.Append(";l:").Append(node.LayerLook.HistoryKey());
            if (node.ViewProperties is ViewProperties view)
            {
                if (settings)
                {
                    key.Append(";v:").Append(Normalized(view));
                    if (view.ViewId == "GameShelves") key.Append(";s:").Append(Normalized(LiveShelves(view.InstanceId)));
                }
                else
                {
                    var a = view.Appearance;
                    key.Append(";v:").Append(view.PluginId).Append(':').Append(view.ViewId).Append(':').Append(view.InstanceId).Append(':').Append(view.ShowLabel)
                       .Append(':').Append(a.HistoryKey());
                }
            }
            foreach (var child in node.Children) AppendKey(child, key, settings);
            key.Append(')');
        }

        // Rebuilds the live layout from a recorded state. A widget whose recorded data matches keeps its control; one
        // whose settings changed is closed and created again from the recorded settings; widgets the state lacks are
        // removed, and widgets the page lost are created again.
        internal static void Apply(GridNodeViewModel root, State state)
        {
            var plugin = LandingPageExtension.Instance;
            var target = JsonConvert.DeserializeObject<GridNode>(state.LayoutJson, DashboardProfiles.JsonSettings());
            var live = new Dictionary<Guid, ViewProperties>();
            foreach (var view in root.GridNode.Enumerate().Select(node => node.ViewProperties).Where(view => view != null))
                if (!live.ContainsKey(view.InstanceId)) live[view.InstanceId] = view;
            // In an extra page layout: widgets this layout leaves out still live in the page's normal layout.
            var model = plugin?.startPageViewModel;
            var used = new HashSet<Guid>();
            var pending = new List<Tuple<GridNode, ViewProperties>>();
            foreach (var node in target.Enumerate().ToList())
            {
                if (!(node.ViewProperties is ViewProperties stored)) continue;
                state.Shelves.TryGetValue(stored.InstanceId, out var shelvesJson);
                if (!live.TryGetValue(stored.InstanceId, out var existing)) existing = model?.RootNodeViewModel == root ? model.NormalWidget(stored.InstanceId) : null;
                if (existing != null && existing.PluginId == stored.PluginId && used.Add(stored.InstanceId))
                {
                    var builtin = plugin != null && existing.PluginId == plugin.Id;
                    var same = Normalized(existing) == Normalized(stored)
                        && (shelvesJson == null || Normalized(LiveShelves(existing.InstanceId)) == Normalized(JsonConvert.DeserializeObject<Settings.ShelvesSettings>(shelvesJson, DashboardProfiles.JsonSettings())));
                    if (same || !builtin)
                    {
                        // Extension widgets keep their control: only the panel appearance and title toggle are theirs here.
                        if (!same)
                        {
                            JsonConvert.PopulateObject(JsonConvert.SerializeObject(stored.Appearance, DashboardProfiles.JsonSettings()), existing.Appearance, DashboardProfiles.JsonSettings());
                            existing.ShowLabel = stored.ShowLabel;
                        }
                        if (existing.view == null && !live.ContainsKey(existing.InstanceId)) { pending.Add(Tuple.Create(node, existing)); node.ViewProperties = null; }
                        else node.ViewProperties = existing;
                        continue;
                    }
                    existing.view = null;
                    GridNodeViewModel.RemoveWidget(existing);
                }
                if (shelvesJson != null && plugin?.Settings != null)
                {
                    if (plugin.Settings.ShelveInstanceSettings == null) plugin.Settings.ShelveInstanceSettings = new Dictionary<Guid, Settings.ShelvesSettings>();
                    plugin.Settings.ShelveInstanceSettings[stored.InstanceId] = JsonConvert.DeserializeObject<Settings.ShelvesSettings>(shelvesJson, DashboardProfiles.JsonSettings());
                }
                pending.Add(Tuple.Create(node, stored));
                node.ViewProperties = null;
            }
            foreach (var removed in live.Where(pair => !used.Contains(pair.Key)).Select(pair => pair.Value).ToList())
            {
                if (model?.HideInLayout(removed) == true) continue;
                removed.view = null;
                GridNodeViewModel.OnNodeRemoved(new GridNode { ViewProperties = removed });
            }
            root.ReplaceLayout(target);
            foreach (var item in pending) item.Item1.ViewProperties = item.Item2;
            model?.OpenReturningWidgets(root);
        }
    }
}
