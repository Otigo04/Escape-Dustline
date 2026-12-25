using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The badge of a clan: a shape, a symbol and two colors out of fixed lists, sent as "shape-symbol-field-mark". The
    // numbers are saved on the server, so the lists only ever grow at the end. A number this version does not know falls
    // back to the first one. No own pictures, nobody has to check them.
    public sealed class ClanBadge : VisualElement
    {
        public const int Shapes = 6, Symbols = 8;

        public static readonly Color32[] Colors =
        {
            new Color32(186, 58, 44, 255), new Color32(236, 150, 52, 255), new Color32(246, 214, 110, 255), new Color32(94, 138, 66, 255),
            new Color32(46, 128, 130, 255), new Color32(58, 98, 168, 255), new Color32(122, 78, 158, 255), new Color32(44, 40, 38, 255),
            new Color32(138, 128, 116, 255), new Color32(244, 236, 220, 255)
        };

        int[] parts = { 0, 0, 0, 9 };

        public ClanBadge(string badge = null)
        {
            AddToClassList("clan-badge");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            Set(badge);
        }

        public void Set(string badge)
        {
            parts = Read(badge);
            MarkDirtyRepaint();
        }

        public static int[] Read(string badge)
        {
            int[] read = { 0, 0, 0, 9 };
            string[] split = (badge ?? "").Split('-');
            int[] most = { Shapes, Symbols, Colors.Length, Colors.Length };
            for (int i = 0; i < read.Length && split.Length == read.Length; i++)
                if (int.TryParse(split[i], out int n) && n >= 0 && n < most[i])
                    read[i] = n;
            return read;
        }

        public static string Write(int[] parts) => string.Join("-", parts);

        void Draw(MeshGenerationContext mgc)
        {
            Rect r = contentRect;
            if (r.width < 2f || r.height < 2f)
                return;
            float size = Mathf.Min(r.width, r.height);
            // everything below in a square from -1 to 1
            Vector2 At(float x, float y) => r.center + new Vector2(x, y) * size * 0.5f;
            Painter2D p = mgc.painter2D;
            Color field = Colors[parts[2]], mark = Colors[parts[3]];

            Shape(p, parts[0], At, size);
            p.fillColor = field;
            p.Fill();
            p.strokeColor = mark;
            p.lineWidth = size * 0.07f;
            p.lineJoin = LineJoin.Round;
            p.Stroke();
            p.fillColor = mark;
            Symbol(p, parts[1], At, size, field, mark);
        }

        static void Path(Painter2D p, System.Func<float, float, Vector2> at, params float[] xy)
        {
            p.BeginPath();
            p.MoveTo(at(xy[0], xy[1]));
            for (int i = 2; i < xy.Length; i += 2)
                p.LineTo(at(xy[i], xy[i + 1]));
            p.ClosePath();
        }

        static void Disc(Painter2D p, Vector2 at, float radius)
        {
            p.BeginPath();
            p.Arc(at, radius, 0f, 360f);
            p.ClosePath();
        }

        static void Shape(Painter2D p, int shape, System.Func<float, float, Vector2> at, float size)
        {
            switch (shape)
            {
                case 1: Disc(p, at(0f, 0f), size * 0.44f); break;
                case 2: Path(p, at, 0f, -0.92f, 0.8f, -0.46f, 0.8f, 0.46f, 0f, 0.92f, -0.8f, 0.46f, -0.8f, -0.46f); break;
                case 3: Path(p, at, 0f, -0.92f, 0.9f, 0f, 0f, 0.92f, -0.9f, 0f); break;
                // a flag with a cut
                case 4: Path(p, at, -0.72f, -0.88f, 0.72f, -0.88f, 0.72f, 0.88f, 0f, 0.6f, -0.72f, 0.88f); break;
                case 5: Path(p, at, -0.8f, -0.8f, 0.8f, -0.8f, 0.8f, 0.8f, -0.8f, 0.8f); break;
                // a shield
                default:
                    p.BeginPath();
                    p.MoveTo(at(-0.78f, -0.8f));
                    p.LineTo(at(0.78f, -0.8f));
                    p.LineTo(at(0.78f, 0f));
                    p.BezierCurveTo(at(0.78f, 0.5f), at(0.36f, 0.78f), at(0f, 0.92f));
                    p.BezierCurveTo(at(-0.36f, 0.78f), at(-0.78f, 0.5f), at(-0.78f, 0f));
                    p.ClosePath();
                    break;
            }
        }

        static void Symbol(Painter2D p, int symbol, System.Func<float, float, Vector2> at, float size, Color field, Color mark)
        {
            switch (symbol)
            {
                // lightning
                case 1: Path(p, at, 0.14f, -0.52f, -0.32f, 0.08f, -0.04f, 0.08f, -0.14f, 0.52f, 0.32f, -0.1f, 0.04f, -0.1f); p.Fill(); break;
                // crosshair
                case 2:
                    p.lineWidth = size * 0.06f;
                    p.BeginPath();
                    p.Arc(at(0f, 0f), size * 0.17f, 0f, 360f);
                    p.ClosePath();
                    p.Stroke();
                    foreach (Vector2 d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
                    {
                        p.BeginPath();
                        p.MoveTo(at(d.x * 0.22f, d.y * 0.22f));
                        p.LineTo(at(d.x * 0.52f, d.y * 0.52f));
                        p.Stroke();
                    }
                    break;
                // chevrons
                case 3:
                    for (int i = 0; i < 3; i++)
                    {
                        float y = -0.36f + i * 0.3f;
                        Path(p, at, 0f, y - 0.1f, 0.42f, y + 0.14f, 0.42f, y + 0.3f, 0f, y + 0.06f, -0.42f, y + 0.3f, -0.42f, y + 0.14f);
                        p.Fill();
                    }
                    break;
                // skull
                case 4:
                    Disc(p, at(0f, -0.12f), size * 0.2f);
                    p.Fill();
                    Path(p, at, -0.22f, 0.12f, 0.22f, 0.12f, 0.2f, 0.46f, -0.2f, 0.46f);
                    p.Fill();
                    p.fillColor = field;
                    Disc(p, at(-0.16f, -0.08f), size * 0.055f);
                    p.Fill();
                    Disc(p, at(0.16f, -0.08f), size * 0.055f);
                    p.Fill();
                    Path(p, at, 0f, 0.06f, 0.07f, 0.18f, -0.07f, 0.18f);
                    p.Fill();
                    p.fillColor = mark;
                    break;
                // crown
                case 5: Path(p, at, -0.46f, 0.32f, -0.5f, -0.28f, -0.22f, 0.02f, 0f, -0.42f, 0.22f, 0.02f, 0.5f, -0.28f, 0.46f, 0.32f); p.Fill(); break;
                // flame
                case 6:
                    p.BeginPath();
                    p.MoveTo(at(0.04f, -0.56f));
                    p.BezierCurveTo(at(0.1f, -0.2f), at(0.42f, -0.06f), at(0.38f, 0.22f));
                    p.BezierCurveTo(at(0.34f, 0.5f), at(0.14f, 0.54f), at(0f, 0.54f));
                    p.BezierCurveTo(at(-0.2f, 0.54f), at(-0.4f, 0.4f), at(-0.38f, 0.14f));
                    p.BezierCurveTo(at(-0.36f, -0.04f), at(-0.24f, -0.1f), at(-0.2f, -0.24f));
                    p.BezierCurveTo(at(-0.1f, -0.16f), at(-0.08f, -0.1f), at(-0.08f, -0.02f));
                    p.BezierCurveTo(at(0.04f, -0.18f), at(0.06f, -0.36f), at(0.04f, -0.56f));
                    p.ClosePath();
                    p.Fill();
                    break;
                // the medic's cross
                case 7: Path(p, at, -0.14f, -0.46f, 0.14f, -0.46f, 0.14f, -0.14f, 0.46f, -0.14f, 0.46f, 0.14f, 0.14f, 0.14f, 0.14f, 0.46f, -0.14f, 0.46f, -0.14f, 0.14f, -0.46f, 0.14f, -0.46f, -0.14f, -0.14f, -0.14f); p.Fill(); break;
                // star
                default:
                    var star = new float[20];
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.PI * (i / 5f - 0.5f), d = i % 2 == 0 ? 0.54f : 0.23f;
                        star[i * 2] = Mathf.Cos(a) * d;
                        star[i * 2 + 1] = Mathf.Sin(a) * d;
                    }
                    Path(p, at, star);
                    p.Fill();
                    break;
            }
        }
    }
}
