using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows.Media;
namespace LandingPage.Settings
{
    public enum BackgroundFit { Fill, Fit, Stretch, OriginalSize }
    public enum BackgroundFade { None, Top, Bottom, Left, Right }
    public enum BackgroundPlaylistOrder { InOrder, Shuffle }
    public enum BackgroundWhileGameRuns { KeepPlaying, Pause, Mute, LowerVolume }
    public enum BackgroundMotion { None, SlowZoom, SlowPan, PanAndZoom }
    public sealed class BackgroundAppearanceSettings : ObservableObjectExt
    {
        private BackgroundFit fit;
        public BackgroundFit Fit { get => fit; set => SetValue(ref fit,Enum.IsDefined(typeof(BackgroundFit),value) ? value : BackgroundFit.Fill); }
        private double positionX = .5,positionY = .5,zoom = 1,imageOpacity = 1,tintOpacity = .25,fadeOpacity = .7,vignette;
        private static double Number(double value,double fallback,double min,double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min,Math.Min(max,value));
        public double PositionX { get => positionX; set => SetValue(ref positionX,Number(value,.5,0,1)); }
        public double PositionY { get => positionY; set => SetValue(ref positionY,Number(value,.5,0,1)); }
        public double Zoom { get => zoom; set => SetValue(ref zoom,Number(value,1,1,4)); }
        public double ImageOpacity { get => imageOpacity; set => SetValue(ref imageOpacity,Number(value,1,0,1)); }
        public double TintOpacity { get => tintOpacity; set => SetValue(ref tintOpacity,Number(value,.25,0,1)); }
        public double FadeOpacity { get => fadeOpacity; set => SetValue(ref fadeOpacity,Number(value,.7,0,1)); }
        public double Vignette { get => vignette; set => SetValue(ref vignette,Number(value,0,0,1)); }
        private bool excludeSidebar;
        public bool ExcludeSidebar { get => excludeSidebar; set => SetValue(ref excludeSidebar,value,nameof(ExcludeSidebar),nameof(ExcludeTopBar)); }
        // Step 25.6: the top bar on its own. Before, "keep out of the sidebar" also kept the background out of the top bar, so
        // settings saved without this option follow it.
        private bool? excludeTopBar;
        public bool ExcludeTopBar { get => excludeTopBar ?? excludeSidebar; set => SetValue(ref excludeTopBar,(bool?)value,nameof(ExcludeTopBar)); }
        private bool showSidebarLine,showTopBarLine;
        // Step 25.7: per edge one choice: the theme's line, StartPage's own line, or no line. Turning one on turns the other off.
        public bool ShowSidebarLine { get => showSidebarLine; set { SetValue(ref showSidebarLine,value); if(value && hideSidebarSeparator) HideSidebarSeparator = false; } }
        public bool ShowTopBarLine { get => showTopBarLine; set { SetValue(ref showTopBarLine,value); if(value && hideTopBarSeparator) HideTopBarSeparator = false; } }
        private double sidebarLineThickness = 1,topBarLineThickness = 1,lineOpacity = 1;
        public double SidebarLineThickness { get => sidebarLineThickness; set => SetValue(ref sidebarLineThickness,Number(value,1,.5,12)); }
        public double TopBarLineThickness { get => topBarLineThickness; set => SetValue(ref topBarLineThickness,Number(value,1,.5,12)); }
        public double LineOpacity { get => lineOpacity; set => SetValue(ref lineOpacity,Number(value,1,0,1)); }
        // Step 25.7: hide the theme's own sidebar / top bar separator (owner report: a line stays between the sidebar or top
        // bar and the content when the background covers them). Off for existing settings.
        private bool hideSidebarSeparator,hideTopBarSeparator;
        public bool HideSidebarSeparator { get => hideSidebarSeparator; set { var lineWasOn = value && showSidebarLine; SetValue(ref hideSidebarSeparator,value); if(lineWasOn) { ShowSidebarLine = false; sidebarLineBeforeHide = true; } else if(!value && sidebarLineBeforeHide) { sidebarLineBeforeHide = false; ShowSidebarLine = true; } } }
        public bool HideTopBarSeparator { get => hideTopBarSeparator; set { var lineWasOn = value && showTopBarLine; SetValue(ref hideTopBarSeparator,value); if(lineWasOn) { ShowTopBarLine = false; topBarLineBeforeHide = true; } else if(!value && topBarLineBeforeHide) { topBarLineBeforeHide = false; ShowTopBarLine = true; } } }
        // Owner report: turning Hide off again brings back StartPage's own line that Hide had turned off (kept with the
        // background, so it also works after closing the settings).
        private bool sidebarLineBeforeHide,topBarLineBeforeHide;
        public bool SidebarLineBeforeHide { get => sidebarLineBeforeHide; set => sidebarLineBeforeHide = value; }
        public bool TopBarLineBeforeHide { get => topBarLineBeforeHide; set => topBarLineBeforeHide = value; }
        // True when the global background view has work to do for the Playnite window (lines drawn or theme lines hidden).
        [Newtonsoft.Json.JsonIgnore] public bool AffectsPlayniteWindow => ShowSidebarLine || ShowTopBarLine || HideSidebarSeparator || HideTopBarSeparator;
        private string sidebarLineColor = "#808080",topBarLineColor = "#808080";
        public string SidebarLineColor { get => sidebarLineColor; set => SetValue(ref sidebarLineColor,Color(value)); }
        public string TopBarLineColor { get => topBarLineColor; set => SetValue(ref topBarLineColor,Color(value)); }
        private bool flipHorizontal,flipVertical,useBaseColor,tintEnabled;
        public bool FlipHorizontal { get => flipHorizontal; set => SetValue(ref flipHorizontal,value); }
        public bool FlipVertical { get => flipVertical; set => SetValue(ref flipVertical,value); }
        public bool UseBaseColor { get => useBaseColor; set => SetValue(ref useBaseColor,value); }
        public bool TintEnabled { get => tintEnabled; set => SetValue(ref tintEnabled,value); }
        private BackgroundFade fade;
        public BackgroundFade Fade { get => fade; set => SetValue(ref fade,Enum.IsDefined(typeof(BackgroundFade),value) ? value : BackgroundFade.None); }
        private static string Color(string value) { if(!(ColorConverter.ConvertFromString(value ?? "") is System.Windows.Media.Color)) throw new ArgumentException("Enter a valid color."); return value; }
        private string baseColor = "#202020",tintColor = "#000000",fadeColor = "#000000",vignetteColor = "#000000";
        public string BaseColor { get => baseColor; set => SetValue(ref baseColor,Color(value)); }
        public string TintColor { get => tintColor; set => SetValue(ref tintColor,Color(value)); }
        public string FadeColor { get => fadeColor; set => SetValue(ref fadeColor,Color(value)); }
        public string VignetteColor { get => vignetteColor; set => SetValue(ref vignetteColor,Color(value)); }
        private bool playMedia = true,loopMedia = true,pauseMediaWhenInactive = true,videoMuted = true;
        public bool PlayMedia { get => playMedia; set => SetValue(ref playMedia,value); }
        public bool LoopMedia { get => loopMedia; set => SetValue(ref loopMedia,value); }
        public bool PauseMediaWhenInactive { get => pauseMediaWhenInactive; set => SetValue(ref pauseMediaWhenInactive,value); }
        public bool VideoMuted { get => videoMuted; set => SetValue(ref videoMuted,value); }
        private double videoVolume = .5,playbackSpeed = 1;
        public double VideoVolume { get => videoVolume; set => SetValue(ref videoVolume,Number(value,.5,0,1)); }
        public double PlaybackSpeed { get => playbackSpeed; set => SetValue(ref playbackSpeed,Number(value,1,.25,2)); }
        private int gifFrameRate = 24,gifMaxDimension = 1920;
        public int GifFrameRate { get => gifFrameRate; set => SetValue(ref gifFrameRate,Math.Max(1,Math.Min(60,value))); }
        public int GifMaxDimension { get => gifMaxDimension; set => SetValue(ref gifMaxDimension,Math.Max(0,Math.Min(3840,value))); }
        public void RestartMedia() => NotifyPropertyChanged("RestartMedia",null,null);
        // Step 25.7: play GIFs and videos forwards, then backwards (boomerang). With looping on it goes back and forth;
        // otherwise it plays forwards and backwards once and stops on the first frame.
        private bool boomerang;
        public bool Boomerang { get => boomerang; set => SetValue(ref boomerang,value); }
        // Step 25.7: background playlist. Files and folders (each folder adds its supported files), shown in order or
        // shuffled, each for PlaylistSeconds; GIFs and videos can play to their end first. Saved with the background.
        private bool usePlaylist;
        public bool UsePlaylist { get => usePlaylist; set => SetValue(ref usePlaylist,value); }
        private ObservableCollection<string> playlist;
        public ObservableCollection<string> Playlist { get => playlist ?? AttachPlaylist(new ObservableCollection<string>()); set { AttachPlaylist(value ?? new ObservableCollection<string>()); NotifyPropertyChanged(nameof(Playlist),null,playlist); } }
        private ObservableCollection<string> AttachPlaylist(ObservableCollection<string> value) { if(playlist != null) playlist.CollectionChanged -= PlaylistChanged; playlist = value; playlist.CollectionChanged += PlaylistChanged; return playlist; }
        private void PlaylistChanged(object sender,NotifyCollectionChangedEventArgs e) => NotifyPropertyChanged(nameof(Playlist),null,playlist);
        private BackgroundPlaylistOrder playlistOrder;
        public BackgroundPlaylistOrder PlaylistOrder { get => playlistOrder; set => SetValue(ref playlistOrder,Enum.IsDefined(typeof(BackgroundPlaylistOrder),value) ? value : BackgroundPlaylistOrder.InOrder); }
        private int playlistSeconds = 30;
        public int PlaylistSeconds { get => playlistSeconds; set => SetValue(ref playlistSeconds,Math.Max(3,Math.Min(3600,value))); }
        private bool playlistWaitsForMedia = true;
        public bool PlaylistWaitsForMedia { get => playlistWaitsForMedia; set => SetValue(ref playlistWaitsForMedia,value); }
        // Step 25.7: backgrounds by time of day / weekday. The first matching rule replaces the chosen file, folder or playlist.
        private bool useSchedule;
        public bool UseSchedule { get => useSchedule; set => SetValue(ref useSchedule,value); }
        private ObservableCollection<BackgroundScheduleRule> schedule;
        public ObservableCollection<BackgroundScheduleRule> Schedule { get => schedule ?? AttachSchedule(new ObservableCollection<BackgroundScheduleRule>()); set { AttachSchedule(value ?? new ObservableCollection<BackgroundScheduleRule>()); NotifyPropertyChanged(nameof(Schedule),null,schedule); } }
        private ObservableCollection<BackgroundScheduleRule> AttachSchedule(ObservableCollection<BackgroundScheduleRule> value)
        {
            if(schedule != null) { schedule.CollectionChanged -= ScheduleChanged; foreach(var rule in schedule) if(rule != null) rule.PropertyChanged -= RuleChanged; }
            schedule = value; schedule.CollectionChanged += ScheduleChanged; foreach(var rule in schedule) if(rule != null) rule.PropertyChanged += RuleChanged;
            return schedule;
        }
        private void ScheduleChanged(object sender,NotifyCollectionChangedEventArgs e)
        {
            if(e.OldItems != null) foreach(BackgroundScheduleRule rule in e.OldItems) if(rule != null) rule.PropertyChanged -= RuleChanged;
            if(e.NewItems != null) foreach(BackgroundScheduleRule rule in e.NewItems) if(rule != null) rule.PropertyChanged += RuleChanged;
            NotifyPropertyChanged(nameof(Schedule),null,schedule);
        }
        private void RuleChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e) => NotifyPropertyChanged(nameof(Schedule),null,schedule);
        // Step 25.7: what background GIFs and videos do while a game runs (keep playing as before, pause, mute, lower the volume).
        private BackgroundWhileGameRuns whileGameRuns;
        public BackgroundWhileGameRuns WhileGameRuns { get => whileGameRuns; set => SetValue(ref whileGameRuns,Enum.IsDefined(typeof(BackgroundWhileGameRuns),value) ? value : BackgroundWhileGameRuns.KeepPlaying); }
        private double gameVolume = .15;
        public double GameVolume { get => gameVolume; set => SetValue(ref gameVolume,Number(value,.15,0,1)); }
        // Step 25.7: slow pan/zoom (Ken Burns) and mouse parallax of the whole background image layer.
        private BackgroundMotion motion;
        public BackgroundMotion Motion { get => motion; set => SetValue(ref motion,Enum.IsDefined(typeof(BackgroundMotion),value) ? value : BackgroundMotion.None); }
        private int motionSeconds = 40;
        public int MotionSeconds { get => motionSeconds; set => SetValue(ref motionSeconds,Math.Max(5,Math.Min(600,value))); }
        private double motionStrength = .12,parallaxStrength = .03;
        public double MotionStrength { get => motionStrength; set => SetValue(ref motionStrength,Number(value,.12,.02,.5)); }
        private bool parallax;
        public bool Parallax { get => parallax; set => SetValue(ref parallax,value); }
        public double ParallaxStrength { get => parallaxStrength; set => SetValue(ref parallaxStrength,Number(value,.03,.005,.1)); }
        // Source options (playlist, schedule) that "Reset look and playback" keeps.
        internal static readonly string[] SourceProperties = { nameof(UsePlaylist),nameof(Playlist),nameof(PlaylistOrder),nameof(PlaylistSeconds),nameof(PlaylistWaitsForMedia),nameof(UseSchedule),nameof(Schedule) };
        public BackgroundAppearanceSettings Copy() => new BackgroundAppearanceSettings { Boomerang = Boomerang,UsePlaylist = UsePlaylist,Playlist = new ObservableCollection<string>(Playlist),PlaylistOrder = PlaylistOrder,PlaylistSeconds = PlaylistSeconds,
            PlaylistWaitsForMedia = PlaylistWaitsForMedia,UseSchedule = UseSchedule,Schedule = new ObservableCollection<BackgroundScheduleRule>(Schedule.Where(rule => rule != null).Select(rule => rule.Copy())),WhileGameRuns = WhileGameRuns,GameVolume = GameVolume,
            Motion = Motion,MotionSeconds = MotionSeconds,MotionStrength = MotionStrength,Parallax = Parallax,ParallaxStrength = ParallaxStrength,HideSidebarSeparator = HideSidebarSeparator,HideTopBarSeparator = HideTopBarSeparator,SidebarLineBeforeHide = SidebarLineBeforeHide,TopBarLineBeforeHide = TopBarLineBeforeHide,Fit = Fit,PositionX = PositionX,PositionY = PositionY,Zoom = Zoom,ImageOpacity = ImageOpacity,
            ShowSidebarLine = ShowSidebarLine,ShowTopBarLine = ShowTopBarLine,SidebarLineThickness = SidebarLineThickness,TopBarLineThickness = TopBarLineThickness,LineOpacity = LineOpacity,SidebarLineColor = SidebarLineColor,TopBarLineColor = TopBarLineColor,
            ExcludeSidebar = ExcludeSidebar,excludeTopBar = excludeTopBar,TintOpacity = TintOpacity,FadeOpacity = FadeOpacity,Vignette = Vignette,FlipHorizontal = FlipHorizontal,FlipVertical = FlipVertical,UseBaseColor = UseBaseColor,TintEnabled = TintEnabled,
            PlayMedia = PlayMedia,LoopMedia = LoopMedia,PauseMediaWhenInactive = PauseMediaWhenInactive,VideoMuted = VideoMuted,VideoVolume = VideoVolume,PlaybackSpeed = PlaybackSpeed,GifFrameRate = GifFrameRate,GifMaxDimension = GifMaxDimension,
            Fade = Fade,BaseColor = BaseColor,TintColor = TintColor,FadeColor = FadeColor,VignetteColor = VignetteColor };
    }
}
