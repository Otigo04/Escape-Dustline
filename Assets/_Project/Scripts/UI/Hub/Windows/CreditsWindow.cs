using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Who made the game and who helped. The names come from Resources/Credits.txt, nothing here has to change for a new one.
    public sealed class CreditsWindow : HubWindow
    {
        // from this many names on a block without explanations runs on in one line
        const int ManyNames = 6;

        public override string Title => "Credits";
        public override bool Wide => true;
        public override bool RebuildOnChange => false;

        public override void Build(VisualElement body)
        {
            var list = new ScrollView(ScrollViewMode.Vertical) { name = "credits" };
            DragScroll.Enable(list);
            list.AddToClassList("trade-list");
            var file = Resources.Load<TextAsset>("Credits");
            foreach (CreditsList.Block block in CreditsList.Read(file != null ? file.text : ""))
            {
                if (block.Title.Length > 0)
                    list.Add(WindowParts.Section(block.Title));
                if (block.Lines.Count >= ManyNames && block.Lines.TrueForAll(l => l.What.Length == 0))
                {
                    list.Add(UiKit.Text(string.Join(", ", block.Lines.ConvertAll(l => l.Name)), "row-sub"));
                    continue;
                }
                foreach (CreditsList.Line line in block.Lines)
                {
                    list.Add(UiKit.Text(line.Name, "row-name"));
                    if (line.What.Length > 0)
                        list.Add(UiKit.Text(line.What, "row-sub"));
                }
            }

            var page = UiKit.Div();
            PageFit.Fill(body, page, 60f, 110f);
            page.Add(list);
            var back = UiKit.Btn("Back", () => Ctx.Host.Open(new SettingsWindow()), "btn-small");
            back.style.alignSelf = Align.FlexStart;
            back.style.marginLeft = 0f;
            back.style.marginTop = 12f;
            page.Add(back);
            body.Add(page);
        }
    }
}
