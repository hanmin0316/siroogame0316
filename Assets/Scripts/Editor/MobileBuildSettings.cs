using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace IdleGacha.EditorTools
{
    /// <summary>
    /// 폰(안드로이드) 빌드 설정을 한 번에 맞춰 줘요. 위쪽 메뉴 "IdleGacha → 폰 빌드".
    ///
    /// 이 저장소에는 ProjectSettings 폴더가 없어서, 프로젝트를 처음 열면 유니티 기본값(com.DefaultCompany...)으로 시작해요.
    /// 그래서 처음 열 때 한 번은 자동으로 아래 값을 넣고, 그 뒤로는 메뉴를 눌렀을 때만 다시 넣어요.
    ///
    /// 앱 이름·패키지 id 를 바꾸려면 아래 AppName / PackageId 만 고치고 "폰 빌드 → 1. 설정 적용" 을 누르면 돼요.
    /// ⚠️ 패키지 id 는 구글 플레이에 한 번 올리면 영영 못 바꿔요.
    /// </summary>
    [InitializeOnLoad]
    public static class MobileBuildSettings
    {
        // ---------- 여기만 고치면 돼요 ----------
        public const string AppName = "뚝딱원정대";                 // 폰 홈 화면에 보이는 이름 (스토어 제목 "뚝딱원정대 : 방치형 RPG" 은 플레이 콘솔에 적어요)
        public const string CompanyName = "siroogame";
        public const string PackageId = "com.siroogame.ttukttak";  // 확정 (구글 플레이에 올리면 못 바꿔요)
        public const string Version = "0.1.0";                     // 사람이 보는 버전
        public const int VersionCode = 1;                          // 플레이 스토어에 올릴 때마다 1씩 올려야 해요

        // 구글 플레이 규칙 (2026년 8월 31일부터 새 앱·업데이트는 Android 16 = API 36 이상을 목표로 해야 해요)
        const int TargetApi = 36;
        const AndroidSdkVersions MinApi = (AndroidSdkVersions)26; // Android 8.0 이상 (2017년 이후 폰). 최신 Unity 6 는 26 아래를 받지 않아요

        const string IconFolder = "Assets/AppIcon";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string BuildFolder = "Builds";

        static readonly NamedBuildTarget Android = NamedBuildTarget.Android;

        static MobileBuildSettings()
        {
            // 프로젝트를 처음 열었을 때(아직 유니티 기본 패키지 id 일 때)만 자동으로 넣어요.
            EditorApplication.delayCall += () =>
            {
                string id = PlayerSettings.GetApplicationIdentifier(Android);
                if (string.IsNullOrEmpty(id) || id.StartsWith("com.DefaultCompany") || id.StartsWith("com.Company"))
                {
                    Apply(false);
                    Debug.Log("[폰 빌드] 처음이라 앱 이름·아이콘·안드로이드 설정을 자동으로 넣었어요. (IdleGacha → 폰 빌드)");
                }
            };
        }

        // ---------- 메뉴 ----------

        [MenuItem("IdleGacha/폰 빌드/1. 설정 적용 (앱 이름·아이콘·안드로이드)", priority = 200)]
        static void ApplyMenu()
        {
            Apply(true);
            EditorUtility.DisplayDialog("폰 빌드 설정",
                "설정을 넣었어요.\n\n" +
                "앱 이름: " + AppName + "\n패키지 id: " + PackageId + "\n버전: " + Version + " (" + VersionCode + ")\n" +
                "Android " + MinApiLabel() + " 이상 · 목표 API " + TargetApi + " · IL2CPP · ARM64 · 세로 화면" +
                VersionWarning(), "확인");
        }

        [MenuItem("IdleGacha/폰 빌드/2. 테스트용 APK 만들기 (폰에 바로 설치)", priority = 201)]
        static void BuildTestApk() => Build(false, true);

        [MenuItem("IdleGacha/폰 빌드/3. 스토어용 AAB 만들기 (구글 플레이 업로드)", priority = 202)]
        static void BuildStoreAab()
        {
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            {
                EditorUtility.DisplayDialog("업로드 키가 없어요",
                    "구글 플레이에 올리려면 업로드 키(keystore)로 서명해야 해요.\n\n" +
                    "Edit → Project Settings → Player → Android → Publishing Settings → Keystore Manager 에서\n" +
                    "Create New → Anywhere 로 만들고 비밀번호를 넣어 주세요.\n\n" +
                    "키 파일과 비밀번호는 저장소에 올리지 말고 따로 안전하게 보관하세요 (잃어버리면 업데이트를 못 올려요).",
                    "확인");
                return;
            }
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            {
                EditorUtility.DisplayDialog("비밀번호를 넣어 주세요",
                    "유니티는 키 비밀번호를 저장하지 않아요. 에디터를 켤 때마다\n" +
                    "Player → Android → Publishing Settings 에서 Keystore 비밀번호와 Alias 비밀번호를 다시 넣어야 해요.",
                    "확인");
                return;
            }
            Build(true, false);
        }

        [MenuItem("IdleGacha/폰 빌드/4. 성능 측정용 APK (프로파일러 연결)", priority = 203)]
        static void BuildProfilingApk() => Build(false, true, profiler: true);

        // ---------- 설정 ----------

        public static void Apply(bool reimportArt)
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = AppName;
            PlayerSettings.SetApplicationIdentifier(Android, PackageId);
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;

            // 64비트 필수 (구글 플레이). 요즘 폰은 거의 다 ARM64 라 32비트(ARMv7)는 빼서 용량을 줄여요.
            PlayerSettings.SetScriptingBackend(Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = MinApi;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)TargetApi;

            // 세로 화면 고정
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // 카메라 구멍(노치) 아래로 화면을 그리지 않아요. 위쪽 재화·버튼이 카메라에 가려지지 않게.
            PlayerSettings.Android.renderOutsideSafeArea = false;
            // 프레임 간격을 고르게 (같은 60fps 라도 덜 끊겨 보여요)
            PlayerSettings.Android.optimizedFramePacing = true;
            // 인터넷 시간·나중에 서버를 쓰니까 인터넷 권한은 항상
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;

            // 구글 플레이는 AAB 로 올려요. (테스트용 APK 메뉴는 잠깐 꺼서 만들어요)
            EditorUserBuildSettings.buildAppBundle = true;

            ApplyIcons();
            EnsureSceneInBuildList(false);

            if (reimportArt) ArtImportSettings.ReimportAll();
            AssetDatabase.SaveAssets();
        }

        static void ApplyIcons()
        {
            ConfigureIconImport();
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/app_icon.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/adaptive_background.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(IconFolder + "/adaptive_foreground.png");
            if (icon == null)
            {
                Debug.LogWarning("[폰 빌드] " + IconFolder + "/app_icon.png 이 없어서 아이콘은 건너뛰었어요.");
                return;
            }

            // 모든 플랫폼 기본 아이콘
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // 안드로이드: 적응형(Adaptive, Android 8+), 동그라미(Round), 예전 방식(Legacy) 모두 채워요.
            // UnityEditor.Android 를 직접 쓰지 않아서 Android 모듈이 없어도 컴파일돼요.
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(Android))
            {
                var icons = PlayerSettings.GetPlatformIcons(Android, kind);
                foreach (var platformIcon in icons)
                {
                    // 적응형 아이콘은 층이 여러 개(배경, 앞, 유니티 버전에 따라 단색 테마 층까지)예요.
                    // 버전마다 원하는 층 수가 달라서, 아이콘이 받아 주는 개수를 차례로 시도해요.
                    var counts = new[] { platformIcon.minLayerCount, platformIcon.maxLayerCount, 2, 3, 1 }
                        .Where(c => c >= 1).Distinct();
                    bool done = false;
                    foreach (int n in counts)
                    {
                        try { platformIcon.SetTextures(Layers(n, icon, bg, fg)); done = true; break; }
                        catch (InvalidOperationException) { }
                    }
                    if (!done) Debug.LogWarning("[폰 빌드] 아이콘 한 칸(" + kind + ")을 못 채웠어요. Player Settings → Icon 에서 직접 넣어 주세요.");
                }
                PlayerSettings.SetPlatformIcons(Android, kind, icons);
            }
        }

        /// <summary>층 n개: 1개면 아이콘 그대로, 2개 이상이면 [배경, 앞, (단색 테마 층은 비워 둠)].</summary>
        static Texture2D[] Layers(int n, Texture2D icon, Texture2D bg, Texture2D fg)
        {
            var layers = new Texture2D[n];
            if (n == 1 || bg == null || fg == null)
            {
                for (int i = 0; i < n; i++) layers[i] = i == 0 ? icon : null;
                return layers;
            }
            layers[0] = bg;
            layers[1] = fg;
            return layers;
        }

        /// <summary>아이콘 그림은 압축하지 않고 그대로 (흐려지지 않게).</summary>
        static void ConfigureIconImport()
        {
            foreach (var name in new[] { "app_icon", "adaptive_background", "adaptive_foreground" })
            {
                string path = IconFolder + "/" + name + ".png";
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                bool changed = importer.textureCompression != TextureImporterCompression.Uncompressed
                               || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None;
                if (!changed) continue;
                importer.textureType = TextureImporterType.Default;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        /// <summary>빌드에는 씬이 하나 꼭 있어야 해요. 빈 씬 하나면 Bootstrap 이 나머지를 다 만들어요.</summary>
        static bool EnsureSceneInBuildList(bool createIfMissing)
        {
            if (!File.Exists(ScenePath))
            {
                if (!createIfMissing) return false;
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath))
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            return true;
        }

        // ---------- 빌드 ----------

        static void Build(bool aab, bool development, bool profiler = false)
        {
            Apply(false);
            if (!EnsureSceneInBuildList(true))
            {
                EditorUtility.DisplayDialog("폰 빌드", "씬을 만들지 못했어요. 지금 열린 씬을 저장한 뒤 다시 눌러 주세요.", "확인");
                return;
            }

            string warn = VersionWarning();
            if (warn.Length > 0 && !EditorUtility.DisplayDialog("폰 빌드", warn.Trim() + "\n\n그래도 만들까요?", "만들기", "취소"))
                return;

            bool oldAab = EditorUserBuildSettings.buildAppBundle;
            EditorUserBuildSettings.buildAppBundle = aab;
            Directory.CreateDirectory(BuildFolder);
            string file = BuildFolder + "/" + PackageId.Split('.').Last() + "_" + Version + "_" + VersionCode
                          + (profiler ? "_profile" : development ? "_test" : "") + (aab ? ".aab" : ".apk");

            var options = BuildOptions.None;
            if (profiler) options |= BuildOptions.Development | BuildOptions.ConnectWithProfiler;
            else if (development) options |= BuildOptions.Development;

            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = file,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = options,
                });
                var summary = report.summary;
                if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                {
                    EditorUtility.DisplayDialog("폰 빌드 완료",
                        file + "\n크기: " + (summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB\n\n" +
                        (aab ? "구글 플레이 콘솔 → 테스트 트랙에 올려 주세요."
                             : "폰을 USB 로 꽂고 Build And Run 을 쓰거나, 이 파일을 폰에 옮겨 설치하세요."), "확인");
                    EditorUtility.RevealInFinder(file);
                }
                else
                {
                    EditorUtility.DisplayDialog("폰 빌드 실패", "Console 창의 빨간 글자를 확인해 주세요. (" + summary.result + ")", "확인");
                }
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldAab;
            }
        }

        // ---------- 도우미 ----------

        static string MinApiLabel() => (int)MinApi == 26 ? "8.0" : ((int)MinApi).ToString();

        /// <summary>API 36 을 목표로 하려면 Unity 6000.0.46f1 이상이 필요해요.</summary>
        static string VersionWarning()
        {
            var v = Application.unityVersion; // 예: 6000.0.46f1
            var parts = v.Split('.');
            if (parts.Length < 3) return "";
            int.TryParse(parts[0], out int major);
            int.TryParse(parts[1], out int minor);
            int.TryParse(new string(parts[2].TakeWhile(char.IsDigit).ToArray()), out int patch);
            bool ok = major > 6000 || (major == 6000 && (minor > 0 || patch >= 46));
            return ok ? "" : "\n\n⚠️ 지금 유니티(" + v + ")는 API 36 을 지원하지 않아요. Unity Hub 에서 Unity 6 최신 버전(6000.0.46f1 이상)을 받아 주세요.";
        }
    }
}
