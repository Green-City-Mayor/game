using System.Collections;
using UnityEngine;

public class TurnTransitionHandler : MonoBehaviour
{
    [SerializeField] private GameEvent beforeTurnEndEvent;
    [SerializeField] private GameEvent turnEndEvent;
    [SerializeField] private GameEvent beforeTurnStartEvent;
    public void EndTurn()
    {
        StartCoroutine(TurnLogic());
    }

    private IEnumerator TurnLogic()
    {
        Debug.Log("BeforeTurnEnd");
        beforeTurnEndEvent.Raise();
        yield return new WaitForSeconds(0.5f);
        Debug.Log("TurnEnd");
        turnEndEvent.Raise();
        yield return new WaitForSeconds(0.5f);
        Debug.Log("BeforeTurnStart");
        beforeTurnStartEvent.Raise();
    }

}
