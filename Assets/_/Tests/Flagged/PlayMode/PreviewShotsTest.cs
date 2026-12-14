#if UNITY_INCLUDE_TESTS && UNITY_EDITOR && GREENCITY_FULL_TESTS
using Buildings;
using CityEventSystem;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Skinned shots for the level previews, loading screen and end screens. Output: TestResults/previews/;
// scripts/uikit/fit_previews.py crops, tones and writes them over the sprites in Assets/_/Art/Sprites.
public class PreviewShotsTest
{
    private const string Out = "TestResults/previews/";

    [UnityTest]
    public IEnumerator Previews()
    {
        LogAssert.ignoreFailingMessages = true;
        Directory.CreateDirectory(Out);
        yield return Shoot("Tutorial", 1f, "tutorial.png");
        yield return Shoot("Level1", 1f, "level1.png");
        yield return Shoot("Level2-Costal", 1f, "level2.png");
        yield return Shoot("Level3", 1f, "level3.png");
        yield return Shoot("Level1", 1.25f, "saved.png");
        yield return Shoot("Level1", 1.25f, "destroyed.png", true);
    }

    private static IEnumerator Shoot(string scene, float zoom, string file, bool wreck = false)
    {
        yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        yield return new WaitForSecondsRealtime(1.5f);
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        var plots = Object.FindObjectsByType<PlotController>(FindObjectsSortMode.None);
        if (wreck)
        {
            int i = 0;
            foreach (var p in plots.Where(p => p.CurrentBuilding != null && !p.CurrentBuilding.name.StartsWith("Empty")))
                p.DamageBuilding(i++ % 3 == 1 ? BuildingDamageType.Fire : BuildingDamageType.Rubble);
        }
        yield return new WaitForSecondsRealtime(3f);
        var cam = Camera.main;
        cam.orthographicSize *= zoom;
        var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 8 };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes(Out + file, tex.EncodeToPNG());
    }
}
#endif
