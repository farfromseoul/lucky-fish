using System.IO;
using DeepCast.Art;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeepCast.EditorTools
{
    /// <summary>
    /// 에디터 메뉴 Tools > Deep Cast.
    /// 1) 씬 만들기: 셰이더 템플릿 재질(빌드에서 셰이더가 빠지지 않게) + 후처리 볼륨이 든 게임 씬 + Build Settings 첫 씬.
    /// 2) iOS 권장 설정: 세로 고정, iOS 17, 무음 스위치 존중.
    /// 3) iOS 빌드: Xcode 프로젝트 내보내기 (CoreHaptics 링크는 빌드 후 처리기가 자동으로).
    /// </summary>
    public static class DeepCastSetup
    {
        const string Root = "Assets/DeepCast";
        const string MatDir = Root + "/Resources/DCMaterials";
        const string ScenePath = Root + "/Scenes/DeepCast.unity";
        const string ProfilePath = Root + "/Settings/DeepCastPostFX.asset";
        const string IconPath = Root + "/Icons/DeepCast-AppIcon-1024.png";
        const string IosBuildDir = "Builds/iOS";
        const string BundleId = "com.luckyfish.DeepCast";
        const string TeamId = "5MX986YND9"; // Penguin Dash와 같은 무료 Apple ID 개발 팀

        [MenuItem("Tools/Deep Cast/1. 씬 만들기 (재질 + 게임 씬)")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Settings");
            Directory.CreateDirectory(Root + "/Resources/Audio/SFX");
            Directory.CreateDirectory(Root + "/Resources/Audio/BGM");

            for (int i = 0; i < Mats.TemplateNames.Length; i++)
            {
                var sh = Shader.Find(Mats.ShaderNames[i]);
                if (sh == null) { Debug.LogError("[DeepCast] 셰이더가 없습니다: " + Mats.ShaderNames[i] + " (Shaders 폴더 컴파일 오류 확인)"); continue; }
                string path = MatDir + "/" + Mats.TemplateNames[i] + ".mat";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(new Material(sh), path);
            }
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("DeepCast").AddComponent<DeepCastGame>();

            // 후처리 볼륨은 씬 에셋으로 둔다 (런타임에만 만들면 iOS 빌드에서 UberPost 셰이더가 빠질 수 있음).
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.7f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            profile.Add<Vignette>(true).intensity.Override(0.28f);
            foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            // 안개·하늘·조명은 전부 Deep Cast 셰이더가 전역 값(_DC*)으로 직접 계산하므로 Unity 안개는 끈다.
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.3f, 0.35f);

            var vol = new GameObject("DeepCast PostFX").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            EditorSceneManager.SaveScene(scene, ScenePath);

            var scenes = EditorBuildSettings.scenes;
            bool listed = false;
            foreach (var s in scenes) if (s.path == ScenePath) listed = true;
            if (!listed)
            {
                var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
                foreach (var s in scenes) { s.enabled = false; list.Add(s); }
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("[DeepCast] 씬 생성 완료: " + ScenePath + " — Play로 실행 (마우스 드래그·클릭, Space = 탭/감기, A·D = 기울이기)");
        }

        [MenuItem("Tools/Deep Cast/2. iOS 권장 설정 적용 (빌드 설정 변경)")]
        public static void ApplyIosSettings()
        {
            bool ok = EditorUtility.DisplayDialog("Deep Cast — iOS 권장 설정",
                "다음 Player Settings를 바꿉니다.\n\n" +
                "• 화면 방향: 세로(Portrait) 고정\n" +
                "• 최소 iOS 버전: 17.0\n" +
                "• Mute Other Audio Sources: 끔 (다른 앱 음악과 공존, 무음 스위치 존중)\n" +
                "• Prepare iOS for Recording: 끔\n" +
                "• 제품 이름: Deep Cast", "적용", "취소");
            if (!ok) return;
            ApplyIosSettingsSilently();
            Debug.Log("[DeepCast] iOS 권장 설정을 적용했습니다.");
        }

        static void ApplyIosSettingsSilently()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.iOS.targetOSVersionString = "17.0";
            PlayerSettings.muteOtherAudioSources = false;
            PlayerSettings.productName = "Deep Cast";
            PlayerSettings.companyName = "Lucky Fish";
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var prop = so.FindProperty("Prepare IOS For Recording");
            if (prop != null) { prop.boolValue = false; so.ApplyModifiedProperties(); }
            else Debug.LogWarning("[DeepCast] 'Prepare iOS for Recording' 항목을 찾지 못했습니다. Player Settings에서 꺼져 있는지 확인해 주세요.");
        }

        [MenuItem("Tools/Deep Cast/3. iOS 빌드 (Xcode 프로젝트 만들기)")]
        public static void BuildIos()
        {
            bool ok = EditorUtility.DisplayDialog("Deep Cast — iOS 빌드",
                "iOS용 Xcode 프로젝트를 만듭니다.\n\n" +
                "• 씬·재질을 다시 만들고 2번 iOS 권장 설정을 함께 적용\n" +
                "• Bundle ID: " + BundleId + "\n" +
                "• 서명: 자동, 팀 " + TeamId + "\n" +
                "• 출력: " + IosBuildDir, "빌드", "취소");
            if (!ok) return;
            DoBuildIos();
        }

        /// <summary>
        /// 배치 모드 빌드: 에디터를 닫은 상태에서
        /// Unity -batchmode -quit -projectPath &lt;DeepCast&gt; -buildTarget iOS -executeMethod DeepCast.EditorTools.DeepCastSetup.BuildIosBatch
        /// </summary>
        public static void BuildIosBatch()
        {
            var r = DoBuildIos();
            EditorApplication.Exit(r == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }

        internal static UnityEditor.Build.Reporting.BuildResult DoBuildIos()
        {
            CreateScene();
            ApplyIosSettingsSilently();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
            PlayerSettings.iOS.appleDeveloperTeamID = TeamId;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            else Debug.LogWarning("[DeepCast] 앱 아이콘이 없습니다: " + IconPath);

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
            Debug.Log("[DeepCast] iOS 빌드 결과: " + summary.result + " · 오류 " + summary.totalErrors + " · " + IosBuildDir);
            Directory.CreateDirectory(IosBuildDir);
            File.WriteAllText(IosBuildDir + "/dc_build_result.txt", summary.result.ToString());
            return summary.result;
        }

#if UNITY_IOS
        /// <summary>DeepCastNative.mm이 쓰는 CoreHaptics(연속 진동)를 UnityFramework에 약하게 링크.</summary>
        [PostProcessBuild(100)]
        public static void LinkCoreHaptics(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string projPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(path);
            var proj = new UnityEditor.iOS.Xcode.PBXProject();
            proj.ReadFromFile(projPath);
            string fw = proj.GetUnityFrameworkTargetGuid();
            proj.AddFrameworkToProject(fw, "CoreHaptics.framework", true);
            proj.WriteToFile(projPath);
        }
#endif
    }
}
