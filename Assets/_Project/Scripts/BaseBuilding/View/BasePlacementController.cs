using System;
using Dustline.Hub;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.BaseBuilding.View
{
    // Selecting, moving, rotating and storing objects on the base plot, with mouse or finger. Also placing new ones: the
    // object follows the finger as a preview and is only bought and set down when the player confirms.
    //
    // - Tap an object to select it. Tap empty ground to deselect.
    // - Drag the selected object to move it. A frame shows green where it fits and red where it does not.
    //   Let go on a free spot to move it there, anywhere else it goes back.
    // - The heart of a quarter (fire place, workshop, map table) is red as well, loose things move aside: CampRoom.
    // - Tap the ground of a quarter to select the quarter, drag its ground to move it with its dressing. The buildings on it
    //   stay where they are.
    // - A new building starts at the spot Mara suggests; the player can drag it anywhere else.
    // - Drag anything else to move the camera (that part lives in BaseCameraController).
    //
    // The layout is only changed through BaseLayout, so every rule stays in one tested place.
    [DefaultExecutionOrder(-10)]
    public class BasePlacementController : MonoBehaviour
    {
        // A press that moves less than this many pixels counts as a tap.
        const float TapMovePixels = 14f;

        [SerializeField] BaseWorld world;
        [SerializeField] BaseCameraController cameraController;

        enum PointerMode
        {
            Idle,
            Ignored,   // started over UI, or a second finger joined
            Pending,   // pressed, not decided yet: tap or camera drag
            Dragging,  // moving the selected object
            Quarter,   // moving the selected quarter
            Panning    // the camera has it
        }

        BaseLayout layout;
        Camera cam;
        PointerMode mode;
        Vector2 downPosition;
        int downUid;
        int selectedUid;

        // The object being placed, and its preview.
        PlaceableDefinition pending;
        PlacedObjectView ghost;
        Vector2Int pendingCell;
        int pendingRotation;

        // The quarter that is selected, and where it is held while dragging.
        CampQuarterPlaces quarters;
        CampTidy tidy;
        QuarterId? selectedQuarter;
        Vector2Int quarterCell;

        // Drag state.
        Vector2 grabOffset;
        Vector2Int previewCell;
        PlacementResult previewResult;
        CampRoom.Change previewChange;

        public event Action SelectionChanged;
        public event Action<string> Message;
        public event Action PendingChanged;
        // A quarter is being dragged: which one, where to, and whether it could stand there.
        public event Action<QuarterId, Vector2Int, bool> QuarterDragged;
        // Selected (true) or back to normal, at its real place.
        public event Action<QuarterId, bool> QuarterShown;
        // Fires when a new object was set down.
        public event Action<PlaceableDefinition> Placed;

        public PlaceableDefinition Pending => pending;
        // True while the preview stands on a spot where it fits.
        public bool CanConfirm => pending != null && !pendingChange.IsBlocked && layout.Check(pending.Id, pendingCell.x, pendingCell.y, pendingRotation) == PlacementResult.Ok;

        // What the camp's own things do on this spot (they need it, or they move aside), otherwise why the preview stands
        // where it stands, in Mara's words. The reason is gone as soon as the player has moved it.
        public string PendingHint => pending == null ? null : pendingChange.Line ?? suggestionHint;
        string suggestionHint;
        CampRoom.Change pendingChange;

        public QuarterId? SelectedQuarter => selectedQuarter;

        public int SelectedUid => selectedUid;
        public PlacedObject Selected => layout?.Find(selectedUid);

        public PlaceableDefinition SelectedDefinition
        {
            get
            {
                PlacedObjectView view = world.GetView(selectedUid);
                return view != null ? view.Definition : null;
            }
        }

        void Start() => EnsureReady();

        // The component is switched on only while building, so a command can arrive before Start ran.
        void EnsureReady()
        {
            if (layout != null)
                return;

            cam = cameraController.GetComponent<Camera>();
            layout = GameSession.Current.Layout;
            layout.Changed += OnLayoutChanged;
            quarters = GameSession.Current.Quarters;
            tidy = GameSession.Current.Tidy;
        }

        void OnDestroy()
        {
            if (layout != null)
                layout.Changed -= OnLayoutChanged;
        }

        void OnDisable()
        {
            CancelPending();
            if (cameraController != null)
                cameraController.InputBlocked = false;
            mode = PointerMode.Idle;
        }

        // ----- Commands (used by the UI) -----

        public void Select(int uid)
        {
            SelectQuarter(null);
            if (uid == selectedUid)
                return;

            world.GetView(selectedUid)?.SetSelected(false);
            selectedUid = uid;
            world.GetView(selectedUid)?.SetSelected(true);
            SelectionChanged?.Invoke();
        }

        public void Deselect() => Select(0);

        public void SelectQuarter(QuarterId? id)
        {
            if (id == selectedQuarter)
                return;

            if (id.HasValue)
                Select(0);
            QuarterId? before = selectedQuarter;
            selectedQuarter = id;
            if (before.HasValue)
                QuarterShown?.Invoke(before.Value, false);
            if (id.HasValue)
                QuarterShown?.Invoke(id.Value, true);
            SelectionChanged?.Invoke();
        }

        // Puts the selected quarter back to where it stood at first.
        public void ResetQuarter()
        {
            if (!selectedQuarter.HasValue)
                return;
            MoveQuarter(CampQuarters.Of(selectedQuarter.Value).Anchor);
            QuarterShown?.Invoke(selectedQuarter.Value, true);
            SelectionChanged?.Invoke();
        }

        public void RotateSelected()
        {
            if (selectedUid == 0)
                return;

            PlacedObject placed = Selected;
            if (placed == null)
                return;
            CampRoom.Change change = ChangeAt(placed.uid, placed.definitionId, placed.x, placed.z, placed.rotation + 1);
            if (!change.IsBlocked)
                RaiseIfFailed(layout.TryRotate(selectedUid));
            Say(change);
        }

        public void StoreSelected()
        {
            if (selectedUid == 0)
                return;

            int uid = selectedUid;
            PlacementResult result = layout.TryStore(uid);
            if (result == PlacementResult.Ok)
                Deselect();
            else
                RaiseIfFailed(result);
        }

        // ----- Placing something new -----

        // Shows the preview of an object: a building where Mara would put it, anything else near the middle of the screen.
        // Nothing is paid yet.
        public bool BeginPlacing(PlaceableDefinition definition)
        {
            EnsureReady();
            if (definition == null)
                return false;

            CancelPending();
            Deselect();

            if (definition is BuildingDefinition)
            {
                CampPlanner.Suggestion spot = CampPlanner.Suggest(layout, quarters, definition.Id);
                if (spot.Where != CampPlanner.Where.Nowhere)
                {
                    ShowPending(definition, new Vector2Int(spot.X, spot.Z), spot.Rotation, CampPlanner.Line(spot, definition.Id));
                    Vector2 center = PlacementMath.CenterOf(PendingBounds());
                    cameraController.GlideTo(new Vector3(center.x, 0f, center.y));
                    return true;
                }
            }

            Vector3 focus = cameraController.Focus;
            int preferredX = Mathf.RoundToInt(focus.x - definition.Width * 0.5f);
            int preferredZ = Mathf.RoundToInt(focus.z - definition.Depth * 0.5f);
            if (!layout.TryFindFreeSpot(definition.Id, 0, preferredX, preferredZ, out int x, out int z))
            {
                Message?.Invoke("There is no free space on your plot");
                return false;
            }

            ShowPending(definition, new Vector2Int(x, z), 0, null);
            return true;
        }

        void ShowPending(PlaceableDefinition definition, Vector2Int cell, int rotation, string hint)
        {
            pending = definition;
            pendingCell = cell;
            pendingRotation = rotation;
            suggestionHint = hint;
            ghost = world.CreateGhost(definition);
            ShowGhost();
        }

        public void RotatePending()
        {
            if (pending == null)
                return;

            pendingRotation = BaseLayout.NormalizeRotation(pendingRotation + 1);
            suggestionHint = null;
            ShowGhost();
        }

        // Buys (unless a stored copy is left) and sets the object down.
        public void ConfirmPending()
        {
            if (pending == null)
                return;

            PlacementResult fits = layout.Check(pending.Id, pendingCell.x, pendingCell.y, pendingRotation);
            if (fits != PlacementResult.Ok)
            {
                RaiseIfFailed(fits);
                return;
            }
            if (pendingChange.IsBlocked)
            {
                Say(pendingChange);
                return;
            }

            PlaceableDefinition definition = pending;
            if (layout.AvailableCount(definition.Id) <= 0)
            {
                PurchaseResult bought = DecorationShop.TryBuy(GameSession.Current.Wallet, layout, definition);
                if (bought != PurchaseResult.Ok)
                {
                    Message?.Invoke(DecorationShop.Describe(bought));
                    return;
                }
            }

            // the preview goes first, the world builds the real view as soon as the layout changes
            Vector2Int cell = pendingCell;
            int rotation = pendingRotation;
            CancelPending();
            PlacementResult result = layout.TryPlace(definition.Id, cell.x, cell.y, rotation, out _);
            if (result == PlacementResult.Ok)
                Placed?.Invoke(definition);
            else
                RaiseIfFailed(result);
        }

        public void CancelPending()
        {
            if (pending == null)
                return;

            pending = null;
            suggestionHint = null;
            pendingChange = default;
            if (ghost != null)
                Destroy(ghost.gameObject);
            ghost = null;
            if (cameraController != null)
                cameraController.InputBlocked = false;
            mode = PointerMode.Idle;
            PendingChanged?.Invoke();
        }

        RectInt PendingBounds()
        {
            bool turned = pendingRotation % 2 == 1;
            return new RectInt(pendingCell.x, pendingCell.y, turned ? pending.Depth : pending.Width, turned ? pending.Width : pending.Depth);
        }

        void ShowGhost()
        {
            RectInt bounds = PendingBounds();
            pendingChange = ChangeAt(0, pending.Id, pendingCell.x, pendingCell.y, pendingRotation);
            ghost.ShowPreview(bounds, pendingRotation, CanConfirm);
            PendingChanged?.Invoke();
        }

        // Moves the preview so that its middle is at the ground point (kept inside the plot).
        void MoveGhost(Vector2 center)
        {
            RectInt bounds = PendingBounds();
            Vector2Int cell = PlacementMath.SnapToCell(center.x, center.y, bounds.width, bounds.height);
            cell.x = Mathf.Clamp(cell.x, 0, layout.Width - bounds.width);
            cell.y = Mathf.Clamp(cell.y, 0, layout.Depth - bounds.height);
            if (cell == pendingCell)
                return;

            pendingCell = cell;
            suggestionHint = null;
            ShowGhost();
        }

        // ----- The camp's own things -----

        // What they do if this object stood there. Nothing where it does not fit anyway. Uid 0: not on the plot yet.
        CampRoom.Change ChangeAt(int uid, string id, int x, int z, int rotation) =>
            layout.Check(id, x, z, rotation, uid) != PlacementResult.Ok ? default
                : CampRoom.Of(layout, quarters, new PlacedObject { uid = uid, definitionId = id, x = x, z = z, rotation = BaseLayout.NormalizeRotation(rotation) });

        void Say(CampRoom.Change change)
        {
            if (change.Line != null)
                Message?.Invoke(change.Line);
        }

        // ----- Pointer -----

        void Update()
        {
            if (layout == null)
                return;

            if (!ReadPointer(out Vector2 position, out bool pressed, out bool held, out bool released, out bool multiTouch))
                return;

            if (multiTouch)
            {
                CancelDrag();
                mode = PointerMode.Ignored;
                return;
            }

            if (pressed)
                Begin(position);

            if (released)
                End(position);
            else if (held && !pressed)
                Hold(position);
        }

        // Touch first (when a finger is down), otherwise the mouse.
        static bool ReadPointer(out Vector2 position, out bool pressed, out bool held, out bool released, out bool multiTouch)
        {
            position = default;
            pressed = held = released = multiTouch = false;

            Touchscreen screen = Touchscreen.current;
            if (screen != null)
            {
                int down = 0;
                foreach (var touch in screen.touches)
                    if (touch.press.isPressed)
                        down++;

                var primary = screen.primaryTouch;
                if (down > 0 || primary.press.wasReleasedThisFrame)
                {
                    position = primary.position.ReadValue();
                    pressed = primary.press.wasPressedThisFrame;
                    held = primary.press.isPressed;
                    released = primary.press.wasReleasedThisFrame;
                    multiTouch = down > 1;
                    return true;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
                return false;

            position = mouse.position.ReadValue();
            pressed = mouse.leftButton.wasPressedThisFrame;
            held = mouse.leftButton.isPressed;
            released = mouse.leftButton.wasReleasedThisFrame;
            return pressed || held || released;
        }

        void Begin(Vector2 position)
        {
            mode = PointerMode.Ignored;
            if (cameraController.IsPointerOverUi(position))
                return;

            // Mara's new order is only looked at: Keep or Undo first
            if (tidy.InPreview)
                return;

            downPosition = position;

            if (pending != null)
            {
                mode = PointerMode.Pending;
                // grabbing the preview drags it, anywhere else moves the camera
                if (TryGroundPoint(position, out Vector2 ground))
                {
                    RectInt bounds = PendingBounds();
                    var grabbed = new Rect(bounds.x - 0.6f, bounds.y - 0.6f, bounds.width + 1.2f, bounds.height + 1.2f);
                    if (grabbed.Contains(ground) || Pick(position) == ghost.Uid)
                    {
                        grabOffset = PlacementMath.CenterOf(bounds) - ground;
                        cameraController.InputBlocked = true;
                        mode = PointerMode.Dragging;
                    }
                }

                return;
            }

            downUid = Pick(position);

            mode = PointerMode.Pending;
            if (downUid != 0 && downUid == selectedUid)
                StartDrag(position);
            else if (downUid == 0 && selectedQuarter.HasValue)
                StartQuarterDrag(position);
        }

        void Hold(Vector2 position)
        {
            if (mode == PointerMode.Pending && Vector2.Distance(position, downPosition) > TapMovePixels)
                mode = PointerMode.Panning;
            else if (mode == PointerMode.Dragging)
                UpdateDrag(position);
            else if (mode == PointerMode.Quarter)
                UpdateQuarterDrag(position);
        }

        void End(Vector2 position)
        {
            switch (mode)
            {
                case PointerMode.Dragging:
                    FinishDrag();
                    break;

                case PointerMode.Quarter:
                    if (Vector2.Distance(position, downPosition) <= TapMovePixels)
                    {
                        EndQuarterDrag();
                        SelectQuarter(null);
                    }
                    else
                    {
                        FinishQuarterDrag();
                    }
                    break;

                case PointerMode.Pending:
                    if (Vector2.Distance(position, downPosition) <= TapMovePixels)
                    {
                        if (pending != null)
                        {
                            // a tap puts the preview there
                            if (TryGroundPoint(position, out Vector2 point))
                                MoveGhost(point);
                            break;
                        }

                        if (downUid != 0)
                        {
                            Select(downUid);
                            break;
                        }

                        Deselect();
                        if (TryGroundPoint(position, out Vector2 ground))
                            SelectQuarter(quarters.QuarterAt(ground));
                    }
                    break;
            }

            mode = PointerMode.Idle;
        }

        int Pick(Vector2 screenPosition)
        {
            // Objects may have moved this frame; make the colliders follow before the ray.
            Physics.SyncTransforms();

            // Other colliders (player, characters, ground) must not hide an object behind them.
            Ray ray = cam.ScreenPointToRay(screenPosition);
            RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                PlacedObjectView view = hit.collider.GetComponentInParent<PlacedObjectView>();
                if (view != null)
                    return view.Uid;
            }

            return 0;
        }

        bool TryGroundPoint(Vector2 screenPosition, out Vector2 point)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float enter))
            {
                Vector3 hit = ray.GetPoint(enter);
                point = new Vector2(hit.x, hit.z);
                return true;
            }

            point = default;
            return false;
        }

        // ----- Dragging the selected object -----

        void StartDrag(Vector2 position)
        {
            PlacedObject placed = Selected;
            if (placed == null || !TryGroundPoint(position, out Vector2 ground))
                return;

            RectInt bounds = layout.GetBounds(placed);
            grabOffset = PlacementMath.CenterOf(bounds) - ground;
            previewCell = new Vector2Int(bounds.x, bounds.y);
            previewResult = PlacementResult.Ok;
            previewChange = default;

            cameraController.InputBlocked = true;
            mode = PointerMode.Dragging;
        }

        void UpdateDrag(Vector2 position)
        {
            if (pending != null)
            {
                if (TryGroundPoint(position, out Vector2 point))
                    MoveGhost(point + grabOffset);
                return;
            }

            PlacedObject placed = Selected;
            PlacedObjectView view = world.GetView(selectedUid);
            if (placed == null || view == null || !TryGroundPoint(position, out Vector2 ground))
                return;

            RectInt current = layout.GetBounds(placed);
            Vector2 center = ground + grabOffset;
            Vector2Int cell = PlacementMath.SnapToCell(center.x, center.y, current.width, current.height);
            previewResult = layout.Check(placed.definitionId, cell.x, cell.y, placed.rotation, placed.uid);
            if (cell != previewCell)
                previewChange = ChangeAt(placed.uid, placed.definitionId, cell.x, cell.y, placed.rotation);
            previewCell = cell;

            view.ShowPreview(new RectInt(previewCell.x, previewCell.y, current.width, current.height), placed.rotation, previewResult == PlacementResult.Ok && !previewChange.IsBlocked);
        }

        void FinishDrag()
        {
            cameraController.InputBlocked = false;
            if (pending != null)
                return;

            PlacedObject placed = Selected;
            world.GetView(selectedUid)?.EndPreview();

            if (placed != null && (previewCell.x != placed.x || previewCell.y != placed.z))
            {
                if (previewResult == PlacementResult.Ok)
                {
                    if (!previewChange.IsBlocked)
                        layout.TryMove(placed.uid, previewCell.x, previewCell.y);
                    Say(previewChange);
                }
                else
                    RaiseIfFailed(previewResult);
            }

            // Whether it moved or not, put the view back on the real position.
            world.Resync();
        }

        // ----- Dragging a quarter -----

        void StartQuarterDrag(Vector2 position)
        {
            if (!TryGroundPoint(position, out Vector2 ground) || quarters.QuarterAt(ground) != selectedQuarter)
                return;

            quarterCell = quarters.At(selectedQuarter.Value);
            grabOffset = quarterCell - ground;
            cameraController.InputBlocked = true;
            mode = PointerMode.Quarter;
        }

        void UpdateQuarterDrag(Vector2 position)
        {
            if (Vector2.Distance(position, downPosition) <= TapMovePixels && quarterCell == quarters.At(selectedQuarter.Value))
                return;
            if (!TryGroundPoint(position, out Vector2 ground))
                return;

            Vector2 at = ground + grabOffset;
            Vector2Int cell = quarters.Clamp(selectedQuarter.Value, new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y)));
            if (cell == quarterCell)
                return;
            quarterCell = cell;
            QuarterDragged?.Invoke(selectedQuarter.Value, cell, quarters.Check(selectedQuarter.Value, cell) == QuarterMoveResult.Ok
                && !CampRoom.Of(layout, quarters, selectedQuarter.Value, cell).IsBlocked);
        }

        void FinishQuarterDrag()
        {
            MoveQuarter(quarterCell);
            EndQuarterDrag();
            SelectionChanged?.Invoke();
        }

        void MoveQuarter(Vector2Int anchor)
        {
            QuarterId id = selectedQuarter.Value;
            QuarterMoveResult result = quarters.Check(id, anchor);
            if (result != QuarterMoveResult.Ok)
            {
                Message?.Invoke(CampQuarterPlaces.Describe(result));
                return;
            }
            CampRoom.Change change = CampRoom.Of(layout, quarters, id, anchor);
            if (!change.IsBlocked)
                quarters.TryMove(id, anchor);
            Say(change);
        }

        // Back to the real place, which is the new one if the move went through.
        void EndQuarterDrag()
        {
            cameraController.InputBlocked = false;
            QuarterShown?.Invoke(selectedQuarter.Value, true);
        }

        void CancelDrag()
        {
            if (mode == PointerMode.Quarter)
                EndQuarterDrag();
            if (mode != PointerMode.Dragging)
                return;

            cameraController.InputBlocked = false;
            world.GetView(selectedUid)?.EndPreview();
            world.Resync();
        }

        void OnLayoutChanged()
        {
            if (selectedUid != 0 && layout.Find(selectedUid) == null)
                Deselect();
        }

        void RaiseIfFailed(PlacementResult result)
        {
            if (result != PlacementResult.Ok)
                Message?.Invoke(PlacementMath.Describe(result));
        }
    }
}
