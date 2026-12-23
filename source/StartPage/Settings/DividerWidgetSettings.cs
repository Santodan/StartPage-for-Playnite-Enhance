using System;
using System.Windows.Controls;
using System.Windows.Media;

namespace LandingPage.Settings
{
    public enum DividerMode { Divider, Spacer }
    public enum DividerLineStyle { Solid, Dashed, Dotted, DashDot, DashDotDot, Custom }
    public enum DividerDecoration { Line, DoubleLine, TripleLine, Wave, DoubleWave, Zigzag, Chevrons, Circles, Squares, Diamonds }
    public enum DividerPlacement { Start, Center, End }
    public enum DividerMediaPlacement { Ornament, Behind, Repeat }
    public enum DividerMediaMotion { Still, RunAcross, BackAndForth }
    public sealed class DividerWidgetSettings : ObservableObjectExt
    {
        private DividerMode mode;
        public DividerMode Mode { get => mode; set => SetValue(ref mode,value); }
        private Orientation orientation = Orientation.Horizontal;
        public Orientation Orientation { get => orientation; set => SetValue(ref orientation,value); }
        private DividerDecoration decoration;
        public DividerDecoration Decoration { get => decoration; set => SetValue(ref decoration,value); }
        private double patternSize = 8, patternSpacing = 24, dashLength = 6, dashGap = 4;
        public double PatternSize { get => patternSize; set => SetValue(ref patternSize,Limit(value,8,1,100)); }
        public double PatternSpacing { get => patternSpacing; set => SetValue(ref patternSpacing,Limit(value,24,4,200)); }
        public double DashLength { get => dashLength; set => SetValue(ref dashLength,Limit(value,6,.5,100)); }
        public double DashGap { get => dashGap; set => SetValue(ref dashGap,Limit(value,4,.5,100)); }
        private bool fillShapes, roundCaps;
        public bool FillShapes { get => fillShapes; set => SetValue(ref fillShapes,value); }
        public bool RoundCaps { get => roundCaps; set => SetValue(ref roundCaps,value); }
        private DividerLineStyle lineStyle;
        public DividerLineStyle LineStyle { get => lineStyle; set => SetValue(ref lineStyle,value); }
        private DividerPlacement position = DividerPlacement.Center, lengthAlignment = DividerPlacement.Center;
        public DividerPlacement Position { get => position; set => SetValue(ref position,value); }
        public DividerPlacement LengthAlignment { get => lengthAlignment; set => SetValue(ref lengthAlignment,value); }
        private static double Limit(double value,double fallback,double min,double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min,Math.Min(max,value));
        private double spaceSize = 24, lineThickness = 1, length = 100, inset = 12, lineOpacity = .6;
        public double SpaceSize { get => spaceSize; set => SetValue(ref spaceSize,Limit(value,24,0,1000)); }
        public double LineThickness { get => lineThickness; set => SetValue(ref lineThickness,Limit(value,1,.5,30)); }
        public double Length { get => length; set => SetValue(ref length,Limit(value,100,1,100)); }
        public double Inset { get => inset; set => SetValue(ref inset,Limit(value,12,0,1000)); }
        public double LineOpacity { get => lineOpacity; set => SetValue(ref lineOpacity,Limit(value,.6,0,1)); }
        private bool connectEnds, connectStart = true, connectEnd = true;
        public bool ConnectEnds { get => connectEnds; set => SetValue(ref connectEnds,value); }
        public bool ConnectStart { get => connectStart; set => SetValue(ref connectStart,value); }
        public bool ConnectEnd { get => connectEnd; set => SetValue(ref connectEnd,value); }
        private double connectionRange = 100;
        public double ConnectionRange { get => connectionRange; set => SetValue(ref connectionRange,Limit(value,100,0,1000)); }
        public void CopyAppearanceFrom(DividerWidgetSettings target)
        {
            if(target == null || ReferenceEquals(this,target)) return;
            Decoration = target.Decoration; LineStyle = target.LineStyle;
            LineThickness = target.LineThickness; LineOpacity = target.LineOpacity;
            PatternSize = target.PatternSize; PatternSpacing = target.PatternSpacing;
            DashLength = target.DashLength; DashGap = target.DashGap;
            FillShapes = target.FillShapes; RoundCaps = target.RoundCaps;
            CustomColor = target.CustomColor; Color = target.Color;
        }
        private bool customColor;
        public bool CustomColor { get => customColor; set => SetValue(ref customColor,value); }
        private string color = "#FFFFFF";
        public string Color {
            get => color;
            set { if(!(ColorConverter.ConvertFromString(value ?? "") is System.Windows.Media.Color)) throw new ArgumentException("Enter a valid color."); SetValue(ref color,value); }
        }
        // Step 25.6: an image, GIF or video on the divider (on the line, behind it / filling a spacer, or repeated along
        // the line) and a text label on the line. Old layouts load without either.
        // A file, or a random file from MediaFolder each time the dashboard loads.
        private IntroMediaSource mediaSource = IntroMediaSource.File;
        public IntroMediaSource MediaSource { get => mediaSource; set => SetValue(ref mediaSource,value,nameof(MediaSource),nameof(HasMedia),nameof(UsesMediaFolder)); }
        private string mediaFolder = "";
        public string MediaFolder { get => mediaFolder; set => SetValue(ref mediaFolder,(value ?? "").Trim(),nameof(MediaFolder),nameof(HasMedia)); }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore]
        public bool UsesMediaFolder => MediaSource == IntroMediaSource.RandomFromFolder;
        private string mediaPath = "";
        public string MediaPath { get => mediaPath; set => SetValue(ref mediaPath,(value ?? "").Trim(),nameof(MediaPath),nameof(HasMedia)); }
        private DividerMediaPlacement mediaPlacement;
        public DividerMediaPlacement MediaPlacement { get => mediaPlacement; set => SetValue(ref mediaPlacement,value); }
        private double mediaSize = 32, ornamentGap = 8, mediaOpacity = 1, mediaSpacing = 16, mediaSpeed = 1, mediaVolume = .5;
        public double MediaSize { get => mediaSize; set => SetValue(ref mediaSize,Limit(value,32,4,1000)); }
        public double OrnamentGap { get => ornamentGap; set => SetValue(ref ornamentGap,Limit(value,8,0,200)); }
        public double MediaOpacity { get => mediaOpacity; set => SetValue(ref mediaOpacity,Limit(value,1,0,1)); }
        public double MediaSpacing { get => mediaSpacing; set => SetValue(ref mediaSpacing,Limit(value,16,0,500)); }
        public double MediaSpeed { get => mediaSpeed; set => SetValue(ref mediaSpeed,Limit(value,1,.25,2)); }
        public double MediaVolume { get => mediaVolume; set => SetValue(ref mediaVolume,Limit(value,.5,0,1)); }
        private System.Windows.Media.Stretch mediaStretch = System.Windows.Media.Stretch.UniformToFill;
        public System.Windows.Media.Stretch MediaStretch { get => mediaStretch; set => SetValue(ref mediaStretch,value); }
        private bool mediaPlay = true, mediaLoop = true, mediaMuted = true, mediaAfterLabel;
        public bool MediaPlay { get => mediaPlay; set => SetValue(ref mediaPlay,value); }
        public bool MediaLoop { get => mediaLoop; set => SetValue(ref mediaLoop,value); }
        public bool MediaMuted { get => mediaMuted; set => SetValue(ref mediaMuted,value); }
        // Step 25.7 (review: the Image widget and backgrounds had these): play backwards at the end, and pause while a game runs.
        private bool mediaBoomerang,mediaPauseDuringGames;
        public bool MediaBoomerang { get => mediaBoomerang; set => SetValue(ref mediaBoomerang,value); }
        public bool MediaPauseDuringGames { get => mediaPauseDuringGames; set => SetValue(ref mediaPauseDuringGames,value); }
        public bool MediaAfterLabel { get => mediaAfterLabel; set => SetValue(ref mediaAfterLabel,value); }
        private DividerPlacement ornamentPosition = DividerPlacement.Center;
        public DividerPlacement OrnamentPosition { get => ornamentPosition; set => SetValue(ref ornamentPosition,value); }
        private bool cutLine = true;
        // Leaves a gap in the line around the image and label.
        public bool CutLine { get => cutLine; set => SetValue(ref cutLine,value); }
        private string labelText = "";
        public string LabelText { get => labelText; set => SetValue(ref labelText,value ?? ""); }
        private double labelSize = 14;
        public double LabelSize { get => labelSize; set => SetValue(ref labelSize,Limit(value,14,6,200)); }
        private bool labelBold, labelItalic, labelCustomColor;
        public bool LabelBold { get => labelBold; set => SetValue(ref labelBold,value); }
        public bool LabelItalic { get => labelItalic; set => SetValue(ref labelItalic,value); }
        public bool LabelCustomColor { get => labelCustomColor; set => SetValue(ref labelCustomColor,value); }
        private string labelColor = "#FFFFFF";
        public string LabelColor {
            get => labelColor;
            set { if(!(ColorConverter.ConvertFromString(value ?? "") is System.Windows.Media.Color)) throw new ArgumentException("Enter a valid color."); SetValue(ref labelColor,value); }
        }
        private LandingPage.Models.TextCase labelCase;
        public LandingPage.Models.TextCase LabelCase { get => labelCase; set => SetValue(ref labelCase,value); }
        // Step 25.17: only read from older layouts; the font is in Appearance now (ViewProperties.MoveTextLook).
        public bool ShouldSerializeLabelFont() => LabelFont.Length > 0;
        private string labelFont = "";
        public string LabelFont { get => labelFont; set => SetValue(ref labelFont,(value ?? "").Trim()); }
        // The image on the line can travel along it: across and start again, or back and forth (turning around), with an
        // optional hop. Old layouts keep a still image.
        private DividerMediaMotion mediaMotion;
        public DividerMediaMotion MediaMotion { get => mediaMotion; set => SetValue(ref mediaMotion,value); }
        private double mediaRunSeconds = 8, mediaHopHeight, mediaHopSeconds = .45;
        public double MediaRunSeconds { get => mediaRunSeconds; set => SetValue(ref mediaRunSeconds,Limit(value,8,1,120)); }
        public double MediaHopHeight { get => mediaHopHeight; set => SetValue(ref mediaHopHeight,Limit(value,0,0,200)); }
        public double MediaHopSeconds { get => mediaHopSeconds; set => SetValue(ref mediaHopSeconds,Limit(value,.45,.15,5)); }
        private bool mediaTurnAround = true, mediaFacesLeft, mediaStandOnLine = true;
        // Back and forth: mirror the image when it turns, so it faces where it goes.
        public bool MediaTurnAround { get => mediaTurnAround; set => SetValue(ref mediaTurnAround,value); }
        // The file shows something facing left (mirrored so it faces the direction of travel).
        public bool MediaFacesLeft { get => mediaFacesLeft; set => SetValue(ref mediaFacesLeft,value); }
        // Bottom of the image on the line (walking on it) instead of centered on it.
        public bool MediaStandOnLine { get => mediaStandOnLine; set => SetValue(ref mediaStandOnLine,value); }
        private bool mediaMotionFollowsWindows;
        // Off by default: movement is chosen on purpose, so it runs even when Windows animation effects are off.
        public bool MediaMotionFollowsWindows { get => mediaMotionFollowsWindows; set => SetValue(ref mediaMotionFollowsWindows,value); }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore]
        public bool HasMedia => UsesMediaFolder ? !string.IsNullOrWhiteSpace(MediaFolder) : !string.IsNullOrWhiteSpace(MediaPath);
    }
}
