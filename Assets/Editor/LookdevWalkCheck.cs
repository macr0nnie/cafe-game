using System.Collections.Generic;
using UnityEngine;

/// Checks that spots customers walk to are clear of furniture and walls, using box bounds,
/// so a Blender re-export that drops a prop on a queue spot is caught when the scene builds.
public static class LookdevWalkCheck
{
    public const float Radius = 0.25f;          // the Humanoid NavMesh agent radius
    const float Low = 0.05f, High = 1.7f;       // above the floor, below the ceiling and pendants

    /// Seat-local offsets to try, in order: the seat's own approach, nudged sideways,
    /// then straight to either side (0.65 m clears a 0.7 m table beside the chair).
    static readonly float[] Nudge = { 0.3f, -0.3f, 0.65f, -0.65f };

    public static bool IsClear(Vector3 p, IList<Bounds> solids)
    {
        var probe = new Bounds(new Vector3(p.x, (Low + High) * 0.5f, p.z),
                               new Vector3(Radius * 2f, High - Low, Radius * 2f));
        foreach (var b in solids) if (b.Intersects(probe)) return false;
        return true;
    }

    /// The first clear approach offset near a seat, or null when every candidate is blocked.
    public static Vector3? ClearApproach(Vector3 seatPos, Quaternion seatRot, Vector3 preferred, IList<Bounds> solids)
    {
        foreach (var off in Candidates(preferred))
            if (IsClear(seatPos + seatRot * off, solids)) return off;
        return null;
    }

    static IEnumerable<Vector3> Candidates(Vector3 preferred)
    {
        yield return preferred;
        foreach (var s in Nudge) yield return preferred + new Vector3(s, 0f, 0f);
        foreach (var s in Nudge) if (Mathf.Abs(s) > 0.5f) yield return new Vector3(s, 0f, 0f);
    }
}
