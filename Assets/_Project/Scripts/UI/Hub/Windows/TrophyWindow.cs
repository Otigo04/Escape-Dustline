using System.Collections.Generic;
using Dustline.Hub;
using Dustline.Loot;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // The trophy wall up close: which boss each hook belongs to and where to find it.
    public sealed class TrophyWindow : HubWindow
    {
        public override string Title => "Trophy Wall";
        public override bool Wide => true;

        public override void Build(VisualElement body)
        {
            var home = new HashSet<string>(Ctx.State.TrophiesHome);
            int count = 0;
            var list = new ScrollView(ScrollViewMode.Vertical);
            DragScroll.Enable(list);
            DragScroll.Keep(list, "trophy-wall");
            list.AddToClassList("trade-list");
            foreach (TrophyWall.Hook hook in TrophyWall.Hooks)
            {
                if (Ctx.Items == null || !Ctx.Items.TryGet(hook.Item, out ItemDefinition item))
                    continue;
                bool hangs = home.Contains(hook.Item);
                count += hangs ? 1 : 0;
                VisualElement row = WindowParts.ItemRow(item, $"{hook.Boss}, {RaidMaps.Get(hook.Map).Name}", UiKit.Text(hangs ? "On the wall" : "Still out there", "row-name"));
                if (!hangs)
                    row.Q(className: "row-icon").style.unityBackgroundImageTintColor = new Color(0.06f, 0.05f, 0.04f, 1f);
                list.Add(row);
            }
            body.Add(WindowParts.Hint($"{count} of {TrophyWall.Hooks.Length}. Bring a boss trophy home once and it hangs here for good. What you find you can still sell."));
            // it scrolls at full size
            var page = UiKit.Div();
            PageFit.Fill(body, page, 60f, 110f);
            list.style.flexGrow = 1f;
            page.Add(list);
            body.Add(page);
        }
    }
}
