using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Media;

namespace LandingPage.Settings
{
    // Step 25.6: Notes / checklist widget. Items are edited directly on the dashboard and saved with the page layout.
    public enum NotesMode { Checklist, Notes }
    public enum NotesDoneHandling { KeepInPlace, MoveToBottom, Hide }
    public sealed class NoteItem : ObservableObjectExt
    {
        private Guid id = Guid.NewGuid();
        public Guid Id { get => id; set => SetValue(ref id, value); }
        private string text = string.Empty;
        public string Text { get => text; set => SetValue(ref text, value ?? string.Empty); }
        private bool done;
        public bool Done { get => done; set => SetValue(ref done, value); }
        private DateTime created = DateTime.Now;
        public DateTime Created { get => created; set => SetValue(ref created, value); }
    }

    public sealed class NotesWidgetSettings : ObservableObjectExt
    {
        private NotesMode mode;
        public NotesMode Mode { get => mode; set => SetValue(ref mode, value); }
        private ObservableCollection<NoteItem> items = new ObservableCollection<NoteItem>();
        public ObservableCollection<NoteItem> Items { get => items; set => SetValue(ref items, value ?? new ObservableCollection<NoteItem>()); }
        private string notesText = string.Empty;
        public string NotesText { get => notesText; set => SetValue(ref notesText, value ?? string.Empty); }
        private bool allowEditing = true, showAddBox = true, showDeleteButtons = true, showCounter = true, strikeDone = true;
        // Off = read-only on the dashboard (edit in the widget settings instead).
        public bool AllowEditing { get => allowEditing; set => SetValue(ref allowEditing, value); }
        public bool ShowAddBox { get => showAddBox; set => SetValue(ref showAddBox, value); }
        public bool ShowDeleteButtons { get => showDeleteButtons; set => SetValue(ref showDeleteButtons, value); }
        public bool ShowCounter { get => showCounter; set => SetValue(ref showCounter, value); }
        public bool StrikeDone { get => strikeDone; set => SetValue(ref strikeDone, value); }
        private NotesDoneHandling doneHandling;
        public NotesDoneHandling DoneHandling { get => doneHandling; set => SetValue(ref doneHandling, value); }
        private bool addToTop;
        public bool AddToTop { get => addToTop; set => SetValue(ref addToTop, value); }
        private string placeholder = "Add an item and press Enter";
        public string Placeholder { get => placeholder; set => SetValue(ref placeholder, value ?? string.Empty); }
        private double fontSize = 14, itemSpacing = 4, doneOpacity = .5, padding = 4;
        public double FontSize { get => fontSize; set => SetValue(ref fontSize, Limit(value, 14, 8, 72)); }
        public double ItemSpacing { get => itemSpacing; set => SetValue(ref itemSpacing, Limit(value, 4, 0, 60)); }
        public double DoneOpacity { get => doneOpacity; set => SetValue(ref doneOpacity, Limit(value, .5, .1, 1)); }
        public double Padding { get => padding; set => SetValue(ref padding, Limit(value, 4, 0, 60)); }
        // Step 25.17: only read from older layouts; the font and text color are in Appearance now (ViewProperties.MoveTextLook).
        public bool ShouldSerializeUseCustomColor() => UseCustomColor;
        public bool ShouldSerializeColor() => UseCustomColor;
        public bool ShouldSerializeFontFamily() => FontFamily.Length > 0;
        private bool bold, italic, useCustomColor;
        public bool Bold { get => bold; set => SetValue(ref bold, value); }
        public bool Italic { get => italic; set => SetValue(ref italic, value); }
        public bool UseCustomColor { get => useCustomColor; set => SetValue(ref useCustomColor, value); }
        private string color = "#FFFFFF";
        public string Color { get => color; set { try { ColorConverter.ConvertFromString(value ?? string.Empty); } catch (Exception) { throw new ArgumentException("Enter a valid color."); } SetValue(ref color, value); } }
        private string fontFamily = string.Empty;
        public string FontFamily { get => fontFamily; set => SetValue(ref fontFamily, (value ?? string.Empty).Trim()); }

        public NoteItem Add(string text)
        {
            text = (text ?? string.Empty).Trim(); if (text.Length == 0) return null;
            var item = new NoteItem { Text = text };
            if (AddToTop) Items.Insert(0, item); else Items.Add(item);
            return item;
        }
        public int ClearDone() { var done = Items.Where(item => item.Done).ToList(); foreach (var item in done) Items.Remove(item); return done.Count; }
        public void UncheckAll() { foreach (var item in Items) item.Done = false; }
        private static double Limit(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    }
}
