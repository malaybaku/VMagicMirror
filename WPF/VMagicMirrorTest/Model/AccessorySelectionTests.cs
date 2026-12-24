using NUnit.Framework;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Data;

namespace Baku.VMagicMirrorConfig.Test
{
    public class AccessorySelectionTests
    {
        [Test]
        [Apartment(ApartmentState.STA)]
        public void AccessorySelectionMatchesCaseInsensitivelyAndWritesOriginalName()
        {
            var id = new RProperty<string>("HAT.png");
            var names = new[] { new ViewModel.AccessoryItemNameViewModel("Hat.PNG", "Hat"),
                new ViewModel.AccessoryItemNameViewModel("Blink>", "Blink") };
            var combo = new ComboBox { ItemsSource = names, SelectedValuePath = "SelectionKey" };
            combo.SetBinding(ComboBox.SelectedValueProperty, new Binding("Value")
            {
                Source = id, Converter = ViewModel.AccessorySelectionConverter.Instance,
            });
            Assert.That(combo.SelectedItem, Is.SameAs(names[0]));
            Assert.That(id.Value, Is.EqualTo("HAT.png"));
            combo.SelectedIndex = 1;
            Assert.That(id.Value, Is.EqualTo("Blink>"));
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void ClearingHotKeyComboSelectionNeverWritesNull()
        {
            var action = new HotKeyActionContent(HotKeyActions.ToggleAccessory, 0, "hat.PNG");
            var editor = new ViewModel.HotKeyEditItemViewModel(HotKeyRegisterItem.Empty() with { ActionContent = action });
            var actions = new System.Collections.ObjectModel.ObservableCollection<HotKeyActionContent>
            {
                HotKeyActionContent.Empty(), action with { ArgString = "Hat.png" },
            };
            var combo = new ComboBox { ItemsSource = actions };
            combo.SetBinding(ComboBox.SelectedValueProperty, new Binding("ActionContent.Value") { Source = editor });
            Assert.That(combo.SelectedIndex, Is.EqualTo(1));
            HotKeyActionContent updated = null;
            editor.UpdateItemRequested += change => updated = change.item.ActionContent;
            actions.RemoveAt(1);
            Assert.That(updated, Is.EqualTo(HotKeyActionContent.Empty()));
            Assert.That(editor.ActionContent.Value, Is.EqualTo(updated));
        }

        [Test]
        public void OnlyAccessoryActionsIgnoreCaseInHotKeyArguments()
        {
            var saved = new HotKeyActionContent(HotKeyActions.ToggleAccessory, 0, "Hat.png");
            var installed = saved with { ArgString = "hat.PNG" };
            Assert.That(saved, Is.EqualTo(installed));
            Assert.That(saved.GetHashCode(), Is.EqualTo(installed.GetHashCode()));
            Assert.That(saved with { Action = HotKeyActions.CallWtm },
                Is.Not.EqualTo(installed with { Action = HotKeyActions.CallWtm }));
        }
    }
}
