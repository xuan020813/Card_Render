using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

namespace HSR.EditorTools
{
    /// <summary>
    /// 在 batch 模式下打开 Demo 场景并渲染一张截图，用于验证效果。
    /// 用法：Unity -batchmode -projectPath ... -executeMethod HSR.EditorTools.ScreenshotCapture.Capture -quit
    /// </summary>
    public static class ScreenshotCapture
    {
        public static void Capture()
        {
            const string scenePath = "Assets/Scenes/Demo.unity";
            const string outPath = "D:/CCSwitch/preview.png";

            DemoBuilder.EnsurePipeline();

            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Debug.Log("[HSR] Opened scene: " + scene.name + ", rootCount=" + scene.rootCount);

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[HSR] No main camera found.");
                return;
            }

            int w = 1080;
            int h = 1440;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();               // 预热：确保纹理上传
            cam.Render();               // 实际渲染
            RenderTexture.active = rt;

            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            byte[] bytes = tex.EncodeToPNG();
            File.WriteAllBytes(outPath, bytes);
            Debug.Log("[HSR] Screenshot written: " + outPath + " (" + bytes.Length + " bytes)");

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
