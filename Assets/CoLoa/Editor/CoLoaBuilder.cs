using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace CoLoa.EditorTools
{
    /// <summary>
    /// Công cụ dựng project (menu "Co Loa"):
    ///  1. Material gốc URP trong Resources (để shader không bị loại khi build)
    ///  2. Font TextMeshPro tiếng Việt (Be Vietnam Pro, động)
    ///  3. Dữ liệu ScriptableObject: trụ, quân địch, màn chơi
    ///  4. Scene chính: camera, ánh sáng, hậu kỳ (Volume), GameManager, EventSystem
    ///  5. Cấu hình Build Settings / Player Settings / plugin SQLite
    /// </summary>
    public static class CoLoaBuilder
    {
        const string Root = "Assets/CoLoa";
        const string Res = Root + "/Resources/CoLoa";
        const string ScenePath = Root + "/Scenes/CoLoa.unity";

        [MenuItem("Co Loa/1. Import TMP Essentials")]
        public static string ImportTmp()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset")) return "TMP Essentials đã có";
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            return "Đang import TMP Essentials";
        }

        [MenuItem("Co Loa/2. Build Project (tạo scene + asset)")]
        public static string BuildAll()
        {
            var log = new System.Text.StringBuilder();
            EnsureFolders();
            log.AppendLine(CreateMaterials());
            log.AppendLine(CreateFonts());
            log.AppendLine(CreateData(overwrite: false));
            log.AppendLine(ConfigurePlugin());
            log.AppendLine(ConfigureProject());
            log.AppendLine(CreateScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return log.ToString();
        }

        [MenuItem("Co Loa/Reset dữ liệu game về mặc định")]
        public static string ResetData()
        {
            EnsureFolders();
            var r = CreateData(overwrite: true);
            AssetDatabase.SaveAssets();
            return r;
        }

        static void EnsureFolders()
        {
            foreach (var p in new[] { Root + "/Resources", Res, Res + "/Materials", Res + "/Fonts", Res + "/Data", Root + "/Scenes", Root + "/Settings" })
            {
                if (AssetDatabase.IsValidFolder(p)) continue;
                var parent = Path.GetDirectoryName(p).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(p));
            }
        }

        // ------------------------------------------------------------ Material
        static string CreateMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var particle = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            var baseLit = SaveMat(new Material(lit), "BaseLit");
            baseLit.SetFloat("_Smoothness", 0.12f);

            var emissive = SaveMat(new Material(lit), "BaseLitEmissive");
            emissive.EnableKeyword("_EMISSION");
            emissive.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            emissive.SetColor("_EmissionColor", Color.white);

            SaveMat(new Material(unlit), "BaseUnlit");

            var unlitT = SaveMat(new Material(unlit), "BaseUnlitTransparent");
            Transparent(unlitT);

            var part = SaveMat(new Material(particle), "BaseParticle");
            Transparent(part);
            part.SetFloat("_ColorMode", 0f);

            // Bầu trời theo bảng màu
            var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "Sky" };
            sky.SetColor("_SkyTint", Palette.SkyTop);
            sky.SetColor("_GroundColor", Palette.Ground);
            sky.SetFloat("_AtmosphereThickness", 0.8f);
            sky.SetFloat("_Exposure", 1.1f);
            sky.SetFloat("_SunSize", 0.03f);
            SaveAsset(sky, Root + "/Settings/Sky.mat");
            return "Material: OK";
        }

        static void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static Material SaveMat(Material m, string name)
        {
            m.name = name;
            return SaveAsset(m, $"{Res}/Materials/{name}.mat");
        }

        static T SaveAsset<T>(T obj, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(obj, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        // ------------------------------------------------------------ Font tiếng Việt
        static string CreateFonts()
        {
            string r = "";
            foreach (var name in new[] { "BeVietnamPro-Regular", "BeVietnamPro-Bold" })
            {
                var path = $"{Res}/Fonts/{name} SDF.asset";
                if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) { r += name + " đã có; "; continue; }
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{Root}/Fonts/{name}.ttf");
                if (font == null) { r += "Thiếu font " + name + "; "; continue; }
                var fa = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = name + " SDF";
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = name + " Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = name + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                // Nạp sẵn bảng chữ cái tiếng Việt thường dùng để hiển thị mượt ngay lần đầu
                fa.TryAddCharacters(VietnameseCharset, out _);
                EditorUtility.SetDirty(fa);
                r += name + " tạo mới; ";
            }
            return "Font: " + r;
        }

        const string VietnameseCharset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·…•»–" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯưẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";

        // ------------------------------------------------------------ Dữ liệu game
        static string CreateData(bool overwrite)
        {
            int created = 0;
            void Save(ScriptableObject so, string id)
            {
                var path = $"{Res}/Data/{so.GetType().Name}_{id}.asset";
                if (!overwrite && AssetDatabase.LoadAssetAtPath<ScriptableObject>(path) != null) return;
                SaveAsset(so, path);
                created++;
            }
            foreach (var t in GameContent.CreateDefaultTowers()) Save(t, t.id);
            foreach (var e in GameContent.CreateDefaultEnemies()) Save(e, e.id);
            foreach (var l in GameContent.CreateDefaultLevels()) Save(l, l.id);
            return $"Dữ liệu: {created} asset {(overwrite ? "ghi đè" : "tạo mới")}";
        }

        // ------------------------------------------------------------ Plugin SQLite
        static string ConfigurePlugin()
        {
            const string dll = "Assets/Plugins/x86_64/sqlite3.dll";
            var imp = AssetImporter.GetAtPath(dll) as PluginImporter;
            if (imp == null) return "Không thấy " + dll;
            imp.SetCompatibleWithAnyPlatform(false);
            imp.SetCompatibleWithEditor(true);
            imp.SetEditorData("CPU", "x86_64");
            imp.SetEditorData("OS", "Windows");
            imp.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
            imp.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", "x86_64");
            imp.SaveAndReimport();
            return "Plugin SQLite: OK";
        }

        // ------------------------------------------------------------ Thiết lập project
        static string ConfigureProject()
        {
            PlayerSettings.productName = "Thủ Thành Cổ Loa";
            PlayerSettings.companyName = "CoLoa Studio";
            PlayerSettings.runInBackground = true;
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed; // cho phép gọi http://localhost
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;

            // Bóng đổ vừa kích thước bản đồ
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null) continue;
                asset.shadowDistance = 120f;
                asset.supportsHDR = true;
                asset.mainLightShadowmapResolution = 4096;
                asset.shadowCascadeCount = 4;
                EditorUtility.SetDirty(asset);
            }
            // Tăng đổ bóng tiếp xúc (SSAO) cho khối hình low-poly nổi khối hơn
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                foreach (var f in data.rendererFeatures)
                {
                    if (f is not ScreenSpaceAmbientOcclusion) continue;
                    var so = new SerializedObject(f);
                    so.FindProperty("m_Settings.Intensity").floatValue = 1.1f;
                    so.FindProperty("m_Settings.Radius").floatValue = 0.45f;
                    so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.35f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    f.SetActive(true);
                }
                EditorUtility.SetDirty(data);
            }
            return "Project settings: OK";
        }

        // ------------------------------------------------------------ Scene
        static string CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 40f;
            cam.farClipPlane = 520f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.transform.position = new Vector3(18, 30, -18);
            camGo.transform.rotation = Quaternion.Euler(52, 0, 0);

            // Ánh sáng chính: nắng chiều ấm, góc 42°
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = Color.Lerp(Palette.SunLight, Palette.Gold, 0.22f);
            light.intensity = 1.45f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            lightGo.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
            RenderSettings.sun = light;

            // Ánh sáng môi trường dạng gradient: trời lạnh, chân trời trung tính, đất ấm
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Palette.SkyTop, Color.white, 0.2f) * 0.95f;
            RenderSettings.ambientEquatorColor = Color.Lerp(Palette.SkyHorizon, Palette.Stone, 0.5f) * 0.7f;
            RenderSettings.ambientGroundColor = Palette.Rampart * 0.45f;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Settings/Sky.mat");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.Lerp(Palette.SkyHorizon, Palette.SkyTop, 0.45f);
            RenderSettings.fogStartDistance = 75f;
            RenderSettings.fogEndDistance = 270f;

            // Hậu kỳ toàn cục
            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = CreateVolumeProfile();

            // Bộ điều phối game
            new GameObject("GameManager").AddComponent<GameManager>();

            // EventSystem cho UI (Input System)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            return "Scene: " + ScenePath;
        }

        static VolumeProfile CreateVolumeProfile()
        {
            const string path = Root + "/Settings/CoLoaVolume.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            foreach (var c in profile.components.ToArray())
            {
                profile.Remove(c.GetType());
                Object.DestroyImmediate(c, true);
            }

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.0f);
            bloom.scatter.Override(0.6f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.24f);
            vig.smoothness.Override(0.45f);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(10f);
            ca.contrast.Override(8f);
            ca.postExposure.Override(0.15f);
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(8f);
            foreach (var c in profile.components)
            {
                c.name = c.GetType().Name;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
