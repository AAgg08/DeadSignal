using UnityEngine;
using DeadSignal.Audio;

namespace DeadSignal.Audio
{
    public enum FloorSurfaceType
    {
        WetConcrete = 0,
        SteelGrate = 1,
        LabTile = 2,
        VentDuct = 3
    }

    /// <summary>
    /// Zero-collider surface detector mapping player & Stalker world positions / floor materials
    /// to distinct multi-variant footstep sets (Wet Concrete, Steel Grate, Lab Tile, Vent Duct).
    /// </summary>
    public class SurfaceFootstepSystem : MonoBehaviour
    {
        [SerializeField] private AudioClip[] wetConcreteClips;
        [SerializeField] private AudioClip[] steelGrateClips;
        [SerializeField] private AudioClip[] labTileClips;
        [SerializeField] private AudioClip[] ventDuctClips;

        public FloorSurfaceType DetectSurface(Vector3 worldPos)
        {
            // Fast spatial zone check matching exact Station Kestrel blueprint (zero extra colliders!)
            if (worldPos.x >= -5.4f && worldPos.x <= -3.6f && worldPos.z >= 5.8f && worldPos.z <= 10.2f)
                return FloorSurfaceType.VentDuct;
            if ((worldPos.x <= -10.5f && Mathf.Abs(worldPos.z) <= 5.2f) ||
                (worldPos.x >= 10.5f && Mathf.Abs(worldPos.z) <= 5.2f))
                return FloorSurfaceType.LabTile;
            // Central Hub grate ring & corridor drain grates
            if ((Mathf.Abs(worldPos.x) <= 1.8f && Mathf.Abs(worldPos.z - 0.4f) <= 1.8f) ||
                (Mathf.Abs(worldPos.x) <= 0.6f && Mathf.Abs(worldPos.z - 7.9f) <= 0.4f) ||
                (Mathf.Abs(worldPos.x + 8.0f) <= 0.6f && Mathf.Abs(worldPos.z) <= 0.4f) ||
                (Mathf.Abs(worldPos.x - 8.0f) <= 0.6f && Mathf.Abs(worldPos.z) <= 0.4f))
                return FloorSurfaceType.SteelGrate;

            // Optional raycast fallback checking renderer material name
            if (Physics.Raycast(worldPos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 1.4f))
            {
                Renderer r = hit.collider.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null)
                {
                    string mn = r.sharedMaterial.name;
                    if (mn.IndexOf("grate", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                        mn.IndexOf("metal", System.StringComparison.OrdinalIgnoreCase) >= 0) return FloorSurfaceType.SteelGrate;
                    if (mn.IndexOf("tile", System.StringComparison.OrdinalIgnoreCase) >= 0) return FloorSurfaceType.LabTile;
                }
            }
            return FloorSurfaceType.WetConcrete;
        }

        public AudioClip GetRandomClip(FloorSurfaceType surface)
        {
            AudioClip[] bank = surface switch
            {
                FloorSurfaceType.SteelGrate => steelGrateClips,
                FloorSurfaceType.LabTile => labTileClips,
                FloorSurfaceType.VentDuct => ventDuctClips,
                _ => wetConcreteClips
            };
            if (bank == null || bank.Length == 0) return null;
            return bank[Random.Range(0, bank.Length)];
        }
    }
}
