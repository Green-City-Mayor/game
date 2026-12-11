using GreenCityMayor.Objectives;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "new ObjectivesConfig", menuName = "GCM/Objectives/Config", order = -1)]

public class ObjectivesConfig : ScriptableObject
{
    public ObjectiveDefinition[] winObjectives;
    public ObjectiveDefinition[] loseObjectives;
}
