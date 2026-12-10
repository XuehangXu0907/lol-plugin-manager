using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using PluginManager.UI;
using Xunit;

namespace PluginManager.Tests.UI
{
    public class MessageDialogTests
    {
        public MessageDialogTests() { Strings.UseLanguage("en"); }

        private static List<Control> All(Control root)
        {
            var list = new List<Control>();
            foreach (Control c in root.Controls)
            {
                list.Add(c);
                list.AddRange(All(c));
            }
            return list;
        }

        private static T Named<T>(Control root, string name) where T : Control
        {
            return All(root).OfType<T>().Single(c => c.Name == name);
        }

        [Fact]
        public void InfoDialogHasMessageAndOk()
        {
            using (Form form = MessageDialog.Build("Pengu Loader is installed.", MessageKind.Info, confirm: false, owned: true))
            {
                Assert.Equal("Pengu Loader is installed.", Named<Label>(form, "dialog-message").Text);
                Button ok = Named<Button>(form, "dialog-ok");
                Assert.Equal("OK", ok.Text);
                Assert.Same(ok, form.AcceptButton);
                Assert.Same(ok, form.CancelButton);
                Assert.DoesNotContain(All(form), c => c.Name == "dialog-yes" || c.Name == "dialog-no");
            }
        }

        [Fact]
        public void DialogTextMatchesTheWindow()
        {
            using (Form form = MessageDialog.Build("Pengu Loader is installed.", MessageKind.Info, confirm: false, owned: true))
                Assert.Equal(10.5F, form.Font.SizeInPoints);
        }

        [Fact]
        public void ConfirmDialogEscMeansNo()
        {
            using (Form form = MessageDialog.Build("Move Lobby Buddy to the Recycle Bin?", MessageKind.Info, confirm: true, owned: true))
            {
                Button yes = Named<Button>(form, "dialog-yes");
                Button no = Named<Button>(form, "dialog-no");
                Assert.Equal("Yes", yes.Text);
                Assert.Equal("No", no.Text);
                Assert.Same(yes, form.AcceptButton);
                Assert.Same(no, form.CancelButton);
                Assert.Equal(DialogResult.Yes, yes.DialogResult);
                Assert.Equal(DialogResult.No, no.DialogResult);
            }
        }

        [Fact]
        public void DialogsUseTheTheme()
        {
            using (Form form = MessageDialog.Build("x", MessageKind.Warning, confirm: false, owned: false))
            {
                Assert.Equal(Theme.Panel, form.BackColor);
                Assert.Equal(Theme.Text, Named<Label>(form, "dialog-message").ForeColor);
                Assert.Same(AppIcon.Shared, form.Icon);
                Assert.Equal("Leagueforge", form.Text);
                Assert.All(All(form).OfType<Button>(), b => Assert.IsType<ThemedButton>(b));
            }
        }

        [Fact]
        public void WarningDialogShowsTheWarningMark()
        {
            using (Form warning = MessageDialog.Build("x", MessageKind.Warning, confirm: false, owned: true))
                Assert.Single(All(warning), c => c.Name == "dialog-mark");
            using (Form info = MessageDialog.Build("x", MessageKind.Info, confirm: false, owned: true))
                Assert.DoesNotContain(All(info), c => c.Name == "dialog-mark");
        }

        [Fact]
        public void PromptUsesTheThemeAndAPrimaryAction()
        {
            using (Form form = Prompt.Build("Close the League client first.", "Retry", owned: true))
            {
                Assert.Equal(Theme.Panel, form.BackColor);
                Assert.Equal(ButtonKind.Primary, Named<ThemedButton>(form, "prompt-action").Kind);
                Assert.Equal(ButtonKind.Plain, Named<ThemedButton>(form, "prompt-cancel").Kind);
                Assert.Equal(Theme.Text, Named<Label>(form, "prompt-message").ForeColor);
            }
        }

        [Fact]
        public void LongMessagesWrap()
        {
            string text = string.Join(" ", Enumerable.Repeat("Installing Pengu Loader failed at a step.", 20));
            using (Form form = MessageDialog.Build(text, MessageKind.Warning, confirm: false, owned: true))
            {
                Label message = Named<Label>(form, "dialog-message");
                Assert.True(message.MaximumSize.Width > 0, "the message must have a wrapping width");
                Assert.True(message.PreferredSize.Width <= message.MaximumSize.Width);
            }
        }
    }
}
