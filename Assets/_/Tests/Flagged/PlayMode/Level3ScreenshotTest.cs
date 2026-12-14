#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class Level3ScreenshotTest
{
    [UnityTest]
    public IEnumerator Level3_Screenshot()
    {
        LogAssert.ignoreFailingMessages = true;
        yield return SceneManager.LoadSceneAsync("Level3", LoadSceneMode.Single);
        for (int i = 0; i < 10; i++) yield return null;
        var cam = Camera.main;
        var rt = new RenderTexture(1920, 1080, 24);
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.01f + (100 - c.sortingOrder) * 0.0001f;
        }
        cam.targetTexture = rt;
        for (int i = 0; i < 3; i++) yield return null;
        Shot(cam, rt, "TestResults/l3_briefing.png");
        var modal = GameObject.Find("Modal");
        if (modal != null) modal.SetActive(false);
        for (int i = 0; i < 3; i++) yield return null;
        Shot(cam, rt, "TestResults/l3_hud.png");
        cam.targetTexture = null;
        var em = GreenCityMayor.Level3.EmissionsManager.Instance;
        File.WriteAllText("TestResults/l3_tooltips.txt",
            em.TooltipFor(ResourceType.EmissionsPerCapita) + "\n\n" + em.TooltipFor(ResourceType.MarineHealth));

        yield return SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        for (int i = 0; i < 10; i++) yield return null;
        Object.FindFirstObjectByType<LevelSelector>(FindObjectsInactive.Include).ShowLevelPoints();
        cam = Camera.main;
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = cam.nearClipPlane + 0.01f;
        }
        cam.targetTexture = rt;
        for (int i = 0; i < 3; i++) yield return null;
        Shot(cam, rt, "TestResults/l3_menu.png");
        cam.targetTexture = null;
    }

    private static void Shot(Camera cam, RenderTexture rt, string path)
    {
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
    }
}
#endif
