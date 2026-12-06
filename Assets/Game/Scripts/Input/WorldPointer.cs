using UnityEngine;
using UnityEngine.InputSystem;

namespace CompressionFactory
{
    // Kliknięcia/dotknięcia obiektów świata przez akcje UI/Point i UI/Click z projektowego InputSystem_Actions.
    public class WorldPointer : MonoBehaviour
    {
        public Camera cam;
        public FactoryUI ui;

        InputAction point, click;

        void OnEnable()
        {
            var actions = InputSystem.actions;
            point = actions ? actions.FindAction("UI/Point") : null;
            click = actions ? actions.FindAction("UI/Click") : null;
            if (point == null || click == null)
            {
                // Zapasowe akcje, gdyby projektowy asset nie miał mapy UI.
                point = new InputAction("Point", InputActionType.PassThrough, "<Pointer>/position");
                click = new InputAction("Click", InputActionType.Button, "<Pointer>/press");
            }
            point.Enable();
            click.Enable();
            click.performed += OnClick;
        }

        void OnDisable()
        {
            if (click != null) click.performed -= OnClick;
        }

        void OnClick(InputAction.CallbackContext ctx)
        {
            // Akcja UI/Click jest typu PassThrough - "performed" przychodzi też przy puszczeniu przycisku.
            if (!ctx.ReadValueAsButton()) return;
            if (!cam || FactoryGame.Paused) return;
            Vector2 screen = point.ReadValue<Vector2>();
            if (ui && ui.IsPointerOverUI(screen)) return;

            Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            var hits = Physics2D.OverlapPointAll(world);
            Clickable best = null;
            int bestOrder = int.MinValue;
            foreach (var h in hits)
            {
                var c = h.GetComponentInParent<Clickable>();
                if (!c || !c.Interactable || c.Clicked == null) continue;
                var sr = h.GetComponentInChildren<SpriteRenderer>();
                int order = sr ? sr.sortingOrder : 0;
                if (order > bestOrder)
                {
                    bestOrder = order;
                    best = c;
                }
            }
            if (best) best.Clicked?.Invoke();
        }
    }
}
