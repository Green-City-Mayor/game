using Buildings;
using CityProject;
using DialogueSystem;
using System.Collections;
using System.Collections.Generic;
using TaxSystem;
using UnityEngine;

public class TutorialManager : MonoBehaviour
{
    private bool isPolicySet = false;
    private bool isBuildingPolicySet = false;
    private bool policyCompleted = false;
    private bool buildingCompleted = false;
    private bool tornDown;
    private bool taxChanged;

    private PlotController[] plots;

    private void Awake()
    {
        plots = FindObjectsOfType<PlotController>();
    }
    private void OnEnable()
    {
    }
    private void Start()
    {
        SubscribeToEvents();
        StartCoroutine(TutorialSequence());
    }
    private void OnDestroy()
    {
        StopAllCoroutines();
        UnsubscribeToEvents();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            DialogueManager.instance.TryNext();
        }
    }
    private void SubscribeToEvents()
    {
        foreach (var plot in plots)
        {
            plot.ProjectController.CityProjectSetEvent += OnPolicySelected;
            plot.ProjectController.CityProjectCompletedEvent += OnPolicyCompleted;
            plot.PlotTearedDownEvent += OnBuildingTornDown;
        }
        TaxManager.Instance.taxUpdateEvent += OnAdjustedTax;
    }
    private void UnsubscribeToEvents()
    {
        foreach (var plot in plots)
        {
            plot.ProjectController.CityProjectSetEvent -= OnPolicySelected;
            plot.ProjectController.CityProjectCompletedEvent -= OnPolicyCompleted;
            plot.PlotTearedDownEvent -= OnBuildingTornDown;
        }
        TaxManager.Instance.taxUpdateEvent -= OnAdjustedTax;
    }

    private IEnumerator WaitForDialogueProgress(int index)
    {
        yield return new WaitUntil(() => DialogueManager.instance.CurrentIndex >= index);
    }

    private IEnumerator WelcomeSection()
    {
        List<string> text = new()
        {
            "Welcome to Green City Mayor!\n" +
            "You are the mayor of this seaside city. Here you will learn the basics of the game!",
            "You can move around using the W, A, S, and D keys, or the Up, Down, Left, and Right arrow keys. You can also zoom in and out with the scroll wheel."
        };
        DialogueManager.instance.Init(text);
        yield break;
    }

    private IEnumerator HowToGoFullScreen()
    { 
        List<string> text = new()
        {
            "Click the expand icon on the bottom right to play full-screen. You can return to the initial format by hitting the ESC key."
        };
        DialogueManager.instance.AppendText(text);
        yield break;
    }   
    
    private IEnumerator HowToBuildSection()
    {
        List<string> text = new()
        {
            "Construct a building or project.\n" +
                    "Right click on an empty plot to open the Construction page. Select a building from the list and press 'Start'. Click the X at the top right to close the Construction Page.",

            "You should see a number above the plot, displaying the number of turns remaining for construction",

            "Press 'Next Turn' at the bottom right of the screen until it's complete.\n" +
                    "Note: Once progress has started, canceling construction will not refund the cost"
        };
        var startIndex = DialogueManager.instance.CurrentIndex + 1;
        DialogueManager.instance.AppendText(text);
        yield return WaitForDialogueProgress(startIndex);
        isBuildingPolicySet = false;
        yield return new WaitUntil(() => isBuildingPolicySet);
        DialogueManager.instance.UnlockAndShow();
        DialogueManager.instance.UnlockNext();
        buildingCompleted = false;
        yield return new WaitUntil(() => buildingCompleted);
    }

    private IEnumerator HowToTearDownSection()
    {
        List<string> text = new()
        {
            "Tear down a building or project.\n" +
                    "To remove a building or project, right click on the whatever tile you built it on and select 'Tear Down'.",
            "Note: Tearing down a building removes all of its benefits, and the cost WON'T be refunded."
        };
        var startIndex = DialogueManager.instance.CurrentIndex + 1;
        DialogueManager.instance.AppendText(text);
        yield return WaitForDialogueProgress(startIndex);
        tornDown = false;
        yield return new WaitUntil(() => tornDown);
        DialogueManager.instance.UnlockAndShow();
    }

    private IEnumerator HowToSetPolicy()
    {
        List<string> text = new()
        {
            "Select a Policy.\n" +
                "Right-click on a building or project to open its policy menu, then choose a policy to implement.",

            "Policies will accrue their benefits over time and take full effect once completed.\n" +
                "Press 'Next Turn' until the policy is complete\n",

            "Policies can alter the following resources: <sprite=0> ,<sprite=1>, <sprite=3> , <sprite=4> , <sprite=5>\n" +
                "You can learn more about resources in the 'Info' page, or by clicking the (?) icon.",

            "Note: Some policies are a one-time expense while others will cost you per turn to remain active.\n"+
                "You can hover over the <sprite=0>  icon on the resource bar to see a breakdown of your expenses.",

            "You can remove a building's completed policies from the completed tab on its respective policy menu."
        };
        var startIndex = DialogueManager.instance.CurrentIndex + 1;
        DialogueManager.instance.AppendText(text);
        yield return WaitForDialogueProgress(startIndex);
        isPolicySet = false;
        yield return new WaitUntil(() => isPolicySet);
        DialogueManager.instance.UnlockAndShow();
        policyCompleted = false;
        yield return new WaitUntil(() => policyCompleted);
        DialogueManager.instance.UnlockAndShow();
        DialogueManager.instance.UnlockNext();
        DialogueManager.instance.UnlockNext();
    }

    private IEnumerator HowToSetTaxes()
    {
        List<string> text = new()
        {
            "Adjust the Tax Rate.\n" +
                "Try increasing the Business or Resident Taxes using the sliders at the bottom left of the screen.",

            "Raising taxes increases your income (<sprite=0> ), but lowers happiness(<sprite=3> | <sprite=4> ). " +
                "Keep an eye on the Resource Bar located at the top of the screen, and see how the happiness, population, and money change as you adjust the two taxes.",

            "If happiness gets low, people will move out of the city (the population(<sprite=2> ) will decrease)."
        };
        var startIndex = DialogueManager.instance.CurrentIndex + 1;
        DialogueManager.instance.AppendText(text);
        yield return WaitForDialogueProgress(startIndex);
        taxChanged = false;
        yield return new WaitUntil(() => taxChanged);
        DialogueManager.instance.UnlockAndShow();
        DialogueManager.instance.UnlockNext();
    }

    private IEnumerator TutorialSequence()
    {
        yield return new WaitUntil(() => DialogueManager.instance != null);
        Debug.Log("Tutorial Start");
        yield return WelcomeSection();
        yield return HowToGoFullScreen();
        yield return HowToBuildSection();
        yield return HowToTearDownSection();
        yield return HowToSetPolicy();
        yield return HowToSetTaxes();
        DialogueManager.instance.AppendText("Population contributes to how much money you earn from taxes each turn. Keep your citizens happy to encourage growth. More people = more tax income = more buildings and policies.");
        DialogueManager.instance.AppendText("You can learn more about resource relationships in the 'Info' page, or by clicking the (?) icon.");
        DialogueManager.instance.AppendText("You have completed the Tutorial. You can return to the main menu using the Settings Page (Volume Icon).");
        UnsubscribeToEvents();
    }


    private void OnPolicyCompleted(CityProjectSO policy)
    {
        if (policy is BuildingProjectSO)
        {
            buildingCompleted = true;
        }
        else
        {
            policyCompleted = true;
        }
    }

    private void OnBuildingTornDown(object _) => tornDown = true;

    private void OnPolicySelected(CityProjectSO policy)
    {
        if (policy is BuildingProjectSO)
        {
            isBuildingPolicySet = true;
        }
        else
        {
            isPolicySet = true;

        }
    }

    private void OnAdjustedTax(TaxType _) => taxChanged = true;
}
