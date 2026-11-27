using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Shared helper to detect the Midterm player object whether or not it has the "Player" tag.
    /// Keeps full compatibility with existing PlayerMovement setups without modifying existing scripts.
    /// </summary>
    public static class PlayerDetectorUtility
    {
        public static bool IsPlayer(Collider2D other)
        {
            if (other == null) return false;
            return IsPlayer(other.gameObject);
        }

        public static bool IsPlayer(GameObject go)
        {
            if (go == null) return false;
            if (go.CompareTag("Player")) return true;
            if (go.GetComponent<PlayerMovement>() != null) return true;
            if (go.GetComponentInParent<PlayerMovement>() != null) return true;
            return false;
        }

        public static Transform FindPlayerTransform()
        {
            PlayerMovement pm = Object.FindFirstObjectByType<PlayerMovement>();
            if (pm != null) return pm.transform;

            GameObject tagged = GameObject.FindGameObjectWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }
    }
}
