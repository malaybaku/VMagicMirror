namespace Baku.VMagicMirror
{
    // NOTE:
    // - ここのenumの値はWPF/Unityで実行時に揃ってることが必要 ≒ メッセージを追加定義した時点でWPF側はリビルドが必須。
    // - 値は永続化されず、アプリケーションの実行中にのみ使うので、途中に値を追加定義するぶんにはOK
    public enum VmmCommands : ushort
    {
        // NOTE: Queryに対する返信のCommandsは0扱いになる
        Unknown = 0,
        
        #region Query用のコマンドのID
        
        // Microphone
        CurrentMicrophoneDeviceName,
        MicrophoneDeviceNames,

        // Layout, Camera
        CurrentCameraPosition,
        
        // Web Camera
        CameraDeviceNames,
        
        // Image Quality
        GetQualitySettingsInfo,
        ApplyDefaultImageQuality,

        // Word to Motion / GameInput
        GetAvailableCustomMotionClipNames,
        
        #endregion 
        
        // ここから下はクエリではないID
        
        Language,

        // Input 
        //KeyDown,
        //MouseMoved,
        MouseButton,

        // Load VRM
        OpenVrmPreview,
        OpenVrm,
        CancelLoadVrm,
        RequestAutoAdjust,

        // Window
        Chromakey,
        WindowFrameVisibility,
        IgnoreMouse,
        TopMost,
        WindowDraggable,
        SetBackgroundImagePath,
        MoveWindow,
        ResetWindowSize,
        SetWholeWindowTransparencyLevel,
        SetAlphaValueOnTransparent,
        EnableCrop,
        // sizeとwidthは0~1000の値に量子化した値を送る(受信側は0.001倍して使うのが期待値)
        SetCropSize,
        SetCropBorderWidth,
        // SquareRateは%指定の整数値をそのまま送る
        SetCropSquareRate,
        SetCropBorderColor,
        //NOTE: 「GUIの初期読み込みが終了した」という、1回だけ呼ばれるタイプのやつ
        StartupEnded,

        // Motion

        // Motion, Enable
        
        // Motion, Hand
        LengthFromWristToTip,
        HandYOffsetBasic,
        HandYOffsetAfterKeyDown,

        // Motion, Arm
        EnableHidRandomTyping,
        EnableShoulderMotionModify,
        ShoulderRotationOffset, // 0.1deg刻みを表す整数値を受け取り、プラスで肩が上がってマイナスで下がる
        EnableTypingHandDownTimeout,
        SetWaistWidth,
        SetElbowCloseStrength,
        EnableFpsAssumedRightHand,
        PresentationArmRadiusMin,

        SetKeyboardAndMouseMotionMode,
        SetGamepadMotionMode,
        EnableCustomHandDownPose,
        SetHandDownModeCustomPose,
        ResetCustomHandDownPose,
            
        // Motion, Wait
        EnableWaitMotion,
        WaitMotionScale,
        WaitMotionPeriod,
        
        // Motion, Body
        EnableNoHandTrackMode,
        EnableGameInputLocomotionMode,
        EnableTwistBodyMotion,
        EnableBodyLeanZ,
        SetSpineAngleOffset, // 1deg刻みの値で、Spine ~ UpperChestに回転が分配される

        // Motion, Face
        EnableFaceTracking,
        SetCameraDeviceName,
        EnableHeadRotationBasedBlinkAdjust,
        EnableLipSyncBasedBlinkAdjust,
        EnableVoiceBasedMotion,
        // NOTE: HorizontalFlipControllerのみからこの値を参照すること (ゲーム入力モードの状態とかも踏まえて最終的な反転on/offを計算するため)
        DisableFaceTrackingHorizontalFlip,
        CalibrateFace,
        SetCalibrateFaceDataHighPower,

        FaceDefaultFun,
        FaceNeutralClip,
        FaceOffsetClip,
        EnableEyeMotionDuringClipApplied,
        DisableBlendShapeInterpolate,
        SetTrackingLostFaceSwitchSetting,

        // Motion, Face, WebCam
        EnableWebCamExpressionTracking,
        EnableWebCamApplyBlink,
        EnableWebCamApplyLipSync,
        EnableWebCamQuickMotion,
        SetWebCamMouseLookAtMode,

        SetWebCamEyeOpenBlinkValue,
        SetWebCamEyeCloseBlinkValue,
        SetEyeBlendShapePreviewActive,
        SetWebCamEyeApplySameBlinkBothEye,
        SetWebCamEyeApplyBlinkCorrectionToPerfectSync,

        // Motion, Mouth
        EnableLipSync,
        SetMicrophoneDeviceName,
        SetMicrophoneSensitivity,
        SetMicrophoneVolumeVisibility,
        AdjustLipSyncByVolume,

        // Motion, Eye
        SetUseAvatarEyeBoneMap,
        SetEyeBoneRotationScale,
        SetEyeBoneRotationScaleWithMap,

        // Motion, Image-based Hand
        EnableImageBasedHandTracking,
        EnableImageBasedElbowTracking,
        // NOTE: HorizontalFlipControllerのみからこの値を参照すること (ゲーム入力モードの状態とかも踏まえて最終的な反転on/offを計算するため)
        DisableHandTrackingHorizontalFlip,
        EnableSendHandTrackingResult,
        SetHandTrackingMotionScale,
        // +X: 手を体の横に広げる、+Y: 手を上げる
        SetHandTrackingOffsetX,
        SetHandTrackingOffsetY,
        // percentベースで、頭の姿勢によってハンドトラッキングのIK姿勢が連動する強さを指定する
        SetHandTrackingHeadPoseAdjustFactor,

        // Motion, GameInput
        UseGamepadForGameInput,
        UseKeyboardForGameInput,
        SetGamepadGameInputKeyAssign,
        SetKeyboardGameInputKeyAssign,
        SetGameInputLocomotionStyle,
        EnableAlwaysRunGameInput,
        EnableWasdMoveGameInput,
        EnableArrowKeyMoveGameInput,
        UseShiftRunGameInput,
        UseSpaceJumpGameInput,
        UseMouseMoveForLookAroundGameInput,

        // Layout, camera
        SetCustomCameraPosition,
        QuickLoadViewPoint,
        EnableFreeCameraMode,
        ResetCameraPosition,
        CameraFov,

        // Layout, device layouts
        HideUnusedDevices,
        SetDeviceLayout,
        ResetDeviceLayout,
        
        // Layout, HID (keyboard and mousepad)
        HidVisibility,
        SetPenVisibility,
        SetKeyboardTypingEffectType,
        EnableDeviceFreeLayout,
        
        // Layout, MIDI Controller
        MidiControllerVisibility,
        EnableMidiRead,

        // Layout, Gamepad
        EnableGamepad,
        PreferDirectInputGamepad,

        GamepadVisibility,

        GamepadLeanMode,
        GamepadLeanReverseHorizontal,
        GamepadLeanReverseVertical,

        // Image Quality
        SetImageQuality,
        SetAntiAliasStyle,
        SetTargetFramerate,
        // NOTE: 「画質が高いときでもHDR Offにする」という指定で、デフォルトがfalseになるためにこの命名となる
        SetDisableHdrAlways, 

        // Lighting 
        //NOTE: フレームリダクションはモーションよりはエフェクトかな～という事でこっち。
        UseFrameReductionEffect,

        LightIntensity,
        LightColor,
        LightYaw,
        LightPitch,
        UseDesktopLightAdjust,

        ShadowEnable,
        ShadowColor,
        ShadowBlur,
        ShadowIntensity,
        ShadowYaw,
        ShadowPitch,
        ShadowDepthOffset,
        FixedShadowAlwaysEnable,
        FixedShadowWhenLocomotionActiveEnable,

        BloomEnable,
        BloomIntensity,
        BloomThreshold,
        BloomColor,

        AmbientOcclusionEnable,
        AmbientOcclusionIntensity,
        AmbientOcclusionColor,

        OutlineEffectEnable,
        OutlineEffectThickness,
        OutlineEffectColor,
        OutlineEffectHighQualityMode,

        SetRimEnabled,
        SetRimIntensity,
        SetRimAngle,
        SetRimThickness,
        SetRimColor,
        SetRimColorHdrIntensity,

        ShowEffectDuringHandTracking,

        WindEnable,
        WindStrength,
        WindInterval,
        WindYaw,
        
        // Word to Motion
        ReloadMotionRequests,

        PlayWordToMotionItem,
        EnableWordToMotionPreview,
        SendWordToMotionPreviewInfo,

        SetDeviceTypeToStartWordToMotion,

        RequestCustomMotionDoctor,

        LoadMidiNoteToMotionMap,
        RequireMidiNoteOnMessage,

        // Screenshot
        TakeScreenshot,
        OpenScreenshotFolder,
        
        // External Tracker
        ExTrackerEnable,
        ExTrackerEnableLipSync,
        ExTrackerEnablePerfectSync,
        ExTrackerCalibrate,
        ExTrackerSetCalibrateData,
        ExTrackerSetSource,
        /// <summary> 今のとこ使ってません (アプリ固有設定をいちいち記憶しない設計なので) </summary>
        ExTrackerSetApplicationValue,
        ExTrackerSetFaceSwitchSetting,
        
        // Accessory
        SetSingleAccessoryLayout,
        SetAccessoryLayout,
        RequestResetAllAccessoryLayout,
        RequestResetAccessoryLayout,
        ReloadAccessoryFiles,
        
        // External Video Sharing
        EnableSpoutOutput,
        SetSpoutOutputResolution,
        
        // VMCP (recv)
        EnableVMCP,
        SetVMCPSources,
        EnableVMCPPoseLerp,
        EnableVMCPUpperBodyAdditionalMove,

        // VMCP (send)
        EnableVMCPSend,
        SetVMCPSendSettings,
        ShowEffectDuringVMCPSendEnabled,
        
        // Buddy
        BuddySetInteractionApiEnabled,
        BuddySetSyncShadowEnabled,
        BuddyEnable,
        BuddyDisable,
        BuddyRefreshData,
        BuddySetProperty,
        BuddyInvokeAction,

        // Buddy (開発者モード)
        BuddySetDeveloperModeActive,
        BuddySetDeveloperModeLogLevel,
        
        // VRoidHub
        OpenVRoidSdkUi,
        RequestLoadVRoidWithId,
        
        // Debug
        DebugSendLargeData,

        // MediaPipe tracking compatibility option
        EnableAlwaysUseSingleMediaPipeTask,
        
        // Perfect Sync compatibility options (append to preserve existing command IDs)
        SetPerfectSyncExpressionCaseSensitive,
        SetPerfectSyncUseMeshBlendShapes,

        SetTwistBodyMotionStrength,

        OpenEmbeddedAvatar,

        // Unused: 取りうるコマンドIDの最大値が分かるように定義している
        LastCommandId,
    }
}

