using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UrbanGenesis.Simulation;

namespace UrbanGenesis.Game
{
    /// <summary>How the road tool draws.</summary>
    public enum RoadMode
    {
        /// <summary>Press where the road starts, drag, release where it ends.</summary>
        Straight,

        /// <summary>Click the start, click a point the road should bend through, click the end.</summary>
        Curved
    }

    /// <summary>
    /// Turns mouse input into commands for the simulation. Pick a tool (toolbar or keys 1 to 5):
    ///   Road      Straight: press, drag, release.  Curved (toggle with C): click start, click a point to bend through, click end.
    ///             A road can start or end in open ground, on a junction, or on another road (it joins there).
    ///             Roads never cross. If buildings are in the way the preview turns orange and the road is only built
    ///             (demolishing them) if Shift is held when you finish it.
    ///   Zone      Paint with a round brush; only lots beside roads exist, up to four rows deep.
    ///             Fill (toggle with F): click a lot to zone that whole side of the road, all rows, up to the next junction.
    ///   Bulldoze  Paint to clear buildings and zoning; click a road to remove it.
    /// [ and ] change the brush size. While you aim, a coloured preview shows what will happen.
    /// Esc (or right-click) cancels a road in progress, or drops the tool.
    /// </summary>
    public sealed class ToolController : MonoBehaviour
    {
        public const float MinBrush = 4f;
        public const float MaxBrush = 48f;
        private const float BrushStep = 4f;
        private const float ResultMessageSeconds = 3f;

        private static readonly Color BulldozeHighlight = new Color(1.00f, 0.45f, 0.20f, 0.60f);

        private CitySimulation sim;
        private CameraRig rig;
        private CityRenderer cityRenderer;
        private HudToolbar hud;

        // Road drawing
        private bool pipeDrawing;         // water pipe tool: a start point is set, the next click lays the pipe
        private Vec2 pipeStart;
        private int roadStage;            // 0 = nothing placed, 1 = start placed, 2 = start and bend placed (curved only)
        private Vec2 roadStart;
        private Vec2 roadBend;

        // Painting (zone and bulldoze)
        private bool painting;
        private int paintedCount;

        // What the preview currently shows, so it is only rebuilt when something changed.
        private bool previewShown;
        private Vec2 shownPoint;
        private int shownRevision = -1;
        private int shownStage = -1;
        private ToolType shownTool;
        private float shownBrush;
        private RoadMode shownMode;
        private bool shownFill;
        private bool shownShift;

        private string liveText = "";
        private string resultText = "";
        private float resultUntil;

        public ToolType CurrentTool { get; private set; }
        public RoadMode RoadMode { get; private set; }

        /// <summary>While true (a menu is open) the tools ignore the keyboard and mouse.</summary>
        public bool InputBlocked { get; set; }

        /// <summary>The frame in which Esc was used to cancel something here, so the pause menu does not also open.</summary>
        public int EscapeUsedFrame { get; private set; } = -1;

        /// <summary>Street or highway: what the road tool builds next.</summary>
        public RoadType RoadType { get; private set; }

        /// <summary>When on, the zone tools fill a whole side of a road with one click instead of painting with the brush.</summary>
        public bool FillMode { get; private set; }

        public bool IsZoneTool
        {
            get { return ZoneForTool(CurrentTool) != ZoneType.None || CurrentTool == ToolType.ZoneClear; }
        }
        public float BrushRadius { get; private set; }

        /// <summary>Which civic building the Facility tool places.</summary>
        public BuildingShape FacilityShape { get; private set; }

        /// <summary>Which line the Utility tool lays.</summary>
        public UtilityKind UtilityKind { get; private set; }

        public void SelectFacility(BuildingShape shape)
        {
            FacilityShape = shape;
            SetTool(ToolType.Facility);
        }

        public void SelectUtility(UtilityKind kind)
        {
            UtilityKind = kind;
            pipeDrawing = false;
            SetTool(ToolType.Utility);
        }

        /// <summary>Raised just before the player changes the city, so the game can remember the old state for Undo.</summary>
        public event System.Action BeforeChange;

        /// <summary>Raised when a change that was announced turned out to change nothing (the remembered state is dropped again).</summary>
        public event System.Action ChangeDiscarded;

        private void AnnounceChange()
        {
            System.Action handler = BeforeChange;
            if (handler != null) { handler(); }
        }

        private void DiscardChange()
        {
            System.Action handler = ChangeDiscarded;
            if (handler != null) { handler(); }
        }

        private string armedKey = "";
        private float armedUntil;

        /// <summary>
        /// Asks the player to click twice for something that destroys things: the first click shows the message,
        /// the same click again within a few seconds returns true.
        /// </summary>
        private bool Confirmed(string key, string message)
        {
            if (armedKey == key && Time.unscaledTime < armedUntil)
            {
                armedKey = "";
                return true;
            }

            armedKey = key;
            armedUntil = Time.unscaledTime + 6f;
            ShowResult(message + " Click again to confirm.");
            return false;
        }

        /// <summary>Traffic, so the Inspect tool can show how many vehicles are on a road.</summary>
        public UrbanGenesis.Simulation.Traffic.CityTraffic Traffic { get; set; }

        /// <summary>Facts about whatever the Inspect tool points at (empty when it points at nothing).</summary>
        public string InspectText { get; private set; }

        /// <summary>Short message for the toolbar: what the current aim would do, or what the last action did.</summary>
        public string StatusText
        {
            get
            {
                if (Time.unscaledTime < resultUntil) { return resultText; }
                if (!string.IsNullOrEmpty(liveText)) { return liveText; }
                return DefaultHint();
            }
        }

        /// <summary>What to do next with the selected tool, shown when nothing else is going on.</summary>
        private string DefaultHint()
        {
            switch (CurrentTool)
            {
                case ToolType.Road:
                    return roadStage > 0 ? "Click to place the next point. Right-click or Esc cancels." : RoadFacts(RoadType) + " Click to start.";
                case ToolType.Junction: return "Click a junction to change its lights and lane connections.";
                case ToolType.Facility: return CivicInfo.Name(FacilityShape) + ": " + CivicInfo.Description(FacilityShape);
                case ToolType.Utility:
                    if (UtilityKind == UtilityKind.Power) { return "Click to start a power cable, click again to lay it. Esc stops."; }
                    return pipeDrawing ? "Click to lay the pipe to there and carry on. Right-click or Esc stops." : "Click to start a water pipe anywhere. Pipes that cross or touch are joined.";
                case ToolType.Inspect: return "Point at a building or a road to see its details.";
                case ToolType.Upgrade: return RoadFacts(UpgradeType) + " Click a road to rebuild it (you pay the difference). It is closed for " + CitySimulation.UpgradeWorkDays + " days, then changes type.";
                case ToolType.Bulldoze: return "Click or drag to demolish. Roads, cables, pipes and civic buildings refund half their price; zoned buildings were free.";
                case ToolType.ZoneClear: return "Drag over zoned land to clear zoning. Esc leaves the tool.";
                case ToolType.None: return "";
                default: return IsZoneTool ? "Drag next to a road to paint a zone. The tool stays selected, Esc leaves it." : "";
            }
        }

        private string RoadFacts(RoadType type)
        {
            return RoadSpecs.Name(type) + " (" + RoadSpecs.LaneLabel(type) + ", " + (int)RoadSpecs.Width(type) + " m): "
                + RoadSpecs.Description(type) + " " + CitySimulation.FormatMoney(sim.Treasury.BuildCostPerMetreOf(type)) + " per metre, upkeep "
                + CitySimulation.FormatMoney(sim.Treasury.UpkeepPerMetreOf(type)) + "/m a week.";
        }

        /// <summary>Shows or hides the traffic overlay (roads coloured by how full they are).</summary>
        public void ToggleTrafficOverlay()
        {
            cityRenderer.SetCongestionVisible(!cityRenderer.CongestionVisible);
        }

        public bool TrafficOverlayOn { get { return cityRenderer.CongestionVisible; } }

        /// <summary>
        /// Size of the road being drawn, as text for a tag beside the cursor (empty when no road is being drawn).
        /// First line: length in metres. Second line: the same length in lots, so it can be compared with the buildings.
        /// </summary>
        public string MeasureText { get; private set; }

        public bool IsBrushTool
        {
            get { return CurrentTool == ToolType.Bulldoze || IsZoneTool; }
        }

        public void Init(CitySimulation simulation, CameraRig cameraRig, CityRenderer renderer, HudToolbar toolbar)
        {
            sim = simulation;
            rig = cameraRig;
            cityRenderer = renderer;
            hud = toolbar;
            BrushRadius = 12f;
        }

        public void SetTool(ToolType tool)
        {
            if (tool != ToolType.Junction)
            {
                SelectedJunction = null;
            }

            CancelRoad();
            painting = false;
            CurrentTool = tool;
            liveText = "";
            InspectText = "";
            PinnedBuilding = null;
            PinnedText = "";
            HidePreview();
            cityRenderer.SetLotGridVisible(IsBrushTool);
        }

        public void SetRoadMode(RoadMode mode)
        {
            CancelRoad();
            RoadMode = mode;
            HidePreview();
        }

        /// <summary>The type the Upgrade tool rebuilds roads as.</summary>
        public RoadType UpgradeType { get; private set; } = RoadType.Avenue;

        public void SetUpgradeType(RoadType type)
        {
            UpgradeType = type;
            HidePreview();
        }

        public void SetRoadType(RoadType type)
        {
            CancelRoad();
            RoadType = type;
            HidePreview();
        }

        public void SetFillMode(bool on)
        {
            FillMode = on;
            painting = false;
            HidePreview();
        }

        public void ChangeBrush(int direction)
        {
            BrushRadius = Mathf.Clamp(BrushRadius + direction * BrushStep, MinBrush, MaxBrush);
            shownBrush = -1f;
        }


        // ------------------------------------------------------------ settings kept across undo

        /// <summary>The player's tool choices (brush size, road type...), so Undo can rebuild the city without resetting them.</summary>
        public struct Settings
        {
            public float Brush;
            public RoadMode Mode;
            public RoadType Road;
            public RoadType Upgrade;
            public BuildingShape Facility;
            public UtilityKind Utility;
            public bool Fill;
        }

        public Settings CaptureSettings()
        {
            return new Settings { Brush = BrushRadius, Mode = RoadMode, Road = RoadType, Upgrade = UpgradeType, Facility = FacilityShape, Utility = UtilityKind, Fill = FillMode };
        }

        public void RestoreSettings(Settings s)
        {
            BrushRadius = s.Brush;
            shownBrush = -1f;
            SetRoadMode(s.Mode);
            SetRoadType(s.Road);
            SetUpgradeType(s.Upgrade);
            FacilityShape = s.Facility;
            UtilityKind = s.Utility;
            SetFillMode(s.Fill);
        }

        /// <summary>The zone the current tool paints (None for other tools).</summary>
        public ZoneType CurrentZone { get { return ZoneForTool(CurrentTool); } }

        // ------------------------------------------------------------ clicking a building

        /// <summary>The building the player clicked (with no tool or the Inspect tool); its details and a Demolish button show in the HUD.</summary>
        public Building PinnedBuilding { get; private set; }

        /// <summary>Details of the pinned building, kept up to date (empty when nothing is pinned).</summary>
        public string PinnedText { get; private set; } = "";

        private Vector2 pressAt;
        private bool pressCounts;

        public void ClearPin()
        {
            if (PinnedBuilding == null) { return; }
            PinnedBuilding = null;
            PinnedText = "";
            HidePreview();
        }

        private void HandleSelectClick(Mouse mouse)
        {
            Vector2 pointer = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressAt = pointer;
                pressCounts = hud == null || !hud.ContainsScreenPoint(pointer);
            }

            if (mouse.leftButton.wasReleasedThisFrame && pressCounts)
            {
                pressCounts = false;
                if ((pointer - pressAt).magnitude <= 6f)
                {
                    Vec2 ground;
                    Building b;
                    if (TryPick(pointer, out ground) && sim.TryGetBuildingAt(ground, out b))
                    {
                        PinnedBuilding = b;
                        cityRenderer.BeginPreview();
                        cityRenderer.PreviewQuad(b.Footprint, CityPalette.PreviewValid);
                        cityRenderer.EndPreview();
                    }
                    else
                    {
                        ClearPin();
                    }
                }
            }

            if (PinnedBuilding != null)
            {
                if (sim.GetBuilding(PinnedBuilding.Id) != PinnedBuilding) { ClearPin(); }
                else { PinnedText = Inspector.DescribeBuilding(sim, PinnedBuilding, Traffic); }
            }
        }

        /// <summary>Demolishes the pinned building (civic buildings give half their price back).</summary>
        public void DemolishPinned()
        {
            Building b = PinnedBuilding;
            if (b == null) { return; }
            AnnounceChange();
            int changed = sim.Bulldoze(b.Center, 1.0, false);
            ClearPin();
            if (changed == 0) { DiscardChange(); ShowResult("That building could not be demolished."); }
            else { ShowResult("Building demolished."); }
        }

        public static string ToolLabel(ToolType tool)
        {
            switch (tool)
            {
                case ToolType.Road: return "Road";
                case ToolType.ZoneResidential: return "Residential";
                case ToolType.ZoneCommercial: return "Commercial";
                case ToolType.ZoneIndustrial: return "Industrial";
                case ToolType.Bulldoze: return "Bulldoze";
                case ToolType.Junction: return "Junctions";
                case ToolType.Upgrade: return "Upgrade";
                case ToolType.ZoneClear: return "Clear zoning";
                case ToolType.ZoneDense: return "Dense residential";
                case ToolType.Facility: return "Services";
                case ToolType.Utility: return "Cables and pipes";
                default: return "None";
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (sim == null || rig == null || rig.Camera == null || keyboard == null || mouse == null || InputBlocked)
            {
                return;
            }

            bool roadBusy = roadStage > 0 || pipeDrawing;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (PinnedBuilding != null) { ClearPin(); EscapeUsedFrame = Time.frameCount; }
                if (roadBusy || painting || CurrentTool != ToolType.None)
                {
                    EscapeUsedFrame = Time.frameCount;
                }

                if (roadBusy || painting)
                {
                    CancelRoad();
                    painting = false;
                    liveText = "";
                    HidePreview();
                }
                else
                {
                    SetTool(ToolType.None);
                }
            }

            if (mouse.rightButton.wasPressedThisFrame && roadBusy)
            {
                CancelRoad();
                HidePreview();
            }

            if (!roadBusy && !painting)
            {
                HandleHotkeys(keyboard);
            }

            if (CurrentTool == ToolType.None)
            {
                HandleSelectClick(mouse);
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();
            bool overHud = hud != null && hud.ContainsScreenPoint(pointer);

            Vec2 ground;
            bool picked = TryPick(pointer, out ground);
            bool onMap = picked && !overHud && sim.Roads.WorldBounds.Contains(ground);

            if (CurrentTool == ToolType.Road)
            {
                UpdateRoad(mouse, onMap, ground);
            }
            else if (CurrentTool == ToolType.Junction)
            {
                UpdateJunction(mouse, onMap, ground);
            }
            else if (CurrentTool == ToolType.Upgrade)
            {
                UpdateUpgrade(mouse, onMap, ground);
            }
            else if (CurrentTool == ToolType.Inspect)
            {
                UpdateInspect(onMap, ground);
                HandleSelectClick(mouse);
            }
            else if (CurrentTool == ToolType.Facility)
            {
                UpdateFacility(mouse, onMap, ground);
            }
            else if (CurrentTool == ToolType.Utility)
            {
                UpdateUtility(mouse, onMap, ground);
            }
            else
            {
                UpdateBrush(mouse, onMap, ground);
            }
        }

        private void HandleHotkeys(Keyboard keyboard)
        {
            if (keyboard.digit1Key.wasPressedThisFrame) { SetTool(ToolType.Road); }
            else if (keyboard.digit2Key.wasPressedThisFrame) { SetTool(ToolType.ZoneResidential); }
            else if (keyboard.digit3Key.wasPressedThisFrame) { SetTool(ToolType.ZoneCommercial); }
            else if (keyboard.digit4Key.wasPressedThisFrame) { SetTool(ToolType.ZoneIndustrial); }
            else if (keyboard.digit5Key.wasPressedThisFrame) { SetTool(ToolType.Bulldoze); }
            else if (keyboard.digit8Key.wasPressedThisFrame) { SetTool(ToolType.ZoneClear); }

            if (keyboard.oKey.wasPressedThisFrame) { ToggleTrafficOverlay(); }

            if (keyboard.cKey.wasPressedThisFrame)
            {
                SetRoadMode(RoadMode == RoadMode.Straight ? RoadMode.Curved : RoadMode.Straight);
            }

            if (keyboard.digit6Key.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame) { SetTool(ToolType.Junction); }
            if (keyboard.digit7Key.wasPressedThisFrame || keyboard.uKey.wasPressedThisFrame) { SetTool(ToolType.Upgrade); }
            if (keyboard.digit9Key.wasPressedThisFrame || keyboard.iKey.wasPressedThisFrame) { SetTool(ToolType.Inspect); }

            if (keyboard.hKey.wasPressedThisFrame)
            {
                // Cycle through the road types.
                int next = (System.Array.IndexOf(RoadSpecs.All, RoadType) + 1) % RoadSpecs.All.Length;
                SetRoadType(RoadSpecs.All[next]);
            }

            if (keyboard.tKey.wasPressedThisFrame && CurrentTool == ToolType.Junction)
            {
                ToggleSelectedLights();
            }

            if (keyboard.fKey.wasPressedThisFrame)
            {
                SetFillMode(!FillMode);
            }

            if (keyboard.leftBracketKey.wasPressedThisFrame) { ChangeBrush(-1); }
            if (keyboard.rightBracketKey.wasPressedThisFrame) { ChangeBrush(1); }
        }

        // ------------------------------------------------------------ picking

        private bool TryPick(Vector2 screenPoint, out Vec2 ground)
        {
            Ray ray = rig.Camera.ScreenPointToRay(screenPoint);
            var plane = new Plane(Vector3.up, Vector3.zero);

            float distance;
            if (plane.Raycast(ray, out distance))
            {
                ground = CityMetrics.ToGround(ray.GetPoint(distance));
                return true;
            }

            ground = Vec2.Zero;
            return false;
        }

        // ------------------------------------------------------------ junctions

        private const double JunctionPickRadius = 26.0;
        private static readonly Color JunctionHover = new Color(1f, 1f, 1f, 0.45f);
        private static readonly Color JunctionSelected = new Color(0.44f, 0.72f, 1f, 0.9f);

        /// <summary>The intersection picked with the Junctions tool (null if none).</summary>
        public RoadNode SelectedJunction { get; private set; }

        /// <summary>Switches the selected intersection's traffic lights on or off.</summary>
        public void ToggleSelectedLights()
        {
            if (SelectedJunction == null || !SelectedJunction.IsIntersection)
            {
                return;
            }

            if (!SelectedJunction.CanHaveTrafficLights)
            {
                ShowResult("Highway ramps flow freely: no traffic lights here");
                return;
            }

            bool turnOn = SelectedJunction.TrafficLightsOff;
            AnnounceChange();
            sim.SetTrafficLights(SelectedJunction, turnOn);
            ShowResult(turnOn ? "Traffic lights switched on" : "Traffic lights switched off");
        }

        private const double LaneMarkerPickRadius = 2.6;
        private const double LaneMarkerDrawRadius = 1.8;
        private static readonly Color LaneIdle = new Color(1f, 1f, 1f, 0.55f);
        private static readonly Color LaneAllowed = new Color(0.30f, 0.90f, 0.50f, 0.85f);
        private static readonly Color LaneBlocked = new Color(0.95f, 0.30f, 0.28f, 0.85f);

        /// <summary>The road whose lane is being edited at the selected junction (null if no lane is picked).</summary>
        public RoadSegment SelectedLaneRoad { get; private set; }

        /// <summary>Which lane of <see cref="SelectedLaneRoad"/> (0 = the outermost, beside the kerb).</summary>
        public int SelectedLane { get; private set; }

        /// <summary>Lets every lane at the selected junction go everywhere again.</summary>
        public void ResetSelectedLanes()
        {
            if (SelectedJunction == null)
            {
                return;
            }

            sim.ResetLaneTurns(SelectedJunction);
            ShowResult("Lane connections reset");
        }

        private double LaneMarkerDistance(RoadNode node)
        {
            return JunctionRadius(node) + 7.0;
        }

        private void SelectJunction(RoadNode node)
        {
            if (node != SelectedJunction)
            {
                SelectedLaneRoad = null;
            }

            SelectedJunction = node;
        }

        private void UpdateFacility(Mouse mouse, bool onMap, Vec2 p)
        {
            cityRenderer.BeginPreview();
            FacilityPlan plan = null;
            if (onMap)
            {
                plan = sim.PlanFacility(FacilityShape, p);
                if (plan.Footprint != null)
                {
                    cityRenderer.PreviewQuad(plan.Footprint, plan.IsValid ? CityPalette.PreviewValid : CityPalette.PreviewInvalid);
                }
            }

            cityRenderer.EndPreview();
            previewShown = true;
            shownTool = ToolType.None;

            string name = CivicInfo.Name(FacilityShape);
            if (plan == null)
            {
                liveText = name + " (" + CitySimulation.FormatMoney(CivicInfo.Cost(FacilityShape)) + "): point at the land beside a road";
            }
            else if (!plan.IsValid)
            {
                liveText = plan.Error;
            }
            else
            {
                liveText = name + ": " + CitySimulation.FormatMoney(plan.Cost) + ". Click to build. " + CivicInfo.Description(FacilityShape);
            }

            if (plan != null && plan.IsValid && onMap && mouse.leftButton.wasPressedThisFrame)
            {
                AnnounceChange();
                Building built = sim.PlaceFacility(plan);
                if (built == null) { DiscardChange(); }
                ShowResult(built != null ? name + " built." : "Could not build here.");
            }
        }

        private string LineName { get { return UtilityKind == UtilityKind.Power ? "Power cable" : "Water pipe"; } }

        private void UpdatePipe(Mouse mouse, bool onMap, Vec2 p)
        {
            cityRenderer.BeginPreview();
            PipePlan plan = null;
            Vec2 snapped = onMap ? sim.SnapPipePoint(p, UtilityKind) : p;
            if (onMap && pipeDrawing)
            {
                plan = sim.PlanPipe(pipeStart, p, UtilityKind);
                cityRenderer.PreviewRibbonAbove(new[] { plan.A, plan.B }, 1.5, plan.IsValid ? CityPalette.PreviewValid : CityPalette.PreviewInvalid);
                foreach (RoadSegment road in plan.Crossed)
                {
                    cityRenderer.PreviewRibbon(road.Curve.Sample(4.0), road.HalfWidth, BulldozeHighlight);
                }
            }
            else if (onMap)
            {
                cityRenderer.PreviewDisc(snapped, 3.0, CityPalette.PreviewValid);
            }

            cityRenderer.EndPreview();
            previewShown = true;
            shownTool = ToolType.None;

            if (!onMap)
            {
                liveText = pipeDrawing ? LineName + ": point at the map" : "";
            }
            else if (plan == null)
            {
                liveText = LineName + " (" + CitySimulation.FormatMoney(sim.Treasury.UtilityCost(100.0, UtilityKind) / 100.0) + " per metre): click to start";
            }
            else if (!plan.IsValid)
            {
                liveText = plan.Error;
            }
            else
            {
                liveText = LineName + ", " + (int)plan.Length + " m: " + CitySimulation.FormatMoney(plan.Cost)
                    + (plan.Crossed.Count > 0 ? ". Closes " + plan.Crossed.Count + (plan.Crossed.Count == 1 ? " road" : " roads") + " for " + CitySimulation.UtilityWorkDays + " days (orange)" : ". No road is in the way")
                    + ". Click to lay it.";
            }

            if (!onMap || !mouse.leftButton.wasPressedThisFrame)
            {
                return;
            }

            if (!pipeDrawing)
            {
                pipeStart = snapped;
                pipeDrawing = true;
                return;
            }

            if (plan == null || !plan.IsValid)
            {
                return;
            }

            AnnounceChange();
            string error = sim.LayPipe(pipeStart, p, UtilityKind);
            if (error != null)
            {
                DiscardChange();
                ShowResult(error);
                return;
            }

            pipeStart = plan.B;
            ShowResult(plan.Crossed.Count > 0
                ? LineName + " is being laid. " + plan.Crossed.Count + (plan.Crossed.Count == 1 ? " road is" : " roads are") + " closed for " + CitySimulation.UtilityWorkDays + " days."
                : LineName + " laid.");
        }

        private void UpdateUtility(Mouse mouse, bool onMap, Vec2 p)
        {
            UpdatePipe(mouse, onMap, p);
        }

        private void UpdateInspect(bool onMap, Vec2 p)
        {
            string text = "";
            if (onMap)
            {
                Building building;
                if (sim.TryGetBuildingAt(p, out building))
                {
                    text = Inspector.DescribeBuilding(sim, building, Traffic);
                }
                else
                {
                    double along;
                    RoadSegment near = sim.Roads.FindSegmentNear(p, RoadSpecs.MaxHalfWidth, out along);
                    if (near != null && near.Curve.DistanceTo(p) <= near.HalfWidth + 1.0)
                    {
                        text = Inspector.DescribeRoad(sim, Traffic, near);
                    }
                }
            }

            InspectText = text;
            liveText = text.Length == 0 ? "Inspect: point at a building or a road." : "";
        }

        private void UpdateUpgrade(Mouse mouse, bool onMap, Vec2 p)
        {
            RoadSegment hover = null;
            if (onMap)
            {
                double along;
                RoadSegment near = sim.Roads.FindSegmentNear(p, RoadSpecs.MaxHalfWidth, out along);
                if (near != null && near.Curve.DistanceTo(p) <= near.HalfWidth + 1.0)
                {
                    hover = near;
                }
            }

            cityRenderer.BeginPreview();
            CitySimulation.UpgradePlan plan = null;
            if (hover != null)
            {
                plan = sim.PlanUpgrade(hover, UpgradeType);
                Color color = !plan.IsValid ? CityPalette.PreviewInvalid : plan.Demolitions.Count > 0 ? BulldozeHighlight : CityPalette.PreviewValid;
                cityRenderer.PreviewRibbon(hover.Curve.Sample(4.0), RoadSpecs.HalfWidth(UpgradeType), color);
                if (plan.IsValid)
                {
                    for (int i = 0; i < plan.Demolitions.Count; i++)
                    {
                        cityRenderer.PreviewQuad(plan.Demolitions[i].Footprint, BulldozeHighlight);
                    }
                }
            }

            cityRenderer.EndPreview();
            previewShown = true;
            shownTool = ToolType.None;

            string target = RoadSpecs.Name(UpgradeType).ToLowerInvariant();
            if (plan == null)
            {
                liveText = "Upgrade: point at a road to rebuild it as a " + target + " (pick the type above)";
            }
            else if (!plan.IsValid)
            {
                liveText = plan.Error;
            }
            else
            {
                string text = "Rebuild as " + target + ": " + CitySimulation.FormatMoney(plan.Cost);
                if (plan.Demolitions.Count > 0)
                {
                    text += "  ·  demolishes " + plan.Demolitions.Count + (plan.Demolitions.Count == 1 ? " building" : " buildings");
                }

                liveText = text;
            }

            if (hover != null && plan != null && plan.IsValid && onMap && mouse.leftButton.wasPressedThisFrame)
            {
                if (plan.Demolitions.Count > 0 && !Confirmed("upgrade" + hover.Id,
                    "This demolishes " + plan.Demolitions.Count + (plan.Demolitions.Count == 1 ? " building." : " buildings.")))
                {
                    return;
                }

                AnnounceChange();
                string error = sim.UpgradeRoad(hover, UpgradeType);
                if (error != null) { DiscardChange(); }
                ShowResult(error ?? "Roadworks started: closed for " + CitySimulation.UpgradeWorkDays + " days, then rebuilt as a " + target + ".");
                shownRevision = -1;
            }
        }

        private void UpdateJunction(Mouse mouse, bool onMap, Vec2 p)
        {
            if (SelectedJunction != null && !SelectedJunction.IsIntersection)
            {
                SelectJunction(null); // a road was bulldozed and it is no longer an intersection
            }

            if (SelectedLaneRoad != null && (SelectedJunction == null || !SelectedJunction.Segments.Contains(SelectedLaneRoad)))
            {
                SelectedLaneRoad = null;
            }

            RoadNode hover = onMap ? sim.Roads.FindIntersectionNear(p, JunctionPickRadius) : null;
            if (onMap && mouse.leftButton.wasPressedThisFrame)
            {
                HandleJunctionClick(p, hover);
            }

            cityRenderer.BeginPreview();
            if (hover != null && hover != SelectedJunction)
            {
                cityRenderer.PreviewRing(hover.Position, JunctionRadius(hover) + 3.0, 1.5, JunctionHover);
            }

            if (SelectedJunction != null)
            {
                cityRenderer.PreviewRing(SelectedJunction.Position, JunctionRadius(SelectedJunction) + 3.0, 2.2, JunctionSelected);
                DrawLaneMarkers(SelectedJunction);
            }

            cityRenderer.EndPreview();
            previewShown = true;
            shownTool = ToolType.None; // so the cached-preview check never treats this as an up-to-date road/brush preview

            if (SelectedJunction == null)
            {
                liveText = "Junctions: click an intersection to select it";
            }
            else if (SelectedLaneRoad == null)
            {
                liveText = "Junction: T switches the lights. Click a lane marker (white dot) to choose where that lane can go";
            }
            else
            {
                liveText = "Lane " + (SelectedLane + 1) + " of " + RoadSpecs.Name(SelectedLaneRoad.Type).ToLowerInvariant() + ": click a green or red marker (one per lane of the road) to join or cut that connection";
            }
        }

        private void HandleJunctionClick(Vec2 p, RoadNode hover)
        {
            RoadNode node = SelectedJunction;
            if (node != null)
            {
                double distance = LaneMarkerDistance(node);

                // 1. An exit marker (one per lane of each road it can enter): join that lane to the picked one, or cut the link.
                if (SelectedLaneRoad != null)
                {
                    RoadSegment hitRoad = null;
                    int hitLane = 0;
                    double nearest = LaneMarkerPickRadius;
                    foreach (RoadSegment to in node.Segments)
                    {
                        if (!node.IsTurnPossible(SelectedLaneRoad, to))
                        {
                            continue;
                        }

                        int exitLanes = node.LeavingLanes(to);
                        for (int l = 0; l < exitLanes; l++)
                        {
                            double d = Vec2.Distance(LaneGeometry.LeavingLane(to, node, l, distance), p);
                            if (d <= nearest) { nearest = d; hitRoad = to; hitLane = l; }
                        }
                    }

                    if (hitRoad != null)
                    {
                        string error;
                        bool allow = !node.IsLaneConnected(SelectedLaneRoad, SelectedLane, hitRoad, hitLane);
                        AnnounceChange();
                        if (!sim.SetLaneConnection(node, SelectedLaneRoad, SelectedLane, hitRoad, hitLane, allow, out error))
                        {
                            DiscardChange();
                            ShowResult(error);
                        }

                        return;
                    }
                }

                // 2. A lane marker: pick that lane (click it again to put it down).
                foreach (RoadSegment arm in node.Segments)
                {
                    int lanes = node.ArrivingLanes(arm);
                    for (int lane = 0; lane < lanes; lane++)
                    {
                        if (Vec2.Distance(LaneGeometry.ArrivingLane(arm, node, lane, distance), p) <= LaneMarkerPickRadius)
                        {
                            if (SelectedLaneRoad == arm && SelectedLane == lane)
                            {
                                SelectedLaneRoad = null;
                            }
                            else
                            {
                                SelectedLaneRoad = arm;
                                SelectedLane = lane;
                            }

                            return;
                        }
                    }
                }
            }

            // 3. Anything else: pick that intersection, or nothing.
            SelectJunction(hover);
        }

        private void DrawLaneMarkers(RoadNode node)
        {
            double distance = LaneMarkerDistance(node);
            foreach (RoadSegment arm in node.Segments)
            {
                int lanes = node.ArrivingLanes(arm);
                for (int lane = 0; lane < lanes; lane++)
                {
                    bool picked = arm == SelectedLaneRoad && lane == SelectedLane;
                    cityRenderer.PreviewDisc(LaneGeometry.ArrivingLane(arm, node, lane, distance), picked ? LaneMarkerDrawRadius * 1.35 : LaneMarkerDrawRadius, picked ? JunctionSelected : LaneIdle);
                }
            }

            if (SelectedLaneRoad == null)
            {
                return;
            }

            Vec2 from = LaneGeometry.ArrivingLane(SelectedLaneRoad, node, SelectedLane, distance);
            foreach (RoadSegment to in node.Segments)
            {
                if (!node.IsTurnPossible(SelectedLaneRoad, to))
                {
                    continue;
                }

                int exitLanes = node.LeavingLanes(to);
                for (int l = 0; l < exitLanes; l++)
                {
                    Vec2 exit = LaneGeometry.LeavingLane(to, node, l, distance);
                    Color color = node.IsLaneConnected(SelectedLaneRoad, SelectedLane, to, l) ? LaneAllowed : LaneBlocked;
                    var path = new RoadCurve(from, node.Position, exit);
                    cityRenderer.PreviewRibbon(path.Sample(2.0), 0.45, color);
                    cityRenderer.PreviewDisc(exit, LaneMarkerDrawRadius * 1.25, color);
                }
            }
        }

        private static double JunctionRadius(RoadNode node)
        {
            double widest = 0.0;
            for (int i = 0; i < node.Segments.Count; i++)
            {
                widest = System.Math.Max(widest, node.Segments[i].HalfWidth);
            }

            return widest;
        }

        // ------------------------------------------------------------ roads

        private void UpdateRoad(Mouse mouse, bool onMap, Vec2 p)
        {
            // A straight road is drawn while the button is held. If it was let go somewhere we could not react (off the map, over the toolbar), drop it.
            if (RoadMode == RoadMode.Straight && roadStage == 1 && !mouse.leftButton.isPressed && !mouse.leftButton.wasPressedThisFrame && !(onMap && mouse.leftButton.wasReleasedThisFrame))
            {
                CancelRoad();
                HidePreview();
                return;
            }

            if (!onMap)
            {
                if (roadStage == 0)
                {
                    liveText = "";
                    HidePreview();
                }

                return;
            }

            bool curved = RoadMode == RoadMode.Curved;
            bool pressed = mouse.leftButton.wasPressedThisFrame;
            bool released = mouse.leftButton.wasReleasedThisFrame;

            if (roadStage == 0)
            {
                if (pressed)
                {
                    roadStart = p;
                    roadStage = 1;
                }
            }
            else if (curved)
            {
                if (pressed)
                {
                    if (roadStage == 1 && AutoCurve(p).HasValue && PlanCurrent(p).IsValid)
                    {
                        BuildRoad(p);
                        return;
                    }
                    else if (roadStage == 1)
                    {
                        roadBend = p;
                        roadStage = 2;
                    }
                    else
                    {
                        BuildRoad(p);
                        return;
                    }
                }
            }
            else if (released)
            {
                BuildRoad(p);
                return;
            }

            if (PreviewUpToDate(p))
            {
                return;
            }

            cityRenderer.BeginPreview();
            if (roadStage == 0)
            {
                DrawAnchorHint(p);
                MeasureText = "";
                liveText = curved ? "Road: click where it starts" : "Road: press where it starts, drag, release where it ends";
            }
            else
            {
                RoadPlan plan = PlanCurrent(p);
                DrawRoadPlan(plan, p);
                liveText = DescribePlan(plan);
                MeasureText = DescribeLength(plan, p);
            }

            cityRenderer.EndPreview();
            MarkPreviewShown(p);
        }

        private static bool ShiftHeld()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }

        private RoadPlan PlanCurrent(Vec2 end)
        {
            if (RoadMode == RoadMode.Curved && roadStage == 2)
            {
                return sim.PlanRoad(roadStart, RoadNetwork.ControlThrough(roadStart, roadBend, end), end, RoadType);
            }

            Vec2? auto = AutoCurve(end);
            if (auto.HasValue)
            {
                return sim.PlanRoad(roadStart, auto, end, RoadType);
            }

            return sim.PlanRoad(roadStart, null, end, RoadType);
        }

        // Curved roads between two existing roads need no bend point: they curve themselves (hold Ctrl to bend by hand).
        private Vec2? AutoCurve(Vec2 end)
        {
            Keyboard keyboard = Keyboard.current;
            bool manual = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
            if (RoadMode != RoadMode.Curved || roadStage != 1 || manual) { return null; }
            Vec2? control = sim.Roads.AutoCurveControl(roadStart, end, RoadType);
            return control;
        }

        private void BuildRoad(Vec2 end)
        {
            RoadPlan plan = PlanCurrent(end);
            CancelRoad();
            HidePreview();

            if (!plan.IsValid)
            {
                ShowResult(plan.Error);
                return;
            }

            int inTheWay = plan.Demolitions.Count;
            if (inTheWay > 0 && !ShiftHeld())
            {
                ShowResult(inTheWay + (inTheWay == 1 ? " building is" : " buildings are") + " in the way. Hold Shift while building to demolish them.");
                return;
            }

            AnnounceChange();
            RoadSegment segment = sim.PlaceRoad(plan, inTheWay > 0);
            if (segment == null)
            {
                DiscardChange();
                ShowResult("The road could not be built");
                return;
            }

            string length = Mathf.RoundToInt((float)plan.Curve.Length) + " m";
            ShowResult(inTheWay > 0
                ? "Built a road, " + length + ", and demolished " + inTheWay + (inTheWay == 1 ? " building" : " buildings")
                : "Built a road, " + length);
        }

        private void DrawRoadPlan(RoadPlan plan, Vec2 pointer)
        {
            if (plan.IsValid)
            {
                bool demolishing = plan.Demolitions.Count > 0;
                cityRenderer.PreviewRibbon(plan.Curve.Sample(4.0), RoadSpecs.HalfWidth(RoadType), demolishing ? BulldozeHighlight : CityPalette.PreviewValid);
                foreach (Building b in plan.Demolitions)
                {
                    cityRenderer.PreviewQuad(b.Footprint, BulldozeHighlight);
                }

                DrawAnchor(plan.Start);
                DrawAnchor(plan.End);
            }
            else
            {
                Vec2 start = roadStart;
                RoadCurve raw = RoadMode == RoadMode.Curved && roadStage == 2
                    ? new RoadCurve(start, RoadNetwork.ControlThrough(start, roadBend, pointer), pointer)
                    : RoadCurve.Straight(start, pointer);
                cityRenderer.PreviewRibbon(raw.Sample(4.0), RoadSpecs.HalfWidth(RoadType), CityPalette.PreviewInvalid);
            }

            if (RoadMode == RoadMode.Curved && roadStage == 2)
            {
                cityRenderer.PreviewDisc(roadBend, 2.5, CityPalette.PreviewHover);
            }
        }

        private void DrawAnchor(RoadAnchor anchor)
        {
            if (anchor.Kind != AnchorKind.New)
            {
                cityRenderer.PreviewRing(anchor.Position, anchor.Kind == AnchorKind.Node ? 11.0 : 9.0, 0.8, Color.white);
            }
        }

        /// <summary>Before the road starts: shows where a click would attach (a junction, a road, or open ground).</summary>
        private void DrawAnchorHint(Vec2 p)
        {
            RoadNode node = sim.Roads.FindNodeNear(p, RoadNetwork.NodeSnapRadius);
            if (node != null)
            {
                cityRenderer.PreviewRing(node.Position, 11.0, 0.8, Color.white);
                return;
            }

            double length;
            RoadSegment segment = sim.Roads.FindSegmentNear(p, RoadNetwork.SegmentJoinRadius, out length);
            if (segment != null)
            {
                double snapped = Math.Round(length / RoadNetwork.LotSize) * RoadNetwork.LotSize;
                cityRenderer.PreviewRing(segment.Curve.PointAtLength(snapped), 9.0, 0.8, Color.white);
                return;
            }

            cityRenderer.PreviewDisc(p, 3.0, CityPalette.PreviewHover);
        }

        private string DescribeLength(RoadPlan plan, Vec2 pointer)
        {
            double length;
            if (plan.IsValid)
            {
                length = plan.Curve.Length;
            }
            else
            {
                Vec2 start = roadStart;
                RoadCurve raw = RoadMode == RoadMode.Curved && roadStage == 2
                    ? new RoadCurve(start, RoadNetwork.ControlThrough(start, roadBend, pointer), pointer)
                    : RoadCurve.Straight(start, pointer);
                length = raw.Length;
            }

            string text = Mathf.RoundToInt((float)length) + " m";
            if (RoadSpecs.HasLots(RoadType))
            {
                text += "\n" + (length / RoadNetwork.LotSize).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " lots";
            }
            if (sim.Treasury.IsEnabled)
            {
                text += "\n" + CitySimulation.FormatMoney(sim.Treasury.RoadCost(length, RoadType, plan.IsValid ? plan.BridgeLength : 0.0));
            }

            return text;
        }

        private string DescribePlan(RoadPlan plan)
        {
            if (!plan.IsValid)
            {
                return plan.Error;
            }

            string text = (RoadMode == RoadMode.Curved ? "Curved " + RoadSpecs.Name(RoadType).ToLowerInvariant() : RoadSpecs.Name(RoadType)) + " (" + RoadSpecs.LaneLabel(RoadType) + "): " + Mathf.RoundToInt((float)plan.Curve.Length) + " m";
            int inTheWay = plan.Demolitions.Count;
            if (inTheWay > 0)
            {
                text += ShiftHeld()
                    ? "  -  will demolish " + inTheWay + (inTheWay == 1 ? " building" : " buildings")
                    : "  -  " + inTheWay + (inTheWay == 1 ? " building" : " buildings") + " in the way: hold Shift to demolish";
            }

            if (plan.BridgeLength > 0.0)
            {
                text += "  -  bridge over the river, " + Mathf.RoundToInt((float)plan.BridgeLength) + " m, costs extra";
            }

            if (plan.Start.Kind != AnchorKind.New || plan.End.Kind != AnchorKind.New)
            {
                text += " (joins the road network)";
            }

            if (RoadMode == RoadMode.Curved && roadStage == 1 && AutoCurve(plan.End.Position).HasValue)
            {
                text += "  -  curves itself between the two roads: click to build (hold Ctrl to bend it by hand)";
            }
            else if (RoadMode == RoadMode.Curved && roadStage == 1)
            {
                text += "  -  click a point for it to bend through";
            }
            else if (RoadMode == RoadMode.Curved)
            {
                text += "  -  click to build";
            }

            return text;
        }

        private void CancelRoad()
        {
            roadStage = 0;
            pipeDrawing = false;
        }

        // ------------------------------------------------------------ zone and bulldoze brush

        private void UpdateBrush(Mouse mouse, bool onMap, Vec2 p)
        {
            ZoneType zone = ZoneForTool(CurrentTool);
            bool bulldoze = CurrentTool == ToolType.Bulldoze;

            if (!onMap)
            {
                if (!painting)
                {
                    liveText = "";
                    HidePreview();
                }
            }
            else
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    double roadAlong;
                    RoadSegment roadUnder = bulldoze ? sim.Roads.FindSegmentNear(p, RoadSpecs.MaxHalfWidth, out roadAlong) : null;
                    if (roadUnder != null && roadUnder.IsClosed && roadUnder.Curve.DistanceTo(p) <= roadUnder.HalfWidth + 1.0)
                    {
                        ShowResult("A closed road cannot be demolished. Wait until it reopens.");
                        return;
                    }

                    if (roadUnder != null && roadUnder.Curve.DistanceTo(p) <= roadUnder.HalfWidth + 1.0
                        && !Confirmed("road" + roadUnder.Id, "This removes the road and everything built beside it (half the price comes back)."))
                    {
                        return;
                    }

                    painting = true;
                    paintedCount = 0;
                    AnnounceChange();
                    if (bulldoze)
                    {
                        paintedCount += sim.Bulldoze(p, BrushRadius, true);
                    }
                    else if (FillMode)
                    {
                        paintedCount += sim.FillZone(p, zone);
                    }
                    else
                    {
                        paintedCount += sim.PaintZone(p, BrushRadius, zone);
                    }
                }
                else if (painting && mouse.leftButton.isPressed && !(FillMode && !bulldoze))
                {
                    paintedCount += bulldoze ? sim.Bulldoze(p, BrushRadius, false) : sim.PaintZone(p, BrushRadius, zone);
                }
            }

            if (painting && (mouse.leftButton.wasReleasedThisFrame || !mouse.leftButton.isPressed))
            {
                painting = false;
                if (paintedCount == 0) { DiscardChange(); }
                if (bulldoze)
                {
                    ShowResult(paintedCount == 0 ? "Nothing to clear" : "Cleared " + paintedCount + " things");
                }
                else
                {
                    if (CurrentTool == ToolType.ZoneClear)
                    {
                        ShowResult(paintedCount == 0 ? "No zoning to clear there" : "Cleared the zoning of " + paintedCount + " lots");
                    }
                    else
                    ShowResult(paintedCount == 0
                        ? (FillMode ? "Nothing to fill: click a lot beside a road" : "Nothing zoned (zones go on lots beside roads)")
                        : "Zoned " + paintedCount + " lots " + ToolLabel(CurrentTool).ToLowerInvariant());
                }
            }

            if (!onMap || PreviewUpToDate(p))
            {
                return;
            }

            cityRenderer.BeginPreview();
            DrawBrushPreview(p, zone, bulldoze);
            cityRenderer.EndPreview();
            MarkPreviewShown(p);
        }

        private void DrawBrushPreview(Vec2 p, ZoneType zone, bool bulldoze)
        {
            double radius = BrushRadius;
            List<Lot> lots = sim.Lots.LotsInCircle(p, radius);

            if (bulldoze)
            {
                double length;
                RoadSegment road = sim.Roads.FindSegmentNear(p, RoadSpecs.MaxHalfWidth, out length);
                if (road != null && road.IsOutsideConnection)
                {
                    liveText = "The highway to the outside world cannot be removed";
                }
                else if (road != null)
                {
                    cityRenderer.PreviewRibbon(road.Curve.Sample(4.0), road.HalfWidth, BulldozeHighlight);
                    liveText = "Bulldoze: click to remove this road (and everything beside it)";
                }
                else
                {
                    WaterPipe pipe = sim.PipeNear(p, CitySimulation.BulldozePipeRadius);
                    if (pipe != null)
                    {
                        cityRenderer.PreviewRibbon(new[] { pipe.A, pipe.B }, 1.5, BulldozeHighlight);
                        liveText = "Bulldoze: click to dig up this water pipe (half its price comes back)";
                    }
                    else
                    {
                        liveText = lots.Count == 0 ? "Bulldoze: nothing here" : "Bulldoze: press and drag to clear buildings and zoning";
                    }
                }

                foreach (Lot lot in lots)
                {
                    if (lot.Zone != ZoneType.None)
                    {
                        cityRenderer.PreviewQuad(lot.Corners, BulldozeHighlight);
                    }
                }

                foreach (Building b in sim.Buildings)
                {
                    if (b.Bounds.Overlaps(new Aabb(p.X - radius, p.Y - radius, p.X + radius, p.Y + radius)) && DistanceToFootprint(p, b) <= radius)
                    {
                        cityRenderer.PreviewQuad(b.Footprint, BulldozeHighlight);
                    }
                }

                cityRenderer.PreviewRing(p, radius, 0.7, BulldozeHighlight);
                return;
            }

            if (CurrentTool == ToolType.ZoneClear)
            {
                List<Lot> area = FillMode ? sim.LotsToFill(p) : lots;
                int cleared = 0;
                if (area != null)
                {
                    foreach (Lot lot in area)
                    {
                        if (lot.Zone == ZoneType.None) { continue; }
                        cleared++;
                        cityRenderer.PreviewQuad(lot.Corners, BulldozeHighlight);
                        if (lot.Building != null) { cityRenderer.PreviewQuad(lot.Building.Footprint, BulldozeHighlight); }
                    }
                }

                if (!FillMode) { cityRenderer.PreviewRing(p, radius, 0.7, BulldozeHighlight); }
                liveText = area == null
                    ? "Clear zoning: point at a lot beside a road"
                    : "Clear zoning: " + cleared + " zoned lots" + (FillMode ? " along this side of the road" : "  -  press and drag to paint, [ ] changes the brush") + " (buildings on them go too)";
                return;
            }

            if (FillMode)
            {
                List<Lot> fill = sim.LotsToFill(p);
                if (fill == null)
                {
                    liveText = ToolLabel(CurrentTool) + " fill: point at a lot beside a road";
                    return;
                }

                int fillChanging = 0;
                foreach (Lot lot in fill)
                {
                    bool already = lot.Zone == zone;
                    cityRenderer.PreviewQuad(lot.Corners, already ? CityPalette.PreviewNeutral : CityPalette.ZonePreview(zone));
                    if (!already)
                    {
                        fillChanging++;
                    }
                }

                liveText = ToolLabel(CurrentTool) + " fill: click to zone " + fillChanging + " lots along this side of the road";
                return;
            }

            int changing = 0;
            foreach (Lot lot in lots)
            {
                if (lot.Zone == zone)
                {
                    cityRenderer.PreviewQuad(lot.Corners, CityPalette.PreviewNeutral);
                }
                else
                {
                    cityRenderer.PreviewQuad(lot.Corners, CityPalette.ZonePreview(zone));
                    changing++;
                }
            }

            cityRenderer.PreviewRing(p, radius, 0.7, CityPalette.ZonePreview(zone));
            liveText = lots.Count == 0
                ? ToolLabel(CurrentTool) + ": no lots here (zones go beside roads)"
                : ToolLabel(CurrentTool) + ": " + changing + " lots to zone  -  press and drag to paint, [ ] changes the brush";
        }

        private static double DistanceToFootprint(Vec2 p, Building b)
        {
            if (Geometry.PointInConvex(p, b.Footprint))
            {
                return 0.0;
            }

            double best = double.MaxValue;
            for (int i = 0; i < b.Footprint.Length; i++)
            {
                best = Math.Min(best, Geometry.DistanceToSegment(p, b.Footprint[i], b.Footprint[(i + 1) % b.Footprint.Length]));
            }

            return best;
        }

        // ------------------------------------------------------------ preview bookkeeping

        private bool PreviewUpToDate(Vec2 p)
        {
            return previewShown
                && shownTool == CurrentTool
                && shownStage == roadStage
                && shownMode == RoadMode
                && shownFill == FillMode
                && shownShift == ShiftHeld()
                && shownRevision == sim.Revision
                && Mathf.Approximately(shownBrush, BrushRadius)
                && Vec2.Distance(shownPoint, p) < 0.25;
        }

        private void MarkPreviewShown(Vec2 p)
        {
            previewShown = true;
            shownPoint = p;
            shownTool = CurrentTool;
            shownStage = roadStage;
            shownMode = RoadMode;
            shownFill = FillMode;
            shownShift = ShiftHeld();
            shownRevision = sim.Revision;
            shownBrush = BrushRadius;
        }

        private void HidePreview()
        {
            MeasureText = "";
            if (previewShown)
            {
                cityRenderer.ClearPreview();
                previewShown = false;
            }
        }

        /// <summary>Raised with every message that tells the player what an action did (for the notification log).</summary>
        public event Action<string> ResultShown;

        private void ShowResult(string text)
        {
            Action<string> shown = ResultShown;
            if (shown != null) { shown(text); }
            resultText = text;
            resultUntil = Time.unscaledTime + ResultMessageSeconds;
        }

        private static ZoneType ZoneForTool(ToolType tool)
        {
            switch (tool)
            {
                case ToolType.ZoneResidential: return ZoneType.Residential;
                case ToolType.ZoneCommercial: return ZoneType.Commercial;
                case ToolType.ZoneIndustrial: return ZoneType.Industrial;
                case ToolType.ZoneDense: return ZoneType.DenseResidential;
                default: return ZoneType.None;
            }
        }
    }
}
