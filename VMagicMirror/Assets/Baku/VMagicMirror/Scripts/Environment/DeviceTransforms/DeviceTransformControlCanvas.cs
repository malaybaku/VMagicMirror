using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baku.VMagicMirror
{
    /// <summary> キーボードやマウスパッドの位置をユーザーが自由に編集できるようにするために表示するCanvasのUI層 </summary>
    public class DeviceTransformControlCanvas : MonoBehaviour
    {
        [SerializeField] private Canvas canvas = null;
        [SerializeField] private Toggle translateModeToggle = null;
        [SerializeField] private Toggle rotationModeToggle = null;
        [SerializeField] private Toggle scaleModeToggle = null;
        [SerializeField] private Toggle localCoordinateToggle = null;
        [SerializeField] private Toggle worldCoordinateToggle = null;
        [SerializeField] private Slider gamepadModelScaleSlider = null;
 
        [SerializeField] private UiTextDictionarySet dictionaries = null;
        [SerializeField] private UiFontSet fonts = null;
        [SerializeField] private TMP_Text controlModeLabel = null;
        [SerializeField] private TMP_Text positionLabel = null;
        [SerializeField] private TMP_Text rotationLabel = null;
        [SerializeField] private TMP_Text scaleLabel = null;
        [SerializeField] private TMP_Text coordinateLabel = null;
        [SerializeField] private TMP_Text localLabel = null;
        [SerializeField] private TMP_Text worldLabel = null;
        [SerializeField] private TMP_Text gamepadScaleLabel = null;

        //NOTE: こういう設計なのは、もともとreceiverが直にUIを触る挙動だったのを地続きで遅延初期化するようにいじくったため。
        public void Connect(DeviceTransformController controller, LanguageSettingRepository language)
        {
            language.Language.Subscribe(name =>
            {
                var texts = dictionaries.ForLanguage(name);
                fonts.Apply(this, name);
                controlModeLabel.text = texts[UiTextKeys.Layout.ControlMode];
                positionLabel.text = texts[UiTextKeys.Layout.Position];
                rotationLabel.text = texts[UiTextKeys.Layout.Rotation];
                scaleLabel.text = texts[UiTextKeys.Layout.Scale];
                coordinateLabel.text = texts[UiTextKeys.Layout.Coordinate];
                localLabel.text = texts[UiTextKeys.Layout.Local];
                worldLabel.text = texts[UiTextKeys.Layout.World];
                gamepadScaleLabel.text = texts[UiTextKeys.Layout.GamepadScale];
            }).AddTo(this);

            controller.RawCanvas = canvas;
            controller.GamepadModelScaleSlider = gamepadModelScaleSlider;
            gamepadModelScaleSlider.onValueChanged.AddListener(controller.GamepadScaleChanged);
            localCoordinateToggle.onValueChanged.AddListener(controller.EnableLocalCoordinate);
            worldCoordinateToggle.onValueChanged.AddListener(controller.EnableWorldCoordinate);
            translateModeToggle.onValueChanged.AddListener(controller.EnableTranslateMode);
            rotationModeToggle.onValueChanged.AddListener(controller.EnableRotateMode);
            scaleModeToggle.onValueChanged.AddListener(controller.EnableScaleMode);
        }
    }
}
