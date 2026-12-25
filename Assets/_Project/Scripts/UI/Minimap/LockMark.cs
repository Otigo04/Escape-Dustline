using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // How a locked room (KeyDirector) is marked on the map: a grey padlock, or a blue key when the player has what opens it.
    public enum LockLook { None, Locked, HasKey }

    // The sign of one locked room on a map.
    public sealed class LockMark : VisualElement
    {
        public const float Size = 30f;
        public static readonly Color KeyColor = new Color(0.45f, 0.82f, 1f), LockColor = new Color(0.72f, 0.74f, 0.78f);
        static readonly Color Rim = new Color(0.05f, 0.07f, 0.1f);

        LockLook look;

        public LockMark()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0f;
            style.top = 0f;
            style.width = Size;
            style.height = Size;
            style.display = DisplayStyle.None;
            generateVisualContent += Draw;
        }

        // The whole map shows every room that is still shut, the small one only those he can open now. An open door needs no mark.
        public static LockLook For(bool locked, KeyPlace key, bool wholeMap) =>
            !locked ? LockLook.None : key != KeyPlace.None ? LockLook.HasKey : wholeMap ? LockLook.Locked : LockLook.None;

        public void Show(LockLook now)
        {
            if (now == look)
                return;
            look = now;
            style.display = now == LockLook.None ? DisplayStyle.None : DisplayStyle.Flex;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (look == LockLook.None)
                return;
            Painter2D p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            Color color = look == LockLook.HasKey ? KeyColor : LockColor;
            // the dark rim first, then the same shape thinner on top
            foreach (bool rim in new[] { true, false })
            {
                p.strokeColor = p.fillColor = rim ? Rim : color;
                if (look == LockLook.HasKey)
                    Key(p, rim ? 9f : 4.5f);
                else
                    Padlock(p, rim ? 8.5f : 4f, rim ? 2.5f : 0f);
            }
        }

        // Lies aslant: the ring upper left, the teeth lower right.
        static void Key(Painter2D p, float width)
        {
            p.lineWidth = width;
            p.BeginPath();
            p.Arc(new Vector2(10.5f, 10.5f), 5f, 0f, 360f);
            p.Stroke();
            Line(p, new Vector2(14f, 14f), new Vector2(25f, 25f));
            Line(p, new Vector2(19.5f, 19.5f), new Vector2(23.5f, 15.5f));
            Line(p, new Vector2(24f, 24f), new Vector2(27f, 21f));
        }

        static void Padlock(Painter2D p, float width, float grow)
        {
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(new Vector2(9.5f, 15f));
            p.LineTo(new Vector2(9.5f, 10f));
            p.Arc(new Vector2(15f, 10f), 5.5f, 180f, 360f);
            p.LineTo(new Vector2(20.5f, 15f));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(5f - grow, 14f - grow));
            p.LineTo(new Vector2(25f + grow, 14f - grow));
            p.LineTo(new Vector2(25f + grow, 27f + grow));
            p.LineTo(new Vector2(5f - grow, 27f + grow));
            p.ClosePath();
            p.Fill();
        }

        static void Line(Painter2D p, Vector2 from, Vector2 to)
        {
            p.BeginPath();
            p.MoveTo(from);
            p.LineTo(to);
            p.Stroke();
        }
    }
}
