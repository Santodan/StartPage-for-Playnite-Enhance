using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace LandingPage.ViewModels
{
    public class ShelvesSettingsViewModel : ObservableObject
    {
        LandingPageSettingsViewModel settings;
        public LandingPageSettings Settings { get => settings.Settings; }

        private ShelvesSettings shelvesSettings;
        public ShelvesSettings ShelvesSettings { get => shelvesSettings; set => SetValue(ref shelvesSettings, value); }

        // Step 25.2: the live shelf widget, so its shelves can be edited from the widget settings window.
        public ShelvesViewModel Widget { get; }
        public ObservableCollection<ShelveViewModel> Shelves => Widget?.ShelveViewModels;
        public bool HasShelves => Widget != null;

        private ShelveViewModel selectedShelf;
        public ShelveViewModel SelectedShelf { get => selectedShelf; set => SetValue(ref selectedShelf, value); }

        public IReadOnlyList<ShelfPreset> ShelfPresets => ShelvesViewModel.ShelfPresets;
        private ShelfPreset newShelfPreset = ShelfPreset.RecentlyPlayed;
        public ShelfPreset NewShelfPreset { get => newShelfPreset; set => SetValue(ref newShelfPreset, value); }
        public ICommand AddShelfCommand { get; }

        public ShelvesSettingsViewModel(LandingPageSettingsViewModel settings, ShelvesSettings shelvesSettings) : this(settings, shelvesSettings, null) { }

        public ShelvesSettingsViewModel(LandingPageSettingsViewModel settings, ShelvesSettings shelvesSettings, ShelvesViewModel widget)
        {
            this.settings = settings;
            ShelvesSettings = shelvesSettings;
            Widget = widget;
            SelectedShelf = Shelves?.FirstOrDefault();
            AddShelfCommand = new RelayCommand(async () =>
            {
                if (Widget == null) return;
                try { SelectedShelf = await Widget.AddShelfAsync(ShelveProperties.CreatePreset(NewShelfPreset), Widget.ShelveViewModels.Count); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to add a shelf from the widget settings."); }
            });
            if (Shelves != null) Shelves.CollectionChanged += (sender, args) =>
            {
                if (SelectedShelf == null || !Shelves.Contains(SelectedShelf)) SelectedShelf = Shelves.FirstOrDefault();
            };
        }
    }
}
