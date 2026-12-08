using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CapitalBuilder.UI
{
    public sealed class CapitalButton : Button
    {
        Surface face;
        Color top, bottom, edge, accent;
        float target, value;

        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (IsInteractable() && EventSystem.current && !EventSystem.current.alreadySelecting)
                Select();
        }

        public void Configure(Surface background, Color a, Color b, Color stroke, Color highlight)
        {
            face = background;
            top = a; bottom = b; edge = stroke; accent = highlight;
            transition = Transition.None;
            targetGraphic = face;
            face.raycastTarget = true;
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            target = state == SelectionState.Pressed ? -1 :
                state == SelectionState.Highlighted || state == SelectionState.Selected ? 1 : 0;
            if (instant || !CapitalMenu.MotionEnabled) value = target;
            Paint();
        }

        void Update()
        {
            if (value == target) return;
            value = Mathf.MoveTowards(value, target, Time.unscaledDeltaTime * 8);
            Paint();
        }

        void Paint()
        {
            if (!face) return;
            Color tint = value < 0 ? CapitalTheme.Ink : accent;
            face.Set(Color.Lerp(top, tint, Mathf.Abs(value) * .07f),
                Color.Lerp(bottom, tint, Mathf.Abs(value) * .10f),
                Color.Lerp(edge, accent, Mathf.Abs(value) * .75f), face.Radius);
            transform.localScale = Vector3.one * (1 + value * (value < 0 ? .014f : .005f));
        }
    }
}
