using System;
using Dustline.Save;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.BaseBuilding.View
{
    // Selecting, moving, rotating and storing objects on the base plot, with mouse or finger.
    //
    // - Tap an object to select it. Tap empty ground to deselect.
    // - Drag the selected object to move it. A frame shows green where it fits and red where it does not.
    //   Let go on a free spot to move it there, anywhere else it goes back.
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
            Panning    // the camera has it
        }

        BaseLayout layout;
        Camera cam;
        PointerMode mode;
        Vector2 downPosition;
        int downUid;
        int selectedUid;

        // Drag state.
        Vector2 grabOffset;
        Vector2Int previewCell;
        PlacementResult previewResult;

        public event Action SelectionChanged;
        public event Action<string> Message;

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

        void Start()
        {
            cam = cameraController.GetComponent<Camera>();
            layout = GameSession.Current.Layout;
            layout.Changed += OnLayoutChanged;
        }

        void OnDestroy()
        {
            if (layout != null)
                layout.Changed -= OnLayoutChanged;
        }

        void OnDisable()
        {
            if (cameraController != null)
                cameraController.InputBlocked = false;
        }

        // ----- Commands (used by the UI) -----

        public void Select(int uid)
        {
            if (uid == selectedUid)
                return;

            world.GetView(selectedUid)?.SetSelected(false);
            selectedUid = uid;
            world.GetView(selectedUid)?.SetSelected(true);
            SelectionChanged?.Invoke();
        }

        public void Deselect() => Select(0);

        public void RotateSelected()
        {
            if (selectedUid == 0)
                return;

            // Buildings are rooms with an open side toward the camera, so they keep their direction.
            if (SelectedDefinition != null && SelectedDefinition.Kind == PlaceableKind.Building)
            {
                Message?.Invoke("Buildings cannot be rotated.");
                return;
            }

            RaiseIfFailed(layout.TryRotate(selectedUid));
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

        // Puts a free copy of a decoration on the plot next to the middle of the screen and selects it.
        public bool PlaceNew(DecorationDefinition decoration)
        {
            if (layout.AvailableCount(decoration.Id) <= 0)
            {
                Message?.Invoke(PlacementMath.Describe(PlacementResult.NotOwned));
                return false;
            }

            Vector3 focus = cameraController.Focus;
            int preferredX = Mathf.RoundToInt(focus.x - decoration.Width * 0.5f);
            int preferredZ = Mathf.RoundToInt(focus.z - decoration.Depth * 0.5f);

            if (!layout.TryFindFreeSpot(decoration.Id, 0, preferredX, preferredZ, out int x, out int z))
            {
                Message?.Invoke("There is no free space on your plot");
                return false;
            }

            PlacementResult result = layout.TryPlace(decoration.Id, x, z, 0, out PlacedObject placed);
            if (result != PlacementResult.Ok)
            {
                RaiseIfFailed(result);
                return false;
            }

            // The world creates the view as soon as the layout reports the change, so it can be selected right away.
            Select(placed.uid);
            return true;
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

            downPosition = position;
            downUid = Pick(position);

            mode = PointerMode.Pending;
            if (downUid != 0 && downUid == selectedUid)
                StartDrag(position);
        }

        void Hold(Vector2 position)
        {
            if (mode == PointerMode.Pending && Vector2.Distance(position, downPosition) > TapMovePixels)
                mode = PointerMode.Panning;
            else if (mode == PointerMode.Dragging)
                UpdateDrag(position);
        }

        void End(Vector2 position)
        {
            switch (mode)
            {
                case PointerMode.Dragging:
                    FinishDrag();
                    break;

                case PointerMode.Pending:
                    if (Vector2.Distance(position, downPosition) <= TapMovePixels)
                    {
                        if (downUid != 0)
                            Select(downUid);
                        else
                            Deselect();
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

            cameraController.InputBlocked = true;
            mode = PointerMode.Dragging;
        }

        void UpdateDrag(Vector2 position)
        {
            PlacedObject placed = Selected;
            PlacedObjectView view = world.GetView(selectedUid);
            if (placed == null || view == null || !TryGroundPoint(position, out Vector2 ground))
                return;

            RectInt current = layout.GetBounds(placed);
            Vector2 center = ground + grabOffset;
            previewCell = PlacementMath.SnapToCell(center.x, center.y, current.width, current.height);
            previewResult = layout.Check(placed.definitionId, previewCell.x, previewCell.y, placed.rotation, placed.uid);

            view.ShowPreview(new RectInt(previewCell.x, previewCell.y, current.width, current.height), placed.rotation, previewResult == PlacementResult.Ok);
        }

        void FinishDrag()
        {
            cameraController.InputBlocked = false;

            PlacedObject placed = Selected;
            world.GetView(selectedUid)?.EndPreview();

            if (placed != null && (previewCell.x != placed.x || previewCell.y != placed.z))
            {
                if (previewResult == PlacementResult.Ok)
                    layout.TryMove(placed.uid, previewCell.x, previewCell.y);
                else
                    RaiseIfFailed(previewResult);
            }

            // Whether it moved or not, put the view back on the real position.
            world.Resync();
        }

        void CancelDrag()
        {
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
