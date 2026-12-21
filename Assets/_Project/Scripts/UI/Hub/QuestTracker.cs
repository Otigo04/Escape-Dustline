using System.Collections.Generic;
using Dustline.Quests;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The quests in the raid HUD: one or two tracked quests under the health bar (top left), each a name and its next
    // objective with the count as it would stand if the player extracted now. Below them the hold of a quest place and the
    // time left on an item that spoils. Small, fixed width, inline styles like RaidClockView, and it never takes a touch.
    public sealed class QuestTracker
    {
        // under the health bar (108 high, top left); the toast line and the clock banner are centered, far from here
        const float Top = 116f;
        const float Width = 470f;
        const float NoteSeconds = 3f;

        static readonly Color Gold = new Color(1f, 0.84f, 0.47f);
        static readonly Color Soft = new Color(0.93f, 0.93f, 0.9f);
        static readonly Color Done = new Color(0.55f, 0.92f, 0.6f);

        readonly VisualElement box;
        readonly List<(Label name, Label task)> rows = new List<(Label, Label)>();
        readonly Label note;
        readonly VisualElement holdTrack, holdFill;
        readonly Label hold;
        float nextRefresh;
        float noteUntil;

        public QuestTracker(VisualElement parent)
        {
            box = new VisualElement { name = "quest-tracker", pickingMode = PickingMode.Ignore };
            box.style.position = Position.Absolute;
            box.style.left = 6f;
            box.style.top = Top;
            box.style.width = Width;
            box.style.paddingLeft = box.style.paddingRight = 14f;
            box.style.paddingTop = box.style.paddingBottom = 6f;
            box.style.backgroundColor = new Color(0.08f, 0.09f, 0.13f, 0.6f);
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius = box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 14f;
            box.style.display = DisplayStyle.None;

            for (int i = 0; i < QuestPack.MaxTracked; i++)
            {
                Label name = Line(22f, Gold, true);
                Label task = Line(21f, Soft, false);
                box.Add(name);
                box.Add(task);
                rows.Add((name, task));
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
            box.Add(note);
            parent.Add(box);

            QuestRaidDirector.Note += Show;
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

        void Show(string text)
        {
            note.text = text;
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
            List<QuestDef> quests = book.TrackedOrRunning();
            for (int i = 0; i < rows.Count; i++)
            {
                bool shown = i < quests.Count;
                rows[i].name.style.display = rows[i].task.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
                if (!shown)
                    continue;
                QuestDef q = quests[i];
                rows[i].name.text = q.name.ToUpperInvariant();
                (string task, bool done) = Next(book, q, book.Preview(q, live));
                rows[i].task.text = task;
                rows[i].task.style.color = done ? Done : Soft;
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
            note.style.display = noting ? DisplayStyle.Flex : DisplayStyle.None;
            box.style.display = quests.Count > 0 || zone.HasValue || spoil.HasValue || noting ? DisplayStyle.Flex : DisplayStyle.None;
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
                    return (list[i].count > 1 ? $"{text}  {counts[i]}/{list[i].count}" : text, false);
                }
            return ("Done: extract and turn it in", true);
        }
    }
}
