using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SecondLife.Levels
{
    // Buttons retain click and keyboard input. The work mat owns captured pointer drags.
    internal sealed class WorkbenchDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal Func<GameObject, int> ActionAt;
        internal Action<int> Input;
        internal Action<int> Extend;
        internal bool Trace;
        internal Func<int, Vector2, bool> Grab;
        internal Action<Vector2> Hover;
        internal Action<Vector2> Drop;
        private Vector2 Local(PointerEventData e, Vector2 pos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pos, e.pressEventCamera, out var local);
            return local;
        }
        private bool tracking;
        private int pointer;
        private int last;

        public void OnBeginDrag(PointerEventData e)
        {
            if (tracking) return;
            pointer = e.pointerId;
            last = ActionAt(e.pointerPressRaycast.gameObject);
            tracking = Trace ? last >= 0 : Grab(last, Local(e, e.pressPosition));
            if (tracking && Trace) Input(last);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!tracking || pointer != e.pointerId) return;
            if (!Trace) { Hover(Local(e, e.position)); return; }
            int id = ActionAt(e.pointerCurrentRaycast.gameObject);
            if (id < 0 || id == last) return;
            last = id;
            Extend(id);
        }
        public void OnEndDrag(PointerEventData e)
        {
            if (!tracking || pointer != e.pointerId) return;
            if (!Trace)
            {
                Drop(Local(e, e.position));
            }
            tracking = false;
        }
    }
}

