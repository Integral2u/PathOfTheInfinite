using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace PathOfTheInfinite.Controls
{
    /// <summary>
    /// A rolling six-sided die with rounded edges and per-face textures.
    ///
    /// Face textures: add six square images named face1.png ... face6.png to
    /// Assets/Dice/ in the project and set their Build Action to "Resource".
    /// Any face whose image is missing falls back to a generated ivory face with pips,
    /// so the control looks fine before (or without) custom art.
    /// </summary>
    public partial class DiceRoller : UserControl
    {
        // ------------------------------------------------------------------
        // Tunables
        // ------------------------------------------------------------------

        /// <summary>Where the face images live (relative to the app's resources). {0} = 1..6.</summary>
        private const string TexturePathFormat = "Assets/Dice/face{0}.png";

        /// <summary>Half the edge length of the die in scene units.</summary>
        private const double DieHalfSize = 0.9;

        /// <summary>Edge rounding, as a fraction of the half-size (0.14 = soft; 0.05 = sharp).</summary>
        private const double CornerRadius = 0.14;

        /// <summary>Mesh segments across each rounded edge (more = smoother, heavier).</summary>
        private const int BevelSegments = 6;

        private const double RollSeconds = 1.6;
        private const double HopHeight = 0.45;

        // ------------------------------------------------------------------
        // Face layout
        //
        // Opposite faces add up to 7 and 1-2-3 run counter-clockwise around
        // their shared corner (a standard right-handed die).
        // Right x Up == Normal for every face, so each texture reads upright
        // and un-mirrored when you look at that face from outside the die.
        // ------------------------------------------------------------------

        private struct FaceDef
        {
            public readonly int Value;
            public readonly Vector3D Normal;
            public readonly Vector3D Right; // direction of increasing texture U
            public readonly Vector3D Up;    // direction of decreasing texture V (top of the image)

            public FaceDef(int value, Vector3D normal, Vector3D right, Vector3D up)
            {
                Value = value;
                Normal = normal;
                Right = right;
                Up = up;
            }
        }

        private static readonly FaceDef[] Faces =
        {
            new FaceDef(1, new Vector3D( 0,  0,  1), new Vector3D( 1, 0,  0), new Vector3D(0, 1,  0)), // front
            new FaceDef(2, new Vector3D( 1,  0,  0), new Vector3D( 0, 0, -1), new Vector3D(0, 1,  0)), // right
            new FaceDef(3, new Vector3D( 0,  1,  0), new Vector3D( 1, 0,  0), new Vector3D(0, 0, -1)), // top
            new FaceDef(4, new Vector3D( 0, -1,  0), new Vector3D( 1, 0,  0), new Vector3D(0, 0,  1)), // bottom
            new FaceDef(5, new Vector3D(-1,  0,  0), new Vector3D( 0, 0,  1), new Vector3D(0, 1,  0)), // left
            new FaceDef(6, new Vector3D( 0,  0, -1), new Vector3D(-1, 0,  0), new Vector3D(0, 1,  0)), // back
        };

        // The rotation that brings each face (index = value - 1) round to face the camera, upright.
        private static readonly Quaternion[] FaceToFront =
        {
            new Quaternion(new Vector3D(0,  1, 0),   0), // 1: already facing the camera
            new Quaternion(new Vector3D(0, -1, 0),  90), // 2: +X face -> front
            new Quaternion(new Vector3D(1,  0, 0),  90), // 3: +Y face -> front
            new Quaternion(new Vector3D(1,  0, 0), -90), // 4: -Y face -> front
            new Quaternion(new Vector3D(0,  1, 0),  90), // 5: -X face -> front
            new Quaternion(new Vector3D(0,  1, 0), 180), // 6: -Z face -> front
        };

        // ------------------------------------------------------------------
        // State
        // ------------------------------------------------------------------

        private readonly Random _random = new Random();

        private Quaternion _fromOrientation;
        private Quaternion _toOrientation;
        private Vector3D _spinAxis = new Vector3D(0, 1, 0);
        private double _spinDegrees;
        private bool _isRolling;

        // Driven by a DoubleAnimation 0 -> 1; every change re-poses the die.
        private static readonly DependencyProperty RollProgressProperty =
            DependencyProperty.Register(
                "RollProgress", typeof(double), typeof(DiceRoller),
                new PropertyMetadata(0.0, OnRollProgressChanged));

        private static void OnRollProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DiceRoller)d).ApplyRoll((double)e.NewValue);
        }

        // ------------------------------------------------------------------
        // Setup
        // ------------------------------------------------------------------

        public DiceRoller()
        {
            InitializeComponent();
            VerifyFaceTable();
            BuildDie();

            _fromOrientation = FaceToFront[0];
            _toOrientation = FaceToFront[0];
            ApplyRoll(0.0);
        }

        /// <summary>Debug-only sanity check: every entry in FaceToFront must put its face's normal on +Z.</summary>
        [Conditional("DEBUG")]
        private static void VerifyFaceTable()
        {
            for (int i = 0; i < Faces.Length; i++)
            {
                Matrix3D m = new RotateTransform3D(new QuaternionRotation3D(FaceToFront[i])).Value;
                Vector3D v = m.Transform(Faces[i].Normal);
                Debug.Assert((v - new Vector3D(0, 0, 1)).Length < 1e-6,
                    "DiceRoller: FaceToFront[" + i + "] does not bring face " + (i + 1) + " to the camera.");
            }
        }

        private void BuildDie()
        {
            for (int i = 0; i < Faces.Length; i++)
            {
                FaceDef face = Faces[i];

                ImageSource image = LoadFaceImage(face.Value) ?? CreateFallbackFace(face.Value);

                ImageBrush brush = new ImageBrush(image);
                brush.Stretch = Stretch.Fill;
                RenderOptions.SetBitmapScalingMode(brush, BitmapScalingMode.HighQuality);
                brush.Freeze();

                // Diffuse = the texture, Specular = a soft glossy-plastic sheen on the rounded edges.
                MaterialGroup material = new MaterialGroup();
                material.Children.Add(new DiffuseMaterial(brush));
                material.Children.Add(new SpecularMaterial(new SolidColorBrush(Color.FromRgb(0x70, 0x70, 0x70)), 48));
                material.Freeze();

                DiceBody.Children.Add(new GeometryModel3D(BuildFaceMesh(face), material));
            }
        }

        // ------------------------------------------------------------------
        // Geometry
        //
        // Each face is a grid projected onto a rounded box: the middle of the face
        // stays perfectly flat and the outer ring curves round the edge. Texture
        // coordinates run across the whole face, so the outer ~7% of every image
        // (CornerRadius / 2) wraps round the rounded edge.
        // ------------------------------------------------------------------

        private static MeshGeometry3D BuildFaceMesh(FaceDef face)
        {
            double limit = 1.0 - CornerRadius;

            // Grid lines: a few across each rounded edge, none across the flat middle.
            double[] grid = new double[2 * (BevelSegments + 1)];
            for (int i = 0; i <= BevelSegments; i++)
            {
                double f = (double)i / BevelSegments;
                grid[i] = -1.0 + CornerRadius * f;
                grid[BevelSegments + 1 + i] = limit + CornerRadius * f;
            }
            int m = grid.Length;

            Point3DCollection positions = new Point3DCollection(m * m);
            Vector3DCollection normals = new Vector3DCollection(m * m);
            PointCollection uvs = new PointCollection(m * m);
            Int32Collection indices = new Int32Collection();

            for (int j = 0; j < m; j++)
            {
                for (int i = 0; i < m; i++)
                {
                    double s = grid[i];
                    double t = grid[j];

                    // Point on the unit cube's face, then pull it onto the rounded box.
                    Vector3D cube = face.Normal + s * face.Right + t * face.Up;
                    Vector3D inner = new Vector3D(Clamp(cube.X, limit), Clamp(cube.Y, limit), Clamp(cube.Z, limit));
                    Vector3D normal = cube - inner;
                    normal.Normalize();
                    Vector3D p = inner + normal * CornerRadius;

                    positions.Add(new Point3D(p.X * DieHalfSize, p.Y * DieHalfSize, p.Z * DieHalfSize));
                    normals.Add(normal);
                    uvs.Add(new Point((s + 1.0) * 0.5, (1.0 - t) * 0.5));
                }
            }

            for (int j = 0; j < m - 1; j++)
            {
                for (int i = 0; i < m - 1; i++)
                {
                    int a = j * m + i;
                    int b = a + 1;
                    int c = a + m + 1;
                    int d = a + m;

                    indices.Add(a); indices.Add(b); indices.Add(c);
                    indices.Add(a); indices.Add(c); indices.Add(d);
                }
            }

            MeshGeometry3D mesh = new MeshGeometry3D();
            mesh.Positions = positions;
            mesh.Normals = normals;
            mesh.TextureCoordinates = uvs;
            mesh.TriangleIndices = indices;
            mesh.Freeze();
            return mesh;
        }

        private static double Clamp(double value, double limit)
        {
            return Math.Max(-limit, Math.Min(limit, value));
        }

        // ------------------------------------------------------------------
        // Textures
        // ------------------------------------------------------------------

        /// <summary>Loads Assets/Dice/faceN.png from the app's resources, or returns null if it isn't there.</summary>
        private static ImageSource LoadFaceImage(int value)
        {
            try
            {
                Uri uri = new Uri("pack://application:,,,/" + string.Format(TexturePathFormat, value), UriKind.Absolute);

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = uri;
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch (Exception)
            {
                // Missing resource (or running in the designer): use the generated face instead.
                return null;
            }
        }

        /// <summary>An ivory face with shaded pips, rendered once to a bitmap so it behaves exactly like a loaded PNG.</summary>
        private static ImageSource CreateFallbackFace(int value)
        {
            const int size = 256;
            const double pipRadius = 24;

            RadialGradientBrush background = new RadialGradientBrush(
                Color.FromRgb(0xFF, 0xFB, 0xF0), Color.FromRgb(0xDD, 0xD2, 0xB8));
            background.GradientOrigin = new Point(0.45, 0.40);
            background.RadiusX = 0.80;
            background.RadiusY = 0.80;

            // The single pip on the 1 is crimson, the rest are near-black.
            RadialGradientBrush pipBrush = value == 1
                ? new RadialGradientBrush(Color.FromRgb(0xE2, 0x5A, 0x4A), Color.FromRgb(0x8E, 0x1B, 0x14))
                : new RadialGradientBrush(Color.FromRgb(0x4A, 0x4A, 0x4A), Color.FromRgb(0x0E, 0x0E, 0x0E));
            pipBrush.GradientOrigin = new Point(0.35, 0.30);

            DrawingVisual visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.DrawRectangle(background, null, new Rect(0, 0, size, size));

                foreach (Point pip in PipPositions(value))
                {
                    dc.DrawEllipse(pipBrush, null, new Point(pip.X * size, pip.Y * size), pipRadius, pipRadius);
                }
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        /// <summary>Pip centres as fractions of the face (0..1, origin top-left).</summary>
        private static Point[] PipPositions(int value)
        {
            const double lo = 0.28, mid = 0.50, hi = 0.72;

            switch (value)
            {
                case 1: return new[] { new Point(mid, mid) };
                case 2: return new[] { new Point(lo, lo), new Point(hi, hi) };
                case 3: return new[] { new Point(lo, lo), new Point(mid, mid), new Point(hi, hi) };
                case 4: return new[] { new Point(lo, lo), new Point(hi, lo), new Point(lo, hi), new Point(hi, hi) };
                case 5: return new[] { new Point(lo, lo), new Point(hi, lo), new Point(mid, mid), new Point(lo, hi), new Point(hi, hi) };
                default: return new[] { new Point(lo, lo), new Point(hi, lo), new Point(lo, mid), new Point(hi, mid), new Point(lo, hi), new Point(hi, hi) };
            }
        }

        public void Roll(Action<int> result) => RollTo(_random.Next(1, 7), result);

        public void RollTo(int value, Action<int>? result = null)
        {
            if (_isRolling)
            {
                return;
            }
            _isRolling = true;
            int rollResult = Math.Clamp(value, 1, 6);

            // _fromOrientation is where the die currently rests; ease it round to the new face
            // while an extra spin about a random axis adds the tumble.
            _toOrientation = FaceToFront[rollResult - 1];
            _spinAxis = RandomUnitVector();
            _spinDegrees = _random.Next(2, 4) * 360.0 * (_random.Next(2) == 0 ? 1.0 : -1.0);

            DoubleAnimation progress = new DoubleAnimation(0.0, 1.0, TimeSpan.FromSeconds(RollSeconds));
            progress.Completed += (s, args) =>
            {
                // Make the "rest" pose identical to the final pose, then release the animation.
                // Progress snaps back to 0, which now renders exactly the same orientation.
                _fromOrientation = _toOrientation;
                _spinDegrees = 0.0;
                BeginAnimation(RollProgressProperty, null);
                ApplyRoll(0.0);
                result?.Invoke(rollResult);
                _isRolling = false;
            };

            BeginAnimation(RollProgressProperty, progress);
        }
        // ------------------------------------------------------------------
        // Rolling
        // ------------------------------------------------------------------
        /*
        private void RollButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isRolling)
            {
                return;
            }

            _isRolling = true;
            RollButton.IsEnabled = false;
            ResultText.Text = "Rolling...";

            int rollResult = _random.Next(1, 7);

            // _fromOrientation is where the die currently rests; ease it round to the new face
            // while an extra spin about a random axis adds the tumble.
            _toOrientation = FaceToFront[rollResult - 1];
            _spinAxis = RandomUnitVector();
            _spinDegrees = _random.Next(2, 4) * 360.0 * (_random.Next(2) == 0 ? 1.0 : -1.0);

            DoubleAnimation progress = new DoubleAnimation(0.0, 1.0, TimeSpan.FromSeconds(RollSeconds));
            progress.Completed += (s, args) =>
            {
                // Make the "rest" pose identical to the final pose, then release the animation.
                // Progress snaps back to 0, which now renders exactly the same orientation.
                _fromOrientation = _toOrientation;
                _spinDegrees = 0.0;
                BeginAnimation(RollProgressProperty, null);
                ApplyRoll(0.0);

                ResultText.Text = "You Rolled a: " + rollResult + "!";
                RollButton.IsEnabled = true;
                _isRolling = false;
            };

            BeginAnimation(RollProgressProperty, progress);
        }*/

        /// <summary>Poses the die for roll progress p (0 = at rest on the old face, 1 = landed on the new one).</summary>
        private void ApplyRoll(double p)
        {
            double eased = 1.0 - Math.Pow(1.0 - p, 3.0); // fast start, soft landing

            OrientationRotation.Quaternion = Quaternion.Slerp(_fromOrientation, _toOrientation, eased);

            SpinRotation.Axis = _spinAxis;
            SpinRotation.Angle = _spinDegrees * (1.0 - eased); // whole turns, so it ends exactly on the target

            HopTranslate.OffsetY = HopOffset(p);
        }

        /// <summary>One big hop, then a small settling bounce.</summary>
        private static double HopOffset(double p)
        {
            const double split = 0.78;

            if (p < split)
            {
                double q = p / split;
                return HopHeight * 4.0 * q * (1.0 - q);
            }

            double r = (p - split) / (1.0 - split);
            return HopHeight * 0.18 * 4.0 * r * (1.0 - r);
        }

        private Vector3D RandomUnitVector()
        {
            Vector3D v;
            do
            {
                v = new Vector3D(_random.NextDouble() * 2 - 1, _random.NextDouble() * 2 - 1, _random.NextDouble() * 2 - 1);
            }
            while (v.LengthSquared < 0.01);

            v.Normalize();
            return v;
        }
    }
}