using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PenguinDash.EditorTools
{
    /// <summary>
    /// 에디터 메뉴 Tools > Penguin Dash.
    /// 1) 씬 만들기: 템플릿 재질(빌드에서 셰이더가 빠지지 않게) + 게임 씬 생성 + Build Settings 첫 씬 등록.
    /// 2) iOS 권장 설정 적용: 사람이 직접 눌러야 하는 빌드 설정 변경(무엇을 바꾸는지 로그로 출력).
    /// </summary>
    public static class PenguinDashSetup
    {
        const string Root = "Assets/PenguinDash";
        const string MatDir = Root + "/Resources/PDMaterials";
        const string ScenePath = Root + "/Scenes/PenguinDash.unity";

        [MenuItem("Tools/Penguin Dash/1. 씬 만들기 (재질 + 게임 씬)")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Resources/Audio/SFX");
            Directory.CreateDirectory(Root + "/Resources/Audio/BGM");

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var sprite = Shader.Find("Sprites/Default");
            if (lit == null)
            {
                EditorUtility.DisplayDialog("Penguin Dash", "URP Lit 셰이더를 찾지 못했습니다. 프로젝트를 'Universal 3D' 템플릿으로 만들었는지 확인해 주세요.", "확인");
                return;
            }
            SaveMat(new Material(lit), "PD_Lit");
            var emissive = new Material(lit);
            emissive.EnableKeyword("_EMISSION");
            emissive.SetColor("_EmissionColor", Color.white * 0.2f);
            emissive.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            SaveMat(emissive, "PD_LitEmissive");
            SaveMat(new Material(sprite), "PD_Sprite");
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("PenguinDash").AddComponent<PenguinDashGame>();

            // 후처리 볼륨을 씬 에셋으로 둔다. 런타임에만 만들면 iOS 빌드에서 URP가 후처리 셰이더(UberPost)를
            // "안 쓰는 것"으로 보고 빼 버려, 화면이 검게 나올 수 있다.
            string profilePath = Root + "/Settings/PenguinDashPostFX.asset";
            Directory.CreateDirectory(Root + "/Settings");
            AssetDatabase.DeleteAsset(profilePath);
            var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);
            var bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(true);
            bloom.intensity.Override(0.65f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.65f);
            profile.Add<UnityEngine.Rendering.Universal.Tonemapping>(true).mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.Neutral);
            profile.Add<UnityEngine.Rendering.Universal.Vignette>(true).intensity.Override(0.18f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            // 안개·주변광도 씬 설정으로 저장한다. 런타임에만 켜면 iOS 빌드가 안개용 셰이더 변형(FOG_LINEAR)을
            // 빼 버려, 안개를 켜는 순간 조명 받는 물체(펭귄·트랙·젤리)가 전부 안 그려진다.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 300f;
            RenderSettings.fogColor = new Color(0.91f, 0.945f, 1f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

            var volGo = new GameObject("PenguinDash PostFX");
            var vol = volGo.AddComponent<UnityEngine.Rendering.Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var s in scenes) if (s.path == ScenePath) listed = true;
            if (!listed)
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
                foreach (var s in scenes) { s.enabled = false; list.Add(s); } // 템플릿 샘플 씬은 빌드에서 제외
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("[PenguinDash] 씬 생성 완료: " + ScenePath + " — Play 버튼으로 실행하세요. (방향키/WASD/Space, 마우스 드래그)");
        }

        static void SaveMat(Material m, string name)
        {
            string path = MatDir + "/" + name + ".mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }

        [MenuItem("Tools/Penguin Dash/2. iOS 권장 설정 적용 (빌드 설정 변경)")]
        public static void ApplyIosSettings()
        {
            bool ok = EditorUtility.DisplayDialog("Penguin Dash — iOS 권장 설정",
                "다음 Player Settings를 바꿉니다.\n\n" +
                "• 화면 방향: 세로(Portrait) 고정\n" +
                "• 최소 iOS 버전: 17.0 (AGENTS.md)\n" +
                "• Mute Other Audio Sources: 끔 (다른 앱 음악과 공존, 무음 스위치 존중)\n" +
                "• Prepare iOS for Recording: 끔 (켜면 PlayAndRecord 세션이 되어 무음 스위치가 무시됨)\n" +
                "• Requires Persistent WiFi: 끔\n\n" +
                "Bundle Identifier와 서명 팀은 바꾸지 않습니다.", "적용", "취소");
            if (!ok) return;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.iOS.targetOSVersionString = "17.0";
            PlayerSettings.muteOtherAudioSources = false;
            PlayerSettings.productName = "Penguin Dash";
            SetPrepareForRecording(false);
            Debug.Log("[PenguinDash] iOS 권장 설정을 적용했습니다.");
        }

        /// <summary>"Prepare iOS for Recording"은 공개 API가 버전마다 달라 SerializedObject로 설정합니다(미확인: Unity 6.7에서 키 이름).</summary>
        static void SetPrepareForRecording(bool value)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("Prepare IOS For Recording");
            if (prop == null) { Debug.LogWarning("[PenguinDash] 'Prepare iOS for Recording' 항목을 찾지 못했습니다. Player Settings > iOS > Other Settings에서 꺼져 있는지 직접 확인해 주세요."); return; }
            prop.boolValue = value;
            so.ApplyModifiedProperties();
        }
    
        const string IosBuildDir = "Builds/iOS";
        const string BundleId = "com.luckyfish.PenguinDash3D";
        const string TeamId = "5MX986YND9"; // SpriteKit 버전과 같은 무료 Apple ID 개발 팀

        [MenuItem("Tools/Penguin Dash/3. iOS 빌드 (Xcode 프로젝트 만들기)")]
        public static void BuildIos()
        {
            bool ok = EditorUtility.DisplayDialog("Penguin Dash — iOS 빌드",
                "iOS용 Xcode 프로젝트를 만듭니다.\n\n" +
                "• 2번 iOS 권장 설정(세로 고정, iOS 17, 무음 스위치 존중)을 함께 적용\n" +
                "• Bundle ID: " + BundleId + "\n" +
                "• 서명: 자동, 팀 " + TeamId + " (SpriteKit 버전과 같은 무료 Apple ID)\n" +
                "• 출력: " + IosBuildDir + "\n\n" +
                "처음에는 iOS 플랫폼 전환 때문에 몇 분 걸립니다.", "빌드", "취소");
            if (!ok) return;

            CreateScene(); // 항상 최신 씬·재질·후처리 볼륨으로 다시 만든 뒤 빌드
            ApplyIosSettingsSilently();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
            PlayerSettings.iOS.appleDeveloperTeamID = TeamId;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            // 앱 아이콘: 프로젝트에서 고른 "젤리 꼭 안기" (Icons/PenguinDash-AppIcon-1024.png)
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icons/PenguinDash-AppIcon-1024.png");
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = IosBuildDir,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log("[PenguinDash] iOS 빌드 결과: " + summary.result + " · 오류 " + summary.totalErrors + " · " + IosBuildDir);
            File.WriteAllText(IosBuildDir + "/pd_build_result.txt", summary.result.ToString());
        }

        static void ApplyIosSettingsSilently()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.iOS.targetOSVersionString = "17.0";
            PlayerSettings.muteOtherAudioSources = false;
            PlayerSettings.productName = "Penguin Dash";
            SetPrepareForRecording(false);
        }
    }
}
