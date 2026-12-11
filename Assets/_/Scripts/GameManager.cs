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

    public int Turn => currentTurn;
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
        //Check win or lose
        if (currentTurn >= maxTurns)
        {
            npcSpawner.DespawnAll();
            gameLoseEvent.Raise();
            return;
        }
        if (objectivesManager.EvaluateHasLost())
        {
            npcSpawner.DespawnAll();
            gameLoseEvent.Raise();
            return;
        }
        if (objectivesManager.EvaluateHasWon())
        {
            gameWinEvent.Raise();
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
}
