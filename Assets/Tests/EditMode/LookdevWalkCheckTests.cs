using NUnit.Framework;
using UnityEngine;

/// Walk-spot clearance used by the lookdev builder (no scene needed).
public class LookdevWalkCheckTests
{
    static Bounds Box(float minX, float minZ, float maxX, float maxZ, float maxY = 0.8f)
    {
        var b = new Bounds();
        b.SetMinMax(new Vector3(minX, 0f, minZ), new Vector3(maxX, maxY, maxZ));
        return b;
    }

    [Test]
    public void SpotIsBlockedByPropWithinAgentRadius()
    {
        var cup = Box(-0.05f, -0.05f, 0.05f, 0.05f, 0.12f);   // a cup on the floor at the origin
        Assert.IsFalse(LookdevWalkCheck.IsClear(new Vector3(-0.2f, 0f, 0.05f), new[] { cup }));
        Assert.IsTrue(LookdevWalkCheck.IsClear(new Vector3(-0.5f, 0f, 0.05f), new[] { cup }));
    }

    [Test]
    public void FloorAndCeilingDoNotBlock()
    {
        var floor = new Bounds(new Vector3(0f, -0.05f, 0f), new Vector3(10f, 0.1f, 10f));
        var ceiling = new Bounds(new Vector3(0f, 3.05f, 0f), new Vector3(10f, 0.1f, 10f));
        Assert.IsTrue(LookdevWalkCheck.IsClear(Vector3.zero, new[] { floor, ceiling }));
    }

    [Test]
    public void KeepsPreferredApproachWhenClear()
    {
        var off = LookdevWalkCheck.ClearApproach(Vector3.zero, Quaternion.identity, new Vector3(0f, 0f, -0.6f), new Bounds[0]);
        Assert.AreEqual(new Vector3(0f, 0f, -0.6f), off.Value);
    }

    [Test]
    public void ChairAgainstWallIsApproachedFromTheSide()
    {
        // Chair at the origin facing +Z towards its table; a wall 0.4 m behind it.
        var wall = Box(-5f, -0.6f, 5f, -0.4f, 3f);
        var table = Box(-0.35f, 0.17f, 0.35f, 0.87f, 0.74f);
        var off = LookdevWalkCheck.ClearApproach(Vector3.zero, Quaternion.identity, new Vector3(0f, 0f, -0.6f), new[] { wall, table });
        Assert.IsTrue(off.HasValue);
        Assert.AreEqual(0f, off.Value.z, 1e-4f);
        Assert.AreEqual(0.65f, Mathf.Abs(off.Value.x), 1e-4f);
    }

    [Test]
    public void SideOffsetFollowsSeatRotation()
    {
        // Seat facing -Z (a sofa); the space straight in front is taken by a coffee table.
        var rot = Quaternion.LookRotation(Vector3.back);
        var coffee = Box(-0.3f, -0.9f, 0.3f, -0.3f, 0.45f);
        var off = LookdevWalkCheck.ClearApproach(Vector3.zero, rot, new Vector3(0f, 0f, 0.6f), new[] { coffee });
        Assert.IsTrue(off.HasValue);
        Assert.IsTrue(LookdevWalkCheck.IsClear(rot * off.Value, new[] { coffee }));
    }

    [Test]
    public void ReturnsNullWhenBoxedIn()
    {
        var all = Box(-3f, -3f, 3f, 3f, 1f);
        Assert.IsNull(LookdevWalkCheck.ClearApproach(Vector3.zero, Quaternion.identity, new Vector3(0f, 0f, -0.6f), new[] { all }));
    }
}
