using System.Collections.Generic;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The quests in the raid HUD: one or two tracked quests under the health bar (top left), each a name and its next
    // objective with the count as it would stand if the player extracted now. Below them the hold of a quest place and the
    // time left on an item that spoils. Small, fixed width, inline styles like RaidClockView.
    // A tap on it opens every objective of the tracked quests (a chevron shows it can), a second tap closes it again; the
    // tap stays on the tracker and never fires the weapon (RaidHud.IsOnHud picks it).
    public sealed class QuestTracker
    {
        // under the health bar (108 high, top left); the toast line and the clock banner are centered, far from here
        const float Top = 116f;
        const float Width = 470f;
        const float NoteSeconds = 3f;
        // objectives shown per quest when the tracker is open, so it stays above the move stick
        const int OpenLines = 4;

        static readonly Color Gold = new Color(1f, 0.84f, 0.47f);
        static readonly Color Soft = new Color(0.93f, 0.93f, 0.9f);
        static readonly Color Done = new Color(0.55f, 0.92f, 0.6f);

        readonly VisualElement box;
        // face: the giver, set again only when the quest of the row changes
        sealed class Row
        {
            public VisualElement Box, Face;
            public Label Name, Task;
            public string Giver;
        }

        const float FaceSize = 46f;

        readonly List<Row> rows = new List<Row>();
        readonly VisualElement noteFace;
        readonly Label note;
        readonly VisualElement holdTrack, holdFill;
        readonly Label hold;
        readonly VisualElement chevron;
        float nextRefresh;
        float noteUntil;
        bool open;
        bool pressed;

        public bool Open => open;

        public QuestTracker(VisualElement parent)
        {
            box = new VisualElement { name = "quest-tracker", pickingMode = PickingMode.Position };
            box.style.position = Position.Absolute;
            box.style.left = 6f;
            box.style.top = Top;
            box.style.width = Width;
            box.style.paddingLeft = box.style.paddingRight = 14f;
            box.style.paddingTop = box.style.paddingBottom = 6f;
            box.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f, 0.6f);
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 14f;
            box.style.display = DisplayStyle.None;
            box.style.borderTopWidth = box.style.borderBottomWidth = box.style.borderLeftWidth = box.style.borderRightWidth = 2f;
            box.style.borderTopColor = box.style.borderBottomColor = box.style.borderLeftColor = box.style.borderRightColor = new Color(Gold.r, Gold.g, Gold.b, 0.3f);
            box.style.transitionProperty = new List<StylePropertyName> { "scale" };
            box.style.transitionDuration = new List<TimeValue> { new TimeValue(0.1f) };

            // the chevron in the top right corner: points right when closed, down when open
            chevron = new VisualElement { pickingMode = PickingMode.Ignore };
            chevron.style.position = Position.Absolute;
            chevron.style.right = 16f;
            chevron.style.top = 12f;
            chevron.style.width = chevron.style.height = 12f;
            chevron.style.borderTopWidth = chevron.style.borderRightWidth = 4f;
            chevron.style.borderTopColor = chevron.style.borderRightColor = Gold;
            chevron.style.rotate = new Rotate(45f);
            box.Add(chevron);

            box.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                pressed = true;
                box.style.scale = new Scale(new Vector2(0.97f, 0.97f));
            });
            box.RegisterCallback<PointerUpEvent>(e =>
            {
                e.StopPropagation();
                if (pressed)
                    Toggle();
                pressed = false;
                box.style.scale = new Scale(Vector2.one);
            });
            box.RegisterCallback<PointerLeaveEvent>(e =>
            {
                pressed = false;
                box.style.scale = new Scale(Vector2.one);
            });

            for (int i = 0; i < QuestPack.MaxTracked; i++)
            {
                Label name = Line(22f, Gold, true);
                name.style.marginRight = 22f;
                Label task = Line(21f, Soft, false);
                var row = new Row { Box = Side(), Face = Portraits.Round(null, FaceSize), Name = name, Task = task };
                VisualElement text = Column();
                text.Add(name);
                text.Add(task);
                row.Box.Add(row.Face);
                row.Box.Add(text);
                box.Add(row.Box);
                rows.Add(row);
            }

            hold = Line(20f, Gold, true);
            box.Add(hold);
            holdTrack = new VisualElement { pickingMode = PickingMode.Ignore };
            holdTrack.style.height = 8f;
            holdTrack.style.marginTop = 2f;
            holdTrack.style.backgroundColor = new Color(1f, 1f, 1f, 0.15f);
            holdFill = new VisualElement { pickingMode = PickingMode.Ignore };
            holdFill.style.height = 8f;
            holdFill.style.backgroundColor = Gold;
            holdTrack.Add(holdFill);
            box.Add(holdTrack);

            note = Line(21f, Done, true);
            VisualElement noteRow = Side();
            noteFace = Portraits.Round(null, FaceSize);
            VisualElement noteText = Column();
            noteText.Add(note);
            noteRow.Add(noteFace);
            noteRow.Add(noteText);
            box.Add(noteRow);
            parent.Add(box);

            QuestRaidDirector.Note += Show;
        }

        static VisualElement Side()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexStart;
            row.style.marginTop = row.style.marginBottom = 2f;
            return row;
        }

        static VisualElement Column()
        {
            var column = new VisualElement { pickingMode = PickingMode.Ignore };
            column.style.flexGrow = column.style.flexShrink = 1f;
            column.style.flexBasis = 0f;
            column.style.marginLeft = 10f;
            return column;
        }

        static Label Line(float size, Color color, bool bold)
        {
            var label = new Label("") { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = color;
            label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0f;
            label.style.paddingLeft = label.style.paddingRight = label.style.paddingTop = label.style.paddingBottom = 0f;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.overflow = Overflow.Hidden;
            label.style.textOverflow = TextOverflow.Ellipsis;
            label.style.unityTextOutlineWidth = 0f;
            label.style.textShadow = new TextShadow { offset = new Vector2(1f, 2f), color = new Color(0f, 0f, 0f, 0.6f) };
            return label;
        }

        public void Dispose() => QuestRaidDirector.Note -= Show;

        public void Toggle()
        {
            open = !open;
            chevron.style.rotate = new Rotate(open ? 135f : 45f);
            box.style.backgroundColor = new Color(0.1f, 0.09f, 0.08f, open ? 0.82f : 0.6f);
            nextRefresh = 0f;
        }

        void Show(string text)
        {
            note.text = text;
            Portraits.ShowGiver(noteFace, QuestRaidDirector.NoteGiver);
            noteUntil = Time.unscaledTime + NoteSeconds;
            nextRefresh = 0f;
        }

        public void Tick(bool visible)
        {
            QuestRaidDirector director = QuestRaidDirector.Current;
            QuestBook book = director != null ? QuestRuntime.Current : null;
            if (!visible || book == null)
            {
                box.style.display = DisplayStyle.None;
                return;
            }

            if (Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 0.25f;

            RaidReport live = director.LiveReport();
            List<QuestDef> quests = book.ShownOn(live.Map);
            for (int i = 0; i < rows.Count; i++)
            {
                bool shown = i < quests.Count;
                rows[i].Box.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (!shown)
                    continue;
                QuestDef q = quests[i];
                if (rows[i].Giver != q.giver)
                    Portraits.ShowGiver(rows[i].Face, rows[i].Giver = q.giver);
                rows[i].Name.text = q.name.ToUpperInvariant();
                List<int> counts = book.Preview(q, live);
                (string task, bool done) = Next(book, q, counts);
                rows[i].Task.text = open && !done ? All(book, q, counts) ?? task : task;
                rows[i].Task.style.color = done ? Done : Soft;
                rows[i].Task.style.whiteSpace = open ? WhiteSpace.Normal : WhiteSpace.NoWrap;
            }

            var zone = director.ActiveZone;
            float? spoil = director.SpoilLeft;
            hold.style.display = zone.HasValue || spoil.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            holdTrack.style.display = zone.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (zone.HasValue)
            {
                hold.text = zone.Value.text;
                holdFill.style.width = Length.Percent(zone.Value.progress * 100f);
            }
            else if (spoil.HasValue)
            {
                float left = Mathf.Max(0f, spoil.Value);
                hold.text = left > 0f ? $"SPOILS IN {Mathf.FloorToInt(left / 60f)}:{Mathf.FloorToInt(left % 60f):00}" : "SPOILED";
            }

            bool noting = Time.unscaledTime < noteUntil;
            note.parent.parent.style.display = noting ? DisplayStyle.Flex : DisplayStyle.None;
            box.style.display = quests.Count > 0 || zone.HasValue || spoil.HasValue || noting ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // Every objective of the quest with its count, the done ones green (rich text), at most OpenLines; null when the
        // quest waits for a choice first.
        static string All(QuestBook book, QuestDef q, List<int> counts)
        {
            List<QuestObjective> list = book.Objectives(q);
            SavedQuest saved = book.Save.Find(q.id);
            if (list.Count == 0 || (q.choices.Count > 0 && (saved == null || string.IsNullOrEmpty(saved.choice))))
                return null;
            var lines = new List<string>();
            for (int i = 0; i < list.Count && i < counts.Count && lines.Count < OpenLines; i++)
            {
                string text = QuestText.Objective(list[i], book.Pack, book.World.ItemName);
                if (list[i].count > 1)
                    text += $"  {Mathf.Min(counts[i], list[i].count)}/{list[i].count}";
                lines.Add(counts[i] >= list[i].count ? $"<color=#8CEB99>- {text}</color>" : "- " + text);
            }
            return string.Join("\n", lines);
        }

        // The first objective that is not done, with its count; or that the quest waits for the extraction or the trader.
        static (string text, bool done) Next(QuestBook book, QuestDef q, List<int> counts)
        {
            List<QuestObjective> list = book.Objectives(q);
            SavedQuest saved = book.Save.Find(q.id);
            if (q.choices.Count > 0 && (saved == null || string.IsNullOrEmpty(saved.choice)))
                return ("Choose at the trader first", false);
            for (int i = 0; i < list.Count && i < counts.Count; i++)
                if (counts[i] < list[i].count)
                {
                    string text = QuestText.Objective(list[i], book.Pack, book.World.ItemName);
                    // the count first: the closed tracker cuts the end of a long line
                    return (list[i].count > 1 ? $"{counts[i]}/{list[i].count}  {text}" : text, false);
                }
            return ("Done: extract and turn it in", true);
        }
    }
}
