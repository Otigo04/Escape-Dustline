using System;
using System.Collections;
using System.Collections.Generic;
using Dustline.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.Core
{
    // How the logo moves. No scene, so it can be tested. The jingle (tools/audio/studio_intro.py) is made for these times.
    public static class IntroMotion
    {
        public const float FirstLetter = 0.10f, LetterEvery = 0.12f, Fall = 0.18f;
        public const float EyesOpen = 1.10f, LookLeft = 1.42f, LookRight = 1.72f, Lid = 2.02f, Name = 2.42f, Length = 3.2f;
        // how far down the lid of the second eye hangs in the logo
        public const float Suspicious = 0.42f;

        static float Share(float t, float from, float seconds) => Mathf.Clamp01((t - from) / seconds);

        // 1: above the picture, 0: landed
        public static float Height(int letter, float t)
        {
            float s = Share(t, FirstLetter + letter * LetterEvery, Fall);
            return 1f - s * s;
        }

        // The letter is pressed flat when it lands and springs back. x: width, y: height
        public static Vector2 Squash(int letter, float t)
        {
            float after = t - (FirstLetter + letter * LetterEvery + Fall);
            if (after < 0f)
                return new Vector2(0.94f, 1.08f);
            float press = 0.26f * Mathf.Exp(-after * 13f) * Mathf.Cos(after * 26f);
            return new Vector2(1f + press * 0.7f, 1f - press);
        }

        // 0: open, 1: shut
        public static float LidOf(bool second, float t)
        {
            float open = 1f - Share(t, EyesOpen + (second ? 0.08f : 0f), 0.07f);
            float blink = second ? 0f : 1f - Mathf.Abs(Share(t, Name + 0.12f, 0.16f) * 2f - 1f);
            float hang = second ? Suspicious * Mathf.SmoothStep(0f, 1f, Share(t, Lid, 0.3f)) : 0f;
            return Mathf.Max(open, blink, hang);
        }

        // 0: to the right as in the logo, 1: to the left
        public static float Look(float t)
        {
            float left = Mathf.SmoothStep(0f, 1f, Share(t, LookLeft, 0.12f)), right = Mathf.SmoothStep(0f, 1f, Share(t, LookRight, 0.16f));
            return Mathf.Lerp(0.5f, 1f, left) * (1f - right);
        }

        public static float NameShown(float t) => Mathf.SmoothStep(0f, 1f, Share(t, Name, 0.12f));
    }

    // The first thing one sees: OTIGO lands letter by letter, its two O are eyes. A tap skips it.
    public class StudioIntro : MonoBehaviour
    {
        public const string Sound = "Intro/studio_intro";
        const float SkipAfter = 0.3f, Wide = 514f, Tall = 142f;
        static readonly Color yellow = new Color32(242, 182, 50, 255), ink = new Color32(27, 27, 25, 255), white = new Color32(246, 239, 220, 255);

        sealed class Letter
        {
            public Vector2[] Shape;
            public Vector2 At;
            public float Turn;
        }

        static Vector2[] P(params float[] v)
        {
            var points = new Vector2[v.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
            return points;
        }

        static readonly Letter[] letters =
        {
            new Letter { At = new Vector2(0f, 0f), Turn = -2f, Shape = P(8, 30, 34, 3, 82, 0, 108, 26, 112, 104, 86, 138, 30, 141, 2, 112) },
            new Letter { At = new Vector2(118f, 3f), Turn = 1.5f, Shape = P(0, 6, 98, 0, 101, 36, 69, 39, 73, 140, 33, 142, 34, 41, 2, 43) },
            new Letter { At = new Vector2(224f, -2f), Turn = -1f, Shape = P(3, 3, 42, 0, 38, 140, 0, 137) },
            new Letter { At = new Vector2(274f, 2f), Turn = 1f, Shape = P(10, 26, 36, 2, 88, 0, 108, 20, 104, 52, 70, 54, 68, 38, 52, 34, 42, 46, 41, 96, 52, 107, 70, 104, 71, 90, 56, 89, 57, 64, 110, 61, 109, 112, 82, 140, 30, 139, 3, 108) },
            new Letter { At = new Vector2(396f, -1f), Turn = 0f, Shape = P(4, 24, 30, 0, 88, 4, 111, 34, 108, 112, 80, 141, 26, 137, 0, 102) }
        };
        static readonly Vector2[][] eyeWhite =
        {
            P(24, 42, 44, 20, 76, 19, 92, 38, 94, 96, 76, 120, 38, 122, 20, 100),
            P(20, 36, 38, 17, 78, 20, 94, 42, 92, 100, 74, 122, 36, 120, 17, 96)
        };
        static readonly Vector2[][] pupil =
        {
            P(58, 60, 82, 56, 92, 68, 93, 92, 80, 102, 60, 98),
            P(56, 58, 80, 55, 91, 68, 90, 92, 76, 101, 58, 96)
        };

        // Shows the intro and calls next while it still covers the screen. Without its panel (tests) next comes at once.
        public static void Play(Action next)
        {
            var panel = Resources.Load<PanelSettings>("UI/LoadingPanel");
            if (panel == null || !Application.isPlaying)
            {
                next();
                return;
            }
            var go = new GameObject("Studio Intro");
            go.SetActive(false);
            DontDestroyOnLoad(go);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = panel;
            // above everything, the loading screen comes up below it
            document.sortingOrder = 30000f;
            var intro = go.AddComponent<StudioIntro>();
            go.SetActive(true);
            intro.StartCoroutine(intro.Run(document.rootVisualElement, next));
        }

        float time;
        bool skipped;

        IEnumerator Run(VisualElement root, Action next)
        {
            var page = new VisualElement();
            page.style.position = Position.Absolute;
            page.style.left = page.style.top = page.style.right = page.style.bottom = 0f;
            page.style.backgroundColor = yellow;
            page.generateVisualContent += Draw;
            page.RegisterCallback<PointerDownEvent>(_ => skipped = time > SkipAfter);
            var games = Line("GAMES", 76f, 46f, Length.Percent(66f));
            var version = Line("ALPHA " + Application.version, 26f, 5f, Length.Percent(92f));
            page.Add(games);
            page.Add(version);
            root.Add(page);

            // the first frames after the start are long ones
            yield return null;
            yield return null;
            // the output has to stand before the first sound: when it came in between, the volume jumped
            _ = Audio.AudioService.Instance;
            AudioClip clip = Resources.Load<AudioClip>(Sound);
            var source = gameObject.AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            // the file is mastered to full scale, the output boost is taken off
            source.volume = (GameSession.Current != null ? GameSession.Current.Settings.sfxVolume : 1f) / Audio.OutputLimiter.Boost;
            if (clip != null)
            {
                source.clip = clip;
                source.Play();
            }
            while (time < IntroMotion.Length && !skipped)
            {
                time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                games.style.opacity = version.style.opacity = IntroMotion.NameShown(time);
                page.MarkDirtyRepaint();
                yield return null;
            }

            next();
            float loud = source.volume;
            // the loading screen needs a quarter of a second to be there
            for (float t = 0f; t < 0.6f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                source.volume = loud * (1f - t / 0.6f);
                page.style.opacity = 1f - Mathf.Clamp01((t - 0.3f) / 0.3f);
                yield return null;
            }
            Destroy(gameObject);
        }

        static Label Line(string text, float size, float spacing, Length top)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = 0f;
            label.style.top = top;
            // the space behind the last letter counts too
            label.style.paddingLeft = spacing;
            label.style.fontSize = size;
            label.style.letterSpacing = spacing;
            label.style.color = ink;
            label.style.unityTextAlign = TextAnchor.UpperCenter;
            label.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/BebasNeue-Regular"));
            label.style.opacity = 0f;
            return label;
        }

        void Draw(MeshGenerationContext context)
        {
            Rect area = context.visualElement.contentRect;
            if (area.width < 1f || area.height < 1f)
                return;
            Painter2D painter = context.painter2D;
            float scale = Mathf.Min(area.width * 0.56f / Wide, area.height * 0.4f / Tall);
            var corner = new Vector2((area.width - Wide * scale) * 0.5f, area.height * 0.24f);
            for (int i = 0; i < letters.Length; i++)
            {
                Letter letter = letters[i];
                Vector2 squash = IntroMotion.Squash(i, time);
                float up = IntroMotion.Height(i, time) * (corner.y + Tall * scale * 1.3f), turn = letter.Turn * Mathf.Deg2Rad;
                Vector2 Place(Vector2 p)
                {
                    var d = new Vector2(p.x - 50f, p.y - 70f);
                    p = new Vector2(50f + d.x * Mathf.Cos(turn) - d.y * Mathf.Sin(turn), 70f + d.x * Mathf.Sin(turn) + d.y * Mathf.Cos(turn));
                    // pressed towards its foot
                    p = new Vector2(55f + (p.x - 55f) * squash.x, 141f + (p.y - 141f) * squash.y);
                    return corner + (letter.At + p) * scale - Vector2.up * up;
                }
                Fill(painter, letter.Shape, ink, Place);
                if (i != 0 && i != letters.Length - 1)
                    continue;
                int eye = i == 0 ? 0 : 1;
                float lid = IntroMotion.LidOf(eye == 1, time);
                if (lid > 0.99f)
                    continue;
                Fill(painter, eyeWhite[eye], white, Place);
                // half behind its lid the second one looks out of the corner
                float hidden = eye == 1 ? lid / IntroMotion.Suspicious * (1f - IntroMotion.Look(time)) : 0f;
                Vector2 aside = new Vector2(-35f * IntroMotion.Look(time), 0f) + new Vector2(0f, -7f) * Mathf.Clamp01(hidden);
                Fill(painter, pupil[eye], ink, p => Place(p + aside));
                if (lid > 0.01f)
                    Fill(painter, Above(letter.Shape, Mathf.Lerp(8f, 126f, lid), 6f * lid), ink, Place);
            }
        }

        // The part of an eye that its lid covers: above a line at this height, a little lower to the right.
        public static Vector2[] Above(Vector2[] shape, float height, float tilt)
        {
            float Under(Vector2 p) => p.y - height - tilt * (p.x - 55f) / 55f;
            var kept = new List<Vector2>();
            for (int i = 0; i < shape.Length; i++)
            {
                Vector2 a = shape[i], b = shape[(i + 1) % shape.Length];
                float ua = Under(a), ub = Under(b);
                if (ua <= 0f)
                    kept.Add(a);
                if (ua < 0f != ub < 0f)
                    kept.Add(Vector2.Lerp(a, b, ua / (ua - ub)));
            }
            return kept.ToArray();
        }

        static void Fill(Painter2D painter, Vector2[] shape, Color color, Func<Vector2, Vector2> place)
        {
            if (shape.Length < 3)
                return;
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(place(shape[0]));
            for (int i = 1; i < shape.Length; i++)
                painter.LineTo(place(shape[i]));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
