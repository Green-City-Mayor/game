using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GreenCityMayor.Level3
{
    // Plain Level 3 UI, built in code: a collapsible carbon panel (left), the "Nerdy Grid" briefing shown on
    // load, and a result panel at the end. Needs an EmissionsManager in the scene.
    public class Level3HUD : MonoBehaviour
    {
        // 1920x1080 reference pixels, from the top-right corner, left of the round buttons
        private static readonly Vector2 panelPosition = new(-150, -150);
        private static readonly Vector2 panelSize = new(470, 400);
        [SerializeField] private bool showBriefingOnStart = true;

        private EmissionsManager em;
        private TextMeshProUGUI statsText;
        private GameObject statsBody;
        private GameObject modal;
        private TextMeshProUGUI modalText;

        private void Start()
        {
            em = EmissionsManager.Instance;
            if (em == null) { enabled = false; return; }
            Build();
            em.Updated += Refresh;
            em.Finished += ShowResult;
            CityResources.Instance.resourceValueUpdateEvent += OnResource;
            Refresh();
            if (showBriefingOnStart) ShowBriefing();
        }

        private void OnDestroy()
        {
            if (em != null)
            {
                em.Updated -= Refresh;
                em.Finished -= ShowResult;
            }
            if (CityResources.Instance != null) CityResources.Instance.resourceValueUpdateEvent -= OnResource;
        }

        private void OnResource(ResourceType type, float value)
        {
            if (type == ResourceType.Population || type == ResourceType.CarbonBudget) Refresh();
        }

        // ------------------------------------------------------------------ text
        private void Refresh()
        {
            if (statsText == null || em.Current == null) return;
            var s = em.Current;
            var r = CityResources.Instance;
            float budget = r.GetResourceValue(ResourceType.CarbonBudget);
            float emissions = r.GetResourceValue(ResourceType.Emissions);
            float pop = r.GetResourceValue(ResourceType.Population);
            int turnsLeft = GameManager.Instance.MaxTurns - GameManager.Instance.Turn + 1;
            float lasts = emissions > 0 ? budget / emissions : 999;
            string lastsColor = lasts < turnsLeft ? "#ff7070" : "#9ed36a";
            double start = em.StartPerCapita;

            statsText.text =
                $"<b>Carbon budget</b>  {budget:N0} / {em.StartBudget:N0} kt\n" +
                $"This turn: {em.EquationText()}\n" +
                $"At this rate it lasts <color={lastsColor}>{lasts:0} turns</color> ({turnsLeft} to go; more residents emit more)\n" +
                (em.PendingEmbodied > 0 ? $"Construction started this turn: {em.PendingEmbodied:N0} kt\n" : "") +
                $"\n<b>Per resident</b>  {s.perCapita:0.00} t/turn  (start {start:0.00})  = sum of:\n" +
                Bar("Transport", s.transport, s.Kt(s.transport)) + Bar("Buildings", s.buildings, s.Kt(s.buildings)) +
                Bar("Electricity", s.electricity, s.Kt(s.electricity)) + Bar("Industry", s.industry, s.Kt(s.industry)) +
                $"Grade now: <b>{em.Grade}</b>   (A at {start * em.GradeA:0.00} or less, B at {start * em.GradeB:0.00})\n" +
                $"\nGrid {s.cleanShare:P0} clean   Trips: car {s.carShare:P0} (EV {s.evShare:P0}), " +
                $"transit {s.transitShare:P0}, walk/bike {s.activeShare:P0}\n" +
                $"Ocean {r.GetResourceValue(ResourceType.MarineHealth):0}/100  (+{s.oceanRecovery:0.0} recovery, -{s.oceanHarm:0.0} harm per turn)\n" +
                $"Residents {pop:N0}  (finish with {em.TargetPopulation:N0}+)\n" +
                "<i>Hover the t/res and ocean boxes in the top bar for details.</i>";
        }

        private static string Bar(string name, double perResident, double kt)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt((float)perResident * 10), 0, 40);
            return $"<mspace=0.6em>{name,-11}</mspace> {perResident:0.00} t = {kt,4:N0} kt <color=#c8a060>{new string('|', n)}</color>\n";
        }

        private string BriefingText()
        {
            return
                "<size=150%><b>Level 3: The Nerdy Grid</b></size>\n\n" +
                "Welcome back, Mayor. The council has hired real carbon accountants, so from now on the city is counted the way the atmosphere counts it.\n\n" +
                $"<b>A budget, not a score.</b> Every turn your residents emit carbon, and it comes out of a fixed budget of {em.StartBudget:N0} kt for the whole term. Nothing pays it back. If the budget runs out, you lose.\n\n" +
                "<b>Nothing removes carbon.</b> Parks, gardens and policies don't subtract CO2. They only make the city emit <i>less</i>, by changing how people travel, heat their homes and work.\n\n" +
                "<b>Electricity is only as clean as the grid.</b> The grid is mostly fossil today. Electric buses, cars and heat pumps run on it, so they get much cleaner once you build clean power.\n\n" +
                "<b>Transit works when people ride it.</b> A subway in a small town is a mostly empty train. It carries more as the city grows.\n\n" +
                "<b>Building has a carbon cost.</b> Concrete and steel are emitted once, when construction starts.\n\n" +
                $"<b>Growth cuts both ways.</b> More residents bring more revenue and more emissions. Finish with at least {em.TargetPopulation:N0} residents. Below {em.LosePopulationBelow:N0}, the council recalls you.\n\n" +
                "<b>The ocean heals slowly.</b> Runoff and tourism harm it every turn; protection helps it recover.\n\n" +
                $"Last all {GameManager.Instance.MaxTurns} turns. Your grade is how far you cut emissions <i>per resident</i>: " +
                $"<b>A</b> = {em.GradeA:P0} of today's level or less, <b>B</b> = {em.GradeB:P0} or less, otherwise <b>C</b>.\n" +
                "Building and policy panels now show each project's carbon effect.";
        }

        private void ShowBriefing() => ShowModal(BriefingText(), "Let's go");

        private void ShowResult(bool won)
        {
            Refresh();
            string text = won
                ? $"<size=150%><b>Term complete: grade {em.Grade}</b></size>\n\n" +
                  $"You stayed within the carbon budget with {CityResources.Instance.GetResourceValue(ResourceType.CarbonBudget):N0} kt to spare.\n" +
                  $"Emissions per resident: {em.Current.perCapita:0.00} t, {em.Ratio:P0} of where you started.\n\n" +
                  "Next time: Level 4 asks you to decarbonise the city completely."
                : $"<size=150%><b>Recalled</b></size>\n\n{em.LoseReason()}\n\n" +
                  $"Emissions per resident: {em.Current.perCapita:0.00} t, {em.Ratio:P0} of where you started.";
            ShowModal(text, "Close");
        }

        // ------------------------------------------------------------------ layout
        private void Build()
        {
            var canvasGO = new GameObject("Level3Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // stats panel
            var panel = Panel(canvasGO.transform, "CarbonPanel", new Color(0.08f, 0.1f, 0.12f, 0.85f));
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = panelPosition;
            rt.sizeDelta = new Vector2(panelSize.x, 36);

            var header = Button(panel.transform, "Carbon (click to hide)", () =>
            {
                statsBody.SetActive(!statsBody.activeSelf);
            });
            var hrt = (RectTransform)header.transform;
            hrt.anchorMin = new Vector2(0, 1); hrt.anchorMax = new Vector2(0.7f, 1); hrt.pivot = new Vector2(0, 1);
            hrt.offsetMin = new Vector2(4, -32); hrt.offsetMax = new Vector2(0, -4);
            var help = Button(panel.transform, "Briefing", ShowBriefing);
            var brt = (RectTransform)help.transform;
            brt.anchorMin = new Vector2(0.72f, 1); brt.anchorMax = new Vector2(1, 1); brt.pivot = new Vector2(1, 1);
            brt.offsetMin = new Vector2(0, -32); brt.offsetMax = new Vector2(-4, -4);

            statsBody = Panel(panel.transform, "Body", new Color(0.08f, 0.1f, 0.12f, 0.85f));
            var bodyRt = (RectTransform)statsBody.transform;
            bodyRt.anchorMin = new Vector2(0, 1); bodyRt.anchorMax = new Vector2(1, 1); bodyRt.pivot = new Vector2(0, 1);
            bodyRt.anchoredPosition = new Vector2(0, -36);
            bodyRt.sizeDelta = new Vector2(0, panelSize.y - 36);
            statsText = Text(statsBody.transform, 19, TextAlignmentOptions.TopLeft);
            statsText.enableAutoSizing = true;
            statsText.fontSizeMin = 12;
            statsText.fontSizeMax = 19;
            Stretch((RectTransform)statsText.transform, 10);

            // modal (briefing / result)
            modal = Panel(canvasGO.transform, "Modal", new Color(0, 0, 0, 0.6f));
            Stretch((RectTransform)modal.transform, 0);
            var box = Panel(modal.transform, "Box", new Color(0.1f, 0.13f, 0.16f, 0.97f));
            var boxRt = (RectTransform)box.transform;
            boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.sizeDelta = new Vector2(900, 820);
            modalText = Text(box.transform, 21, TextAlignmentOptions.TopLeft);
            modalText.enableAutoSizing = true;
            modalText.fontSizeMin = 12;
            modalText.fontSizeMax = 21;
            var mrt = (RectTransform)modalText.transform;
            Stretch(mrt, 28);
            mrt.offsetMin = new Vector2(28, 80);
            var close = Button(box.transform, "OK", () => modal.SetActive(false));
            var crt = (RectTransform)close.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0);
            crt.anchoredPosition = new Vector2(0, 20);
            crt.sizeDelta = new Vector2(220, 48);
            modal.SetActive(false);
        }

        private void ShowModal(string text, string button)
        {
            modalText.text = text;
            modal.GetComponentInChildren<Button>(true).GetComponentInChildren<TextMeshProUGUI>().text = button;
            modal.transform.SetAsLastSibling();
            modal.SetActive(true);
        }

        private static GameObject Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static TextMeshProUGUI Text(Transform parent, float size, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.alignment = align;
            t.color = Color.white;
            t.richText = true;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            return t;
        }

        private static Button Button(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.25f, 0.45f, 0.3f, 1f);
            var b = go.GetComponent<Button>();
            b.onClick.AddListener(onClick);
            var t = Text(go.transform, 18, TextAlignmentOptions.Center);
            t.text = label;
            Stretch((RectTransform)t.transform, 2);
            return b;
        }

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}
