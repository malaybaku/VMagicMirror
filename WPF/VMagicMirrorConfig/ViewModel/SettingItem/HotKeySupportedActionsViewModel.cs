using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace Baku.VMagicMirrorConfig.ViewModel
{
    //このインスタンスはアプリケーションで1回作ったらずっと使い回してもよい(使い回さなくてもよい)
    public class HotKeySupportedActionsViewModel : ViewModelBase
    {
        private readonly static HotKeySupportedActionViewModel[] ConstAvailableHotKeyActions;

        //NOTE: シングルトンにしてるのはインスタンス数を抑えるため、および
        //モデルのイベント購読の方式的にインスタンス生成がかさむとメモリリークしてしまうので、それを避けるため
        private static HotKeySupportedActionsViewModel? _instance;
        public static HotKeySupportedActionsViewModel Instance => 
            _instance ??= new HotKeySupportedActionsViewModel();

        public static ReadOnlyObservableCollection<HotKeySupportedActionViewModel> InstanceItems
            => Instance.Items;

        static HotKeySupportedActionsViewModel()
        {
            const int WtmActionOffset = 21;
            ConstAvailableHotKeyActions = new HotKeySupportedActionViewModel[WtmActionOffset + 40];
            ConstAvailableHotKeyActions[0] = new(new(HotKeyActions.None, 0, ""));
            ConstAvailableHotKeyActions[1] = new(new(HotKeyActions.SetCamera, 1, ""));
            ConstAvailableHotKeyActions[2] = new(new(HotKeyActions.SetCamera, 2, ""));
            ConstAvailableHotKeyActions[3] = new(new(HotKeyActions.SetCamera, 3, ""));
            ConstAvailableHotKeyActions[4] = new(new(HotKeyActions.SetBodyMotionStyle, (int)HotKeyActionBodyMotionStyle.Default, ""));
            ConstAvailableHotKeyActions[5] = new(new(HotKeyActions.SetBodyMotionStyle, (int)HotKeyActionBodyMotionStyle.AlwaysHandDown, ""));
            ConstAvailableHotKeyActions[6] = new(new(HotKeyActions.SetBodyMotionStyle, (int)HotKeyActionBodyMotionStyle.GameInputLocomotion, ""));

            ConstAvailableHotKeyActions[7] = new(new(HotKeyActions.ToggleVMCPReceiveActive, 0, ""));
            ConstAvailableHotKeyActions[8] = new(new(HotKeyActions.ToggleKeyboardVisibility, 0, ""));
            ConstAvailableHotKeyActions[9] = new(new(HotKeyActions.TogglePenVisibility, 0, ""));
            ConstAvailableHotKeyActions[10] = new(new(HotKeyActions.ToggleGamepadVisibility, 0, ""));
            ConstAvailableHotKeyActions[11] = new(new(HotKeyActions.ToggleShadowVisibility, 0, ""));
            ConstAvailableHotKeyActions[12] = new(new(HotKeyActions.ToggleOutlineVisibility, 0, ""));
            ConstAvailableHotKeyActions[13] = new(new(HotKeyActions.ToggleWindVisibility, 0, ""));

            ConstAvailableHotKeyActions[14] = new(new(HotKeyActions.EnableHandTracking, 0, ""));
            ConstAvailableHotKeyActions[15] = new(new(HotKeyActions.DisableHandTracking, 0, ""));
            ConstAvailableHotKeyActions[16] = new(new(HotKeyActions.ToggleHandTracking, 0, ""));

            ConstAvailableHotKeyActions[17] = new(new(HotKeyActions.SetKeyMouseMotion, (int)HotKeyActionKeyMouseMotionStyle.Default, ""));
            ConstAvailableHotKeyActions[18] = new(new(HotKeyActions.SetKeyMouseMotion, (int)HotKeyActionKeyMouseMotionStyle.PresentationMode, ""));
            ConstAvailableHotKeyActions[19] = new(new(HotKeyActions.SetKeyMouseMotion, (int)HotKeyActionKeyMouseMotionStyle.PenTablet, ""));
            ConstAvailableHotKeyActions[20] = new(new(HotKeyActions.SetKeyMouseMotion, (int)HotKeyActionKeyMouseMotionStyle.None, ""));

            for (var i = 0; i < 40; i++)
            {
                ConstAvailableHotKeyActions[WtmActionOffset + i] = new(new(HotKeyActions.CallWtm, i + 1, ""));
            }
        }

        private HotKeySupportedActionsViewModel() : this(
            ModelResolver.Instance.Resolve<AccessorySettingModel>()
            )
        {
        }

        private HotKeySupportedActionsViewModel(AccessorySettingModel accessorySetting)
        {
            _accessorySetting = accessorySetting;

            Items = new (_items);            
            foreach(var item in ConstAvailableHotKeyActions)
            {
                _items.Add(item);
            }

            if (!IsInDesignMode)
            {
                accessorySetting.ItemUpdated += UpdateDisplayName;
                accessorySetting.ItemNameMaybeChanged += UpdateDisplayName;
                accessorySetting.ItemRefreshed += RefreshItems;
                accessorySetting.ItemReloaded += RefreshItems;
                RefreshItems();
            }
        }

        private AccessorySettingModel _accessorySetting;

        private readonly ObservableCollection<HotKeySupportedActionViewModel> _items = new();
        public ReadOnlyObservableCollection<HotKeySupportedActionViewModel> Items { get; }

        private void UpdateDisplayName(AccessoryItemSetting accessoryItem)
        {
            foreach(var item in _items)
            {
                item.UpdateAccessoryDisplayName(accessoryItem);
            }
        }

        private void RefreshItems()
        {
            // 残った候補の選択が解除されないよう、消えたFileIdだけを先に取り除く。
            var ids = _accessorySetting.Items.Items.Select(i => i.FileId).ToHashSet(AccessoryFile.FileIdComparer);
            for (var i = _items.Count - 1; i >= ConstAvailableHotKeyActions.Length; i--)
            {
                if (!ids.Contains(_items[i].Content.ArgString))
                {
                    _items[i].Dispose();
                    _items.RemoveAt(i);
                }
            }

            //Constなアクションの次に、設定ファイルにあるのと同じ順のアクセサリの項目を並べる
            for (var i = 0; i < _accessorySetting.Items.Items.Length; i++)
            {
                var accessory = _accessorySetting.Items.Items[i];

                var vm = _items
                    .Skip(ConstAvailableHotKeyActions.Length)
                    .FirstOrDefault(item => AccessoryFile.FileIdComparer.Equals(item.Content.ArgString, accessory.FileId));

                if (vm == null)
                {
                    vm = new HotKeySupportedActionViewModel(
                        new HotKeyActionContent(HotKeyActions.ToggleAccessory, 0, accessory.FileId), 
                        _accessorySetting
                        );
                    _items.Insert(i + ConstAvailableHotKeyActions.Length, vm);
                }
                else
                {
                    var index = _items.IndexOf(vm);
                    if (index != i + ConstAvailableHotKeyActions.Length)
                    {
                        _items.Move(index, i + ConstAvailableHotKeyActions.Length);
                    }
                    //既存アイテムでも名前の扱いが変更してる可能性があるのでチェック
                    vm.UpdateAccessoryDisplayName(accessory);
                }
            }
        }
    }

    public class HotKeySupportedActionViewModel : ViewModelBase, IDisposable
    {
        private const string DisplayNameKeyPrefix = "Hotkey_Action_";
        private const string None = DisplayNameKeyPrefix + "None";
        private const string SetCameraFormat = DisplayNameKeyPrefix + "SetCamera_Format";
        private const string CallWtmFormat = DisplayNameKeyPrefix + "CallWtm_Format";
        private const string ToggleAccessoryFormat = DisplayNameKeyPrefix + "ToggleAccessory_Format";
        private const string SetBodyMotionStylePrefix = DisplayNameKeyPrefix + "SetBodyMotionStyle_";
        private const string SetKeyMouseMotionStylePrefix = DisplayNameKeyPrefix + "SetKeyMouseMotionStyle_";

        //NOTE: カメラの指定 / Wtmの呼び出し用のインスタンスでは第二引数をnullにしてもよい
        internal HotKeySupportedActionViewModel(HotKeyActionContent content, AccessorySettingModel? accessorySetting = null)
        {
            Content = content;
            _accessorySetting = accessorySetting;
            LanguageSelector.Instance.LanguageChanged += UpdateDisplayContent;
            UpdateDisplayContent();
        }

        private readonly AccessorySettingModel? _accessorySetting;

        public void Dispose() => LanguageSelector.Instance.LanguageChanged -= UpdateDisplayContent;

        public HotKeyActionContent Content { get; }

        private string _displayName = "";
        public string DisplayName
        {
            get => _displayName;
            private set => SetValue(ref _displayName, value);
        }

        public void UpdateAccessoryDisplayName(AccessoryItemSetting item)
        {
            if (Content.Action == HotKeyActions.ToggleAccessory && 
                AccessoryFile.FileIdComparer.Equals(Content.ArgString, item.FileId))
            {
                UpdateDisplayContent();
            }
        }

        private void UpdateDisplayContent()
        {
            switch (Content.Action)
            {
                case HotKeyActions.SetCamera:
                    DisplayName = string.Format(
                        LocalizedString.GetString(SetCameraFormat),
                        Content.ArgNumber
                    );
                    break;
                case HotKeyActions.SetBodyMotionStyle:
                    var suffix = Content.ArgNumber switch
                    {
                        (int)HotKeyActionBodyMotionStyle.Default => "Default",
                        (int)HotKeyActionBodyMotionStyle.AlwaysHandDown => "AlwaysHandDown",
                        (int)HotKeyActionBodyMotionStyle.GameInputLocomotion => "GameInputLocomotion",
                        _ => "Unknown",
                    };
                    DisplayName = LocalizedString.GetString(SetBodyMotionStylePrefix + suffix);
                    break;
                case HotKeyActions.CallWtm:
                    DisplayName = string.Format(
                        LocalizedString.GetString(CallWtmFormat),
                        Content.ArgNumber
                    );
                    break;
                case HotKeyActions.ToggleAccessory:
                    var accessoryDisplayName = "(unknown)";
 
                    if (_accessorySetting == null)
                    {
                        LogOutput.Instance.Write(new InvalidOperationException("Tried to refer accessory settings, but failed"));
                    }
                    else
                    {
                        var accessoryItem = _accessorySetting.Items.Items.FirstOrDefault(i => AccessoryFile.FileIdComparer.Equals(i.FileId, Content.ArgString));
                        if (accessoryItem != null)
                        {
                            accessoryDisplayName = accessoryItem.Name;
                        }
                        else
                        {
                            accessoryDisplayName = "(missing: " + Content.ArgString + ")";
                        }
                    }

                    DisplayName = string.Format(
                        LocalizedString.GetString(ToggleAccessoryFormat),
                        accessoryDisplayName
                    );
                    break;

                case HotKeyActions.ToggleVMCPReceiveActive:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleVMCPReceiveActive));
                    break;
                case HotKeyActions.ToggleKeyboardVisibility:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleKeyboardVisibility));
                    break;
                case HotKeyActions.TogglePenVisibility:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.TogglePenVisibility));
                    break;
                case HotKeyActions.ToggleGamepadVisibility:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleGamepadVisibility));
                    break;
                case HotKeyActions.ToggleShadowVisibility:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleShadowVisibility));
                    break;
                case HotKeyActions.ToggleOutlineVisibility:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleOutlineVisibility));
                    break;
                case HotKeyActions.ToggleWindVisibility:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleWindVisibility));
                    break;
                case HotKeyActions.EnableHandTracking:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.EnableHandTracking));
                    break;
                case HotKeyActions.DisableHandTracking:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.DisableHandTracking));
                    break;
                case HotKeyActions.ToggleHandTracking:
                    DisplayName = LocalizedString.GetString(DisplayNameKeyPrefix + nameof(HotKeyActions.ToggleHandTracking));
                    break;
                case HotKeyActions.SetKeyMouseMotion:
                    var kmSuffix = Content.ArgNumber switch
                    {
                        (int)HotKeyActionKeyMouseMotionStyle.Default => "Default",
                        (int)HotKeyActionKeyMouseMotionStyle.PresentationMode => "PresentationMode",
                        (int)HotKeyActionKeyMouseMotionStyle.PenTablet => "PenTablet",
                        (int)HotKeyActionKeyMouseMotionStyle.None => "None",
                        _ => "Unknown",
                    };
                    DisplayName = LocalizedString.GetString(SetKeyMouseMotionStylePrefix + kmSuffix);
                    break;
                case HotKeyActions.None:
                default:
                    DisplayName = LocalizedString.GetString(None);
                    break;
            }
        }
    }
}
