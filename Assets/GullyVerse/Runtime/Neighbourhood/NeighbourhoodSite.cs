using UnityEngine;

namespace GullyVerse
{
    public sealed class NeighbourhoodSite : MonoBehaviour
    {
        [SerializeField] private string stableId;
        [SerializeField] private string title;
        [SerializeField] private string detail;
        [SerializeField] private Vector2 halfSize = new(4,4);

        public string Id => stableId;
        public string Title => title;
        public string Detail => detail;

        public void Configure(string id, string label, string description, Vector2 half)
        {
            stableId = id;
            title = label;
            detail = description;
            halfSize = half;
        }

        public bool Contains(Vector3 point)
        {
            var local = transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= halfSize.x && Mathf.Abs(local.z) <= halfSize.y &&
                Mathf.Abs(local.y) <= 2f;
        }
    }
}
