using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

namespace HSR.EditorTools
{
    /// <summary>
    /// 编辑器构建脚本：一键生成 URP 资产、后处理与「光锥卡片」演示场景。
    /// 卡面使用 Assets/Image 下的真实素材（12 张卡 × 10 个色变体）。
    /// 用法：Unity -batchmode -projectPath ... -executeMethod HSR.EditorTools.DemoBuilder.BuildAll -quit
    /// </summary>
    public static class DemoBuilder
    {
        const float CardW = 1.2f;
        const float CardH = 1.8f;
        const float Aspect = CardW / CardH;

        const string RendererDataPath = "Assets/Settings/HSRRenderer.asset";
        const string PipelinePath = "Assets/Settings/HSRPipeline.asset";
        const string VolumeProfilePath = "Assets/Settings/DemoVolumeProfile.asset";
        const string ScenePath = "Assets/Scenes/Demo.unity";

        const int CardCount = 12;
        const int VariantsPerCard = 10;

        [MenuItem("HSR/Build Demo Scene")]
        public static void BuildAll()
        {
            Debug.Log("[HSR] === Build start ===");
            EnsureFolders();
            var pipe = EnsurePipeline();
            Debug.Log("[HSR] Pipeline ready: " + (pipe != null));
            var scene = BuildScene();
            SaveScene(scene);
            Debug.Log("[HSR] === Build done ===");
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets", "Scenes");
            EnsureFolder("Assets", "Shaders");
            EnsureFolder("Assets", "Scripts");
            EnsureFolder("Assets", "Scripts/Editor");
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets", "Settings");
        }

        static void EnsureFolder(string parent, string child)
        {
            string p = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(p))
                AssetDatabase.CreateFolder(parent, child);
        }

        // ------------------------------------------------------------------
        // 管线 / 后处理资产
        // ------------------------------------------------------------------
        public static UniversalRenderPipelineAsset EnsurePipeline()
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererDataPath);
            if (rd == null)
            {
                rd = ScriptableObject.CreateInstance<UniversalRendererData>();
                var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                rd.postProcessData = ppd;
                AssetDatabase.CreateAsset(rd, RendererDataPath);
                Debug.Log("[HSR] Created renderer data (postProcessData=" + (ppd != null) + ")");
            }

            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipe == null)
            {
                pipe = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(pipe, PipelinePath);
                Debug.Log("[HSR] Created pipeline asset");
            }

            GraphicsSettings.defaultRenderPipeline = pipe;
            QualitySettings.renderPipeline = pipe;
            EditorUtility.SetDirty(pipe);
            AssetDatabase.SaveAssets();
            return pipe;
        }

        static VolumeProfile EnsureVolumeProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath) != null)
                AssetDatabase.DeleteAsset(VolumeProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var bloom = profile.Add<Bloom>();
            bloom.intensity.value = 1.4f;
            bloom.intensity.overrideState = true;
            bloom.threshold.value = 0.8f;
            bloom.threshold.overrideState = true;
            bloom.scatter.value = 0.68f;
            bloom.scatter.overrideState = true;
            bloom.tint.value = new Color(0.85f, 0.9f, 1f);
            bloom.tint.overrideState = true;
            bloom.highQualityFiltering.value = true;
            bloom.highQualityFiltering.overrideState = true;

            var vig = profile.Add<Vignette>();
            vig.intensity.value = 0.38f;
            vig.intensity.overrideState = true;
            vig.smoothness.value = 0.55f;
            vig.smoothness.overrideState = true;
            vig.color.value = new Color(0f, 0f, 0f, 1f);
            vig.color.overrideState = true;

            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------
        // 场景
        // ------------------------------------------------------------------
        static Scene BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Demo";

            var cam = BuildCamera();
            BuildVolume(cam);
            BuildStage();

            var cardRoot = new GameObject("CardRoot");
            var orbit = cardRoot.AddComponent<HSR.CardOrbit>();
            cardRoot.transform.localRotation = Quaternion.Euler(orbit.idleEuler);

            // --- 卡面（真实素材）---
            var face = NewChild("CardFace", cardRoot.transform);
            var faceMF = face.AddComponent<MeshFilter>();
            faceMF.sharedMesh = BuildCard();
            var faceMR = face.AddComponent<MeshRenderer>();
            var cardMat = NewMaterial("HSR/Card");
            cardMat.SetFloat("_Aspect", Aspect);
            faceMR.sharedMaterial = cardMat;

            var images = LoadCardImages();
            if (images.Length > 0) cardMat.SetTexture("_CardTex", images[0]);
            Debug.Log("[HSR] Loaded " + images.Length + " card images");
            if (images.Length > 0 && images[0] != null)
            {
                Debug.Log("[HSR] images[0]=" + images[0].name + " " + images[0].width + "x" + images[0].height
                          + " fmt=" + images[0].graphicsFormat + " readable=" + images[0].isReadable);
            }
            else
            {
                Debug.LogError("[HSR] images[0] is NULL!");
            }

            var ctrl = cardRoot.AddComponent<HSR.CardImageController>();
            ctrl.cardCount = CardCount;
            ctrl.variantsPerCard = VariantsPerCard;
            ctrl.images = images;
            ctrl.cardRenderer = faceMR;

            return scene;
        }

        // Lathe the platform from top to bottom. UV.x identifies the finish of each strip.
        static void BuildStage()
        {
            const int segments = 160;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            void Strip(float r0, float y0, float r1, float y1, int finish)
            {
                int start = vertices.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float a = 2 * Mathf.PI * i / segments;
                    Vector3 dir = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    vertices.Add(dir * r0 + Vector3.up * y0);
                    vertices.Add(dir * r1 + Vector3.up * y1);
                    uv.Add(new Vector2(finish,0));
                    uv.Add(new Vector2(finish,1));
                    if (i == segments) break;
                    int k = start + 2*i;
                    indices.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
                }
            }
            Strip(0,0,0.735f,0,0);
            Strip(0.735f,0,0.752f,-0.012f,1);
            Strip(0.752f,-0.012f,0.752f,-0.047f,2);
            Strip(0.752f,-0.047f,0.742f,-0.055f,1);
            Strip(0.742f,-0.055f,0.718f,-0.055f,2);
            Strip(0.718f,-0.055f,0.718f,-0.076f,3);
            Strip(0.718f,-0.076f,0.8f,-0.076f,2);
            Strip(0.8f,-0.076f,0.823f,-0.091f,1);
            Strip(0.823f,-0.091f,0.823f,-0.165f,4);
            Strip(0.823f,-0.165f,0.815f,-0.175f,1);
            Strip(0.815f,-0.175f,0.79f,-0.175f,2);
            Strip(0.79f,-0.175f,0.79f,-0.2f,2);
            Strip(0.79f,-0.2f,0,-0.2f,2);
            Strip(0,-0.201f,30,-0.201f,5);
            int b = vertices.Count;
            vertices.AddRange(new[]{new Vector3(-30,-1,4),new Vector3(-30,30,4),
                                    new Vector3(30,30,4),new Vector3(30,-1,4)});
            for(int i=0;i<4;i++) uv.Add(new Vector2(6,0));
            indices.AddRange(new[]{b,b+1,b+2,b,b+2,b+3});
            var mesh = new Mesh { name = "Celestial Dais" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            var stage = new GameObject("DisplayStage");
            stage.transform.position = new Vector3(0,-1.105f,0);
            stage.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = stage.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = NewMaterial("HSR/DisplayStage");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, -0.355f, -3.4f);
            go.transform.rotation = Quaternion.identity;
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.006f, 0.008f, 0.016f, 1f);
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.allowHDR = true;
            cam.allowMSAA = false;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            return cam;
        }

        static void BuildVolume(Camera cam)
        {
            var profile = EnsureVolumeProfile();
            var go = new GameObject("PostProcessing Volume");
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        static void SaveScene(Scene scene)
        {
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("[HSR] Failed to save scene: " + ScenePath);
                return;
            }
            Debug.Log("[HSR] Scene saved: " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------
        // 素材加载
        // ------------------------------------------------------------------
        static Texture2D[] LoadCardImages()
        {
            var list = new List<Texture2D>();
            for (int a = 1; a <= CardCount; a++)
            {
                for (int c = 1; c <= VariantsPerCard; c++)
                {
                    string path = "Assets/Image/card_s2026001_a" + a.ToString("D2") + "_c" + c.ToString("D2") + ".png";
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (tex == null) Debug.LogWarning("[HSR] Missing texture: " + path);
                    list.Add(tex);
                }
            }
            return list.ToArray();
        }

        // ------------------------------------------------------------------
        // 工具
        // ------------------------------------------------------------------
        static GameObject NewChild(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go;
        }

        static Material NewMaterial(string shaderName)
        {
            var sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogError("[HSR] Shader not found: " + shaderName);
                return null;
            }
            return new Material(sh);
        }

        // 逆时针圆角轮廓。侧壁独立顶点，避免与正反面共享法线。
        static Mesh BuildCard()
        {
            const int steps = 8, count = 4 * (steps + 1);
            const float radius = CardH * 0.026f, halfDepth = 0.016f;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var indices = new List<int>();
            for (int i = 0; i < count; i++)
            {
                int corner = i / (steps + 1);
                float angle = (corner + (i % (steps + 1)) / (float)steps) * Mathf.PI / 2;
                var n = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                var p = new Vector3((corner == 0 || corner == 3 ? 1 : -1) * (CardW / 2 - radius),
                                    (corner < 2 ? 1 : -1) * (CardH / 2 - radius), 0) + radius * n;
                for (int k = 0; k < 4; k++)
                {
                    vertices.Add(p + Vector3.forward * (k % 2 == 0 ? -halfDepth : halfDepth));
                    normals.Add(k == 0 ? Vector3.back : k == 1 ? Vector3.forward : n);
                    uv.Add(new Vector2(p.x / CardW + 0.5f, p.y / CardH + 0.5f));
                }
                int a = i * 4, b = (i + 1) % count * 4;
                if (i > 0 && i < count - 1)
                    indices.AddRange(new[] { 0, b, a, 1, a+1, b+1 });
                indices.AddRange(new[] { a+2, b+2, a+3, b+2, b+3, a+3 });
            }
            var mesh = new Mesh { name = "Rounded Card" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }
    }
}
