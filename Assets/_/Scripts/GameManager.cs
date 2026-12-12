using GreenCityMayor.Objectives;
using UnityEngine;
using UnityEngine.Assertions;

public class GameManager : MonoBehaviour
{
    /*
    Gameplay Logic Loop: 
    Player's Action -> 
    Before Turn End
        Add Money ->
        Add Population ->
    Turn End
        Update all buildings -> 
    BeforeTurnStart
    Check Win Loss Conditions ->
    Trigger Event Check
    Turn Start
    Update TurnProgress -> 
    */

    public static GameManager Instance;

    [SerializeField] private int currentTurn = 0;
    [SerializeField] private int maxTurns;
    [SerializeField] private int maxCO2;
    [SerializeField] private int maxDebt;
    [Tooltip("Level 3: no mid-game win. Lose objectives end the game; at the turn limit the win objectives decide.")]
    [SerializeField] private bool winAtTurnLimit;

    public int Turn => currentTurn;
    public bool WinAtTurnLimit => winAtTurnLimit;

    // Runs at the start of BeforeTurnStart, before win/lose is checked (Level 3's EmissionsManager).
    public static event System.Action BeforeOutcomeCheck;
    // true = won. Raised after the win/lose GameEvent.
    public static event System.Action<bool> GameEnded;
    public int MaxTurns => maxTurns;

    [Header("Events")]
    [SerializeField] private GameEvent cityEventTriggerEvent;
    [SerializeField] private GameEvent turnStartEvent;
    [SerializeField] private GameEvent gameWinEvent;
    [SerializeField] private GameEvent gameLoseEvent;


    private bool hasCityEventManager;
    private ObjectivesManager objectivesManager;
    private NPCSpawner npcSpawner;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }
    private void Start()
    {
        objectivesManager = FindFirstObjectByType<ObjectivesManager>();
        hasCityEventManager = FindAnyObjectByType<CityEventManager>() != null;
        npcSpawner = FindFirstObjectByType<NPCSpawner>();
        Assert.IsNotNull(objectivesManager);
        Assert.IsNotNull(npcSpawner);
        objectivesManager.Init();
        npcSpawner.SetCapacity(50);
        npcSpawner.SpawnNPCs();
    }


    public void BeforeTurnStart()
    {
        BeforeOutcomeCheck?.Invoke();
        if (winAtTurnLimit ? CheckOutcomeAtTurnLimit() : CheckOutcome())
        {
            return;
        }

        //continue to next turn
        currentTurn += 1;
        if (!hasCityEventManager)
        {
            turnStartEvent.Raise();
            return;
        }
        cityEventTriggerEvent.Raise();
    }

    // Returns true if the game ended.
    private bool CheckOutcome()
    {
        //Check win or lose
        if (currentTurn >= maxTurns)
        {
            Lose();
            return true;
        }
        if (objectivesManager.EvaluateHasLost())
        {
            Lose();
            return true;
        }
        if (objectivesManager.EvaluateHasWon())
        {
            Win();
            return true;
        }
        return false;
    }

    private bool CheckOutcomeAtTurnLimit()
    {
        if (objectivesManager.EvaluateHasLost())
        {
            Lose();
            return true;
        }
        if (currentTurn < maxTurns)
        {
            return false;
        }
        if (objectivesManager.EvaluateHasWon())
        {
            Win();
        }
        else
        {
            Lose();
        }
        return true;
    }

    private void Win()
    {
        gameWinEvent.Raise();
        GameEnded?.Invoke(true);
    }

    private void Lose()
    {
        npcSpawner.DespawnAll();
        gameLoseEvent.Raise();
        GameEnded?.Invoke(false);
    }
}
