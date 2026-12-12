using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.Rooms
{
    public sealed class RoomObjectImage : Image
    {
        internal RectTransform RepairMarker { get; set; }
        internal RectTransform LockMarker { get; set; }

        public override bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) =>
            ContainsActiveMarker(RepairMarker, screenPoint, eventCamera) ||
            ContainsActiveMarker(LockMarker, screenPoint, eventCamera) ||
            base.IsRaycastLocationValid(screenPoint, eventCamera);

        private static bool ContainsActiveMarker(RectTransform marker, Vector2 point, Camera camera) =>
            marker != null && marker.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(marker, point, camera);
    }
}
