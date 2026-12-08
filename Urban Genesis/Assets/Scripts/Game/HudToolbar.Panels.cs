using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using UrbanGenesis.Simulation;

namespace UrbanGenesis.Game
{
    /// <summary>
    /// The information panels added after the second UX evaluation: city overview, zone guide, selected building,
    /// the welcome screen and the milestone celebration.
    /// </summary>
    public sealed partial class HudToolbar
    {
        private VisualElement overviewPanel;
        private Label overviewLabel;
        private VisualElement overviewButton;
        private VisualElement zoneCard;
        private Label zoneCardLabel;
        private ZoneType zoneCardShown = ZoneType.None;
        private float zoneCardRefreshAt;
        private float overviewRefreshAt;
        private VisualElement buildingPanel;
        private Label buildingLabel;
        private VisualElement modal;
        private VisualElement modalCard;
        private bool modalPaused;
        private int modalResumeSpeed = 1;
        private readonly Queue<Action> modalQueue = new Queue<Action>();
        private bool modalOpen;

        private void BuildExtraPanels()
        {
            // Overview dashboard (button under the overview map button)
            overviewPanel = Panel("City overview", false);
            Place(overviewPanel, 84, 304, null, null);
            overviewPanel.style.width = 320;
            overviewPanel.style.alignItems = Align.FlexStart;
            overviewPanel.style.paddingLeft = 16;
            overviewPanel.style.paddingRight = 16;
            overviewPanel.style.paddingTop = 12;
            overviewPanel.style.paddingBottom = 12;
            overviewPanel.style.display = DisplayStyle.None;
            overviewLabel = Text("", null, Weight.Regular);
            overviewLabel.style.whiteSpace = WhiteSpace.Normal;
            overviewPanel.Add(overviewLabel);

            // Zone guide card (while a zone tool is selected)
            zoneCard = Panel("Zone guide", false);
            Place(zoneCard, 84, null, null, 96);
            zoneCard.style.width = 380;
            zoneCard.style.alignItems = Align.FlexStart;
            zoneCard.style.paddingLeft = 14;
            zoneCard.style.paddingRight = 14;
            zoneCard.style.paddingTop = 10;
            zoneCard.style.paddingBottom = 10;
            zoneCard.style.display = DisplayStyle.None;
            zoneCardLabel = Text("", null, Weight.Regular);
            zoneCardLabel.style.whiteSpace = WhiteSpace.Normal;
            zoneCard.Add(zoneCardLabel);

            // Selected building (click a building with no tool or with Inspect)
            buildingPanel = Panel("Building", false);
            Place(buildingPanel, null, null, 24, 110);
            buildingPanel.style.width = 330;
            buildingPanel.style.alignItems = Align.FlexStart;
            buildingPanel.style.paddingLeft = 14;
            buildingPanel.style.paddingRight = 14;
            buildingPanel.style.paddingTop = 10;
            buildingPanel.style.paddingBottom = 12;
            buildingPanel.style.display = DisplayStyle.None;
            buildingLabel = Text("", null, Weight.Regular);
            buildingLabel.style.whiteSpace = WhiteSpace.Normal;
            buildingPanel.Add(buildingLabel);
            var buttons = new VisualElement();
            buttons.style.flexDirection = FlexDirection.Row;
            buttons.style.marginTop = 10;
            buttons.Add(MenuUi.Button("Demolish", "pickaxe", false, () => tools.DemolishPinned()));
            buttons.Add(MenuUi.Button("Close", "chevron-down", false, () => tools.ClearPin()));
            buildingPanel.Add(buttons);

            // Modal layer
            modal = new VisualElement { name = "Modal" };
            Place(modal, 0, 0, 0, 0);
            modal.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            modal.style.alignItems = Align.Center;
            modal.style.justifyContent = Justify.Center;
            modal.style.display = DisplayStyle.None;
            modalCard = new VisualElement();
            modalCard.AddToClassList("ug-panel");
            modalCard.style.flexDirection = FlexDirection.Column;
            modalCard.style.flexWrap = Wrap.NoWrap;
            modalCard.style.width = 480;
            modalCard.style.position = Position.Relative;
            modalCard.style.paddingLeft = 28;
            modalCard.style.paddingRight = 28;
            modalCard.style.paddingTop = 24;
            modalCard.style.paddingBottom = 24;
            modalCard.style.alignItems = Align.Stretch;
            modal.Add(modalCard);
            root.Add(modal);
            solidPanels.Add(modal);

            // The overview button joins the left menu.
            VisualElement menu = root.Q("City management");
            if (menu != null)
            {
                overviewButton = IconButton("chart-no-axes-combined", false, () => SetOverview(overviewPanel.resolvedStyle.display == DisplayStyle.None),
                    "City overview: population, jobs, housing, money");
                overviewButton.style.marginTop = 6;
                menu.Add(overviewButton);
            }

            if (menu != null && AudioManager.Instance != null && AudioManager.Instance.HasRadio)
            {
                radioButton = IconButton("radio", false, ToggleRadio, "Radio: off. Click to tune in; right-click for the next track.");
                radioButton.style.marginTop = 6;
                radioButton.RegisterCallback<PointerDownEvent>(e => { if (e.button == 1) { AudioManager.Instance.NextRadioTrack(); Notify("Radio: " + AudioManager.Instance.RadioTrackName, 3f); } });
                SetOn(radioButton, "ug-btn--on", AudioManager.Instance.RadioOn);
                menu.Add(radioButton);
            }

            sim.MilestoneReached += OnMilestone;
        }

        private VisualElement radioButton;

        private void ToggleRadio()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) { return; }
            audio.SetRadio(!audio.RadioOn);
            SetOn(radioButton, "ug-btn--on", audio.RadioOn);
            Notify(audio.RadioOn ? "Radio on: " + audio.RadioTrackName + " (right-click the radio button for the next track)" : "Radio off.", 4f);
        }

        private void SetOverview(bool show)
        {
            overviewPanel.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (overviewButton != null) { SetOn(overviewButton, "ug-btn--on", show); }
            overviewRefreshAt = 0f;
        }

        /// <summary>Closes the overview and any dialog; true if something was closed (so Esc does not also open the pause menu).</summary>
        private bool CloseExtraPanels()
        {
            if (modalOpen) { CloseModal(); return true; }
            if (tools != null && tools.PinnedBuilding != null) { tools.ClearPin(); return true; }
            if (overviewPanel != null && overviewPanel.resolvedStyle.display != DisplayStyle.None) { SetOverview(false); return true; }
            return false;
        }

        private static string Money(double v) { return CitySimulation.FormatMoney(v); }

        private static string Whole(double v) { return Math.Round(v).ToString("N0", CultureInfo.InvariantCulture); }

        private string OverviewText()
        {
            EconomySnapshot s = sim.Economy.Snapshot;
            CityTreasury t = sim.Treasury;
            int houses = sim.CountBuildings(ZoneType.Residential) + sim.CountBuildings(ZoneType.DenseResidential);
            double housing = 0.0;
            foreach (Building b in sim.Buildings) { if (b.IsResidential) { housing += b.Residents; } }
            var m = new StringBuilder();
            m.Append("City overview (Esc closes)\n");
            m.Append("\nPeople\n");
            m.Append("Population: ").Append(Whole(s.Residents)).Append('\n');
            m.Append("Residential buildings: ").Append(houses).Append(", housing for ").Append(Whole(housing)).Append(" people\n");
            m.Append("Of working age: ").Append(Whole(s.Workers)).Append(", employed ").Append(Whole(s.Employed)).Append(", unemployed ").Append(Whole(s.Unemployed)).Append('\n');
            m.Append("\nJobs\n");
            m.Append("Jobs in the city: ").Append(Whole(s.Jobs)).Append(", filled ").Append(Whole(s.Employed)).Append(", empty ").Append(Whole(Math.Max(0.0, s.UnfilledJobs))).Append('\n');
            m.Append("Commercial buildings: ").Append(sim.CountBuildings(ZoneType.Commercial)).Append(", industrial: ").Append(sim.CountBuildings(ZoneType.Industrial)).Append('\n');
            m.Append("\nTrade\n");
            m.Append("Shoppers served: ").Append(Whole(s.ShopServed)).Append(" of ").Append(Whole(s.ShopDemand)).Append(" (shops can serve ").Append(Whole(s.ServiceCapacity)).Append(")\n");
            m.Append("Goods: ").Append(Whole(s.GoodsDelivered)).Append(" delivered of ").Append(Whole(s.GoodsDemand)).Append(" needed\n");
            m.Append("\nMoney\n");
            m.Append("Treasury: ").Append(Money(t.Balance)).Append('\n');
            m.Append("Income per week: ").Append(Money(t.WeeklyIncome)).Append('\n');
            m.Append("Upkeep per week: ").Append(Money(t.WeeklyUpkeep)).Append('\n');
            m.Append("Net per week: ").Append(t.WeeklyNet >= 0 ? "+" : "-").Append(Money(Math.Abs(t.WeeklyNet)));
            string advice = sim.Economy.Advice;
            if (!string.IsNullOrEmpty(advice)) { m.Append("\n\nNext: ").Append(advice); }
            return m.ToString();
        }

        private void RefreshExtraPanels()
        {
            if (overviewPanel == null) { return; }
            if (overviewPanel.resolvedStyle.display != DisplayStyle.None && Time.unscaledTime >= overviewRefreshAt)
            {
                overviewRefreshAt = Time.unscaledTime + 0.5f;
                SetText(overviewLabel, OverviewText());
            }

            ZoneType zone = tools.CurrentZone;
            if (zone != ZoneType.None)
            {
                if (zone != zoneCardShown || Time.unscaledTime >= zoneCardRefreshAt)
                {
                    zoneCardShown = zone;
                    zoneCardRefreshAt = Time.unscaledTime + 1f;
                    SetText(zoneCardLabel, ZoneGuide.Describe(sim, zone));
                }

                zoneCard.style.display = DisplayStyle.Flex;
            }
            else
            {
                zoneCardShown = ZoneType.None;
                zoneCard.style.display = DisplayStyle.None;
            }

            bool pinned = tools.PinnedBuilding != null && !modalOpen;
            buildingPanel.style.display = pinned ? DisplayStyle.Flex : DisplayStyle.None;
            if (pinned) { SetText(buildingLabel, tools.PinnedText); }
            if (tools.CurrentTool == ToolType.Inspect) { inspectPanel.style.display = pinned ? DisplayStyle.None : inspectPanel.style.display; }
        }

        // ------------------------------------------------------------ dialogs

        private void ShowModal(Action fill)
        {
            if (modalOpen) { modalQueue.Enqueue(fill); return; }
            modalOpen = true;
            modalCard.Clear();
            fill();
            modal.style.display = DisplayStyle.Flex;
            if (!clock.IsPaused) { modalResumeSpeed = clock.SpeedLevel; modalPaused = true; clock.SetSpeedLevel(0); }
            else { modalPaused = false; }
        }

        private void CloseModal()
        {
            if (!modalOpen) { return; }
            modalOpen = false;
            modal.style.display = DisplayStyle.None;
            if (modalQueue.Count > 0)
            {
                bool resume = modalPaused;
                int speed = modalResumeSpeed;
                ShowModal(modalQueue.Dequeue());
                if (resume) { modalPaused = true; modalResumeSpeed = speed; }
                return;
            }

            if (modalPaused && clock.IsPaused) { clock.SetSpeedLevel(Mathf.Max(1, modalResumeSpeed)); }
            modalPaused = false;
        }

        private Label ModalText(string text, string classes, MenuUi.Weight weight, float marginTop)
        {
            Label label = MenuUi.Text(text, classes, weight);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.marginTop = marginTop;
            return label;
        }

        /// <summary>Introduction for a new city: what the game is about, what to do first, the main controls. Time stands still until it is closed.</summary>
        public void ShowWelcome()
        {
            ShowModal(() =>
            {
                modalCard.Add(ModalText("Welcome, mayor", "ug-text--title", MenuUi.Weight.SemiBold, 0));
                modalCard.Add(ModalText("Grow a small town into a city. Your goal: reach population milestones (100, 1,000, 5,000 ...). Each one unlocks something new, like hospitals, fire stations, apartment blocks and schools.", null, MenuUi.Weight.Regular, 10));
                modalCard.Add(ModalText("How a city grows", null, MenuUi.Weight.SemiBold, 14));
                modalCard.Add(ModalText("1. Lay roads (Road tool). Roads cost money to build and to keep.\n2. Paint zones beside them: homes, shops and offices, factories. Buildings grow there by themselves when the city wants them (see the R / C / I demand bars).\n3. People need jobs, jobs need people, shops need goods from factories. The overview button on the left shows how you are doing.\n4. Once the city has 100 residents every building needs power, water and sewage: build a power plant, water tower and sewage outlet and connect them with cables and pipes.", "ug-text--soft", MenuUi.Weight.Regular, 6));
                modalCard.Add(ModalText("Click any building to see what it does or to demolish it. Time: Space pauses, the arrows change speed. Press F1 for all controls.", "ug-text--soft", MenuUi.Weight.Regular, 10));
                VisualElement go = MenuUi.Button("Start building", "play", true, CloseModal);
                go.style.marginTop = 16;
                modalCard.Add(go);
            });
        }

        private void OnMilestone(int index)
        {
            if (index < 0 || index >= CityMilestones.Targets.Length) { return; }
            ShowModal(() =>
            {
                modalCard.Add(ModalText("Milestone reached!", "ug-text--accent", MenuUi.Weight.SemiBold, 0));
                modalCard.Add(ModalText(CityMilestones.Targets[index].ToString("N0", CultureInfo.InvariantCulture) + " residents", "ug-text--title", MenuUi.Weight.SemiBold, 6));
                modalCard.Add(ModalText("Your city keeps growing. Well done!", null, MenuUi.Weight.Regular, 8));
                Feature[] unlocks = CityMilestones.Unlocks(index);
                if (unlocks.Length > 0)
                {
                    modalCard.Add(ModalText("New:", null, MenuUi.Weight.SemiBold, 14));
                    foreach (Feature f in unlocks)
                    {
                        modalCard.Add(ModalText("- " + UnlockText(f), "ug-text--soft", MenuUi.Weight.Regular, 4));
                    }
                }

                if (index == 0 && sim.RequireUtilities)
                {
                    modalCard.Add(ModalText("From now on every new building needs power, water and sewage. Build a power plant, water tower and sewage outlet and connect them with cables and pipes.", "ug-text--soft", MenuUi.Weight.Regular, 10));
                }

                int next = index + 1;
                if (next < CityMilestones.Targets.Length)
                {
                    modalCard.Add(ModalText("Next goal: " + CityMilestones.Targets[next].ToString("N0", CultureInfo.InvariantCulture) + " residents.", null, MenuUi.Weight.Medium, 12));
                }

                VisualElement go = MenuUi.Button("Continue", "play", true, CloseModal);
                go.style.marginTop = 16;
                modalCard.Add(go);
            });
        }

        private static string UnlockText(Feature f)
        {
            switch (f)
            {
                case Feature.Hospital: return "Hospital (Services toolbar): " + CivicInfo.Description(BuildingShape.Hospital);
                case Feature.PoliceStation: return "Police station (Services toolbar): " + CivicInfo.Description(BuildingShape.PoliceStation);
                case Feature.FireStation: return "Fire station (Services toolbar): " + CivicInfo.Description(BuildingShape.FireStation);
                case Feature.School: return "School (Services toolbar): " + CivicInfo.Description(BuildingShape.School);
                default: return "Dense residential zone: apartment blocks and high-rises with many homes on little land.";
            }
        }
    }
}
