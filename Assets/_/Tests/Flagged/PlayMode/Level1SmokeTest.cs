#if UNITY_INCLUDE_TESTS && GREENCITY_FULL_TESTS
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// PlayMode smoke test: loads the real Level1 scene, ends a few turns, and checks the game is
// still alive. Any Debug.LogError / exception during the run fails the test automatically.
// Run: scripts/run-tests.ps1 -Platform PlayMode   (or Window > General > Test Runner > PlayMode)
// Needs ProjectSettings "playModeTestRunnerEnabled: 1" because the game code has no asmdef.
public class Level1SmokeTest
{
    private const string SceneName = "Level1";
    private const int TurnsToPlay = 3;
    // TurnTransitionHandler.TurnLogic waits 0.5s twice; give it headroom.
    private const float SecondsPerTurn = 1.5f;

    [UnityTest]
    public IEnumerator Level1_Loads_AndSurvivesSeveralEndTurns()
    {
        yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
        yield return null; // Awake
        yield return null; // Start

        Assert.IsNotNull(GameManager.Instance, "GameManager missing in Level1");
        Assert.IsNotNull(CityResources.Instance, "CityResources missing in Level1");
        var turnHandler = Object.FindFirstObjectByType<TurnTransitionHandler>();
        Assert.IsNotNull(turnHandler, "TurnTransitionHandler missing in Level1");

        Assert.IsTrue(CityResources.Instance.HasResource(ResourceType.Money), "Money resource not configured");
        Assert.IsTrue(CityResources.Instance.HasResource(ResourceType.Population), "Population resource not configured");

        int startTurn = GameManager.Instance.Turn;
        float startMoney = CityResources.Instance.GetResourceValue(ResourceType.Money);
        float startPopulation = CityResources.Instance.GetResourceValue(ResourceType.Population);
        Debug.Log($"[SmokeTest] start: turn={startTurn} money={startMoney} pop={startPopulation}");

        for (int i = 0; i < TurnsToPlay; i++)
        {
            turnHandler.EndTurn();
            yield return new WaitForSeconds(SecondsPerTurn);
            Debug.Log($"[SmokeTest] after EndTurn #{i + 1}: turn={GameManager.Instance.Turn} " +
                      $"money={CityResources.Instance.GetResourceValue(ResourceType.Money)} " +
                      $"pop={CityResources.Instance.GetResourceValue(ResourceType.Population)}");
        }

        Assert.AreEqual(startTurn + TurnsToPlay, GameManager.Instance.Turn, "Turn counter did not advance as expected");
        Assert.AreNotEqual(startMoney, CityResources.Instance.GetResourceValue(ResourceType.Money),
            "Money never changed over several turns; tax revenue is probably not being applied");
    }
}
#endif
