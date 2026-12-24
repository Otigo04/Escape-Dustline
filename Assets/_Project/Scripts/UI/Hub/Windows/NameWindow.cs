using Dustline.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.UI
{
    // Mara asks for the player's name (NameIntro). Closing it without an answer counts as "later": the name stays what it is
    // and can be changed on the Character page.
    public class NameWindow : StoryWindow
    {
        VisualElement layer;
        bool answered;

        public NameWindow() : base("Who are you?", "Mara (Camp Elder)", NameIntro.Question, null) { }

        // a tap beside the text field puts the keyboard of a phone away, the typed name must survive that
        public override bool ClosesOutside => false;

        public override void Build(VisualElement body)
        {
            // the keyboard of a phone covers the lower half of the screen: the dialog stands at the top edge there
            layer = null;
            for (VisualElement e = body; e != null && layer == null; e = e.parent)
                if (e.ClassListContains("modal-layer"))
                    layer = e;
            if (layer != null && Application.isMobilePlatform)
                layer.style.justifyContent = Justify.FlexStart;

            var row = UiKit.Div("name-row");
            var field = new TextField { name = "player-name", maxLength = PlayerProfile.MaxNameLength };
            field.AddToClassList("name-field");
            field.textEdition.placeholder = "Your name";
            // typed right into this field, without the text box of the system above the keyboard
            field.hideMobileInput = true;
            field.autoCorrection = false;
            row.Add(field);

            var confirm = UiKit.Btn("That's me", () => Answer(field.value), "btn-primary");
            confirm.name = "name-confirm";
            confirm.SetEnabled(false);
            row.Add(confirm);
            body.Add(row);
            field.RegisterValueChangedCallback(e => confirm.SetEnabled(PlayerProfile.IsName(e.newValue)));
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                    Answer(field.value);
            }, TrickleDown.TrickleDown);

            var later = UiKit.Div("story-row");
            var skip = UiKit.Btn("Maybe later", () => Ctx.Host.Close(), "btn-small");
            skip.name = "name-skip";
            later.Add(skip);
            body.Add(later);

            // with real keys one can type right away; on a phone the keyboard would jump over Mara's words
            if (!Application.isMobilePlatform)
                field.schedule.Execute(() => field.Focus()).StartingIn(300);
        }

        void Answer(string typed)
        {
            if (answered || !PlayerProfile.IsName(typed))
                return;
            answered = true;
            Ctx.State.Profile.Rename(typed);
            Ctx.Host.Close();
        }

        public override void OnClose()
        {
            Ctx.State.MarkNameAsked();
            string words = answered ? NameIntro.Welcome(Ctx.State.Profile.Name) : NameIntro.Skipped;
            Ctx.ToastFrom?.Invoke(Quests.QuestKinds.Mara, words);
            // after the window has faded out, so it does not jump
            VisualElement top = layer;
            top?.schedule.Execute(() => top.style.justifyContent = StyleKeyword.Null).StartingIn(240);
        }
    }
}
