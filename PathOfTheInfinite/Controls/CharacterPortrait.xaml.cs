using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using PathOfTheInfiniteCore.Art;

namespace PathOfTheInfinite.Controls;

public partial class CharacterPortrait : UserControl
{
    public static readonly DependencyProperty ArtSetProperty = DependencyProperty.Register(
        nameof(ArtSet), typeof(CharacterArtSet), typeof(CharacterPortrait),
        new PropertyMetadata(null, OnVisualPropertyChanged));

    public static readonly DependencyProperty PoseProperty = DependencyProperty.Register(
        nameof(Pose), typeof(CharacterPose), typeof(CharacterPortrait),
        new PropertyMetadata(CharacterPose.Standing, OnVisualPropertyChanged));

    /// <summary>Which way this instance should actually face, regardless of how the source art was drawn — see CharacterArtSet.DrawnFacingLeft.</summary>
    public static readonly DependencyProperty FacingLeftProperty = DependencyProperty.Register(
        nameof(FacingLeft), typeof(bool), typeof(CharacterPortrait),
        new PropertyMetadata(false, OnVisualPropertyChanged));

    /// <summary>Shows the FaceImagePath instead of a pose (e.g. for a portrait during character creation or a story aside) — when true, Pose is ignored.</summary>
    public static readonly DependencyProperty ShowFaceProperty = DependencyProperty.Register(
        nameof(ShowFace), typeof(bool), typeof(CharacterPortrait),
        new PropertyMetadata(false, OnVisualPropertyChanged));

    public CharacterArtSet? ArtSet { get => (CharacterArtSet?)GetValue(ArtSetProperty); set => SetValue(ArtSetProperty, value); }
    public CharacterPose Pose { get => (CharacterPose)GetValue(PoseProperty); set => SetValue(PoseProperty, value); }
    public bool FacingLeft { get => (bool)GetValue(FacingLeftProperty); set => SetValue(FacingLeftProperty, value); }
    public bool ShowFace { get => (bool)GetValue(ShowFaceProperty); set => SetValue(ShowFaceProperty, value); }

    public CharacterPortrait() => InitializeComponent();

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((CharacterPortrait)d).Refresh();

    private void Refresh()
    {
        if (ArtSet is null) { PartImage.Source = null; return; }

        string path = ShowFace ? ArtSet.FaceImagePath
            : Pose == CharacterPose.Attacking ? ArtSet.AttackingImagePath
            : ArtSet.StandingImagePath;

        PartImage.Source = new BitmapImage(new Uri(path, UriKind.RelativeOrAbsolute));

        bool needsFlip = FacingLeft != ArtSet.DrawnFacingLeft;
        PartFlipTransform.ScaleX = needsFlip ? -1 : 1;
    }
}
