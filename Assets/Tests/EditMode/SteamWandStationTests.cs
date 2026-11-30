using NUnit.Framework;
using UnityEngine;

/// The wand must only praise a release that actually put something in the cup.
public class SteamWandStationTests
{
    GameObject _root;
    SteamWandStation _wand;
    PlayerHands _hands;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("SteamWandTest");
        _wand = new GameObject("Wand").AddComponent<SteamWandStation>();
        _wand.transform.SetParent(_root.transform);

        _hands = new GameObject("Hands").AddComponent<PlayerHands>();
        _hands.transform.SetParent(_root.transform);
        _hands.HoldAnchor = _hands.transform;

        var cupPrefab = new GameObject("CupPrefab");
        cupPrefab.transform.SetParent(_root.transform);
        cupPrefab.AddComponent<CupContents>();
        _hands.TakeNewCup(cupPrefab);
        CafeMessage.Show("");
    }

    [TearDown]
    public void TearDown()
    {
        if (_hands.HasCup) Object.DestroyImmediate(_hands.ReleaseCup());
        Object.DestroyImmediate(_root);
    }

    /// A cappuccino base: steamed milk already foamed. Plain milk still fits, so the wand is usable.
    void FillWithSteamedMilkAndFoam()
    {
        _hands.Cup.Add(Ingredient.SteamedMilk);
        _hands.Cup.Add(Ingredient.Foam);
        Assume.That(_wand.CanInteract(_hands), "the wand should still accept this cup");
    }

    [Test]
    public void ReleaseInSweetBand_WhenNothingCanBeAdded_DoesNotSayPerfect()
    {
        FillWithSteamedMilkAndFoam();
        float sweet = (_wand.SweetStart + _wand.SweetEnd) * 0.5f;

        _wand.Begin(_hands);
        _wand.End(_hands, sweet);

        Assert.AreEqual(2, _hands.Cup.Added.Count, "nothing should have gone in");
        StringAssert.DoesNotContain("perfect", CafeMessage.Current);
    }

    [Test]
    public void OverSteam_WhenNothingCanBeAdded_DoesNotClaimFoam()
    {
        FillWithSteamedMilkAndFoam();

        _wand.Begin(_hands);
        _wand.End(_hands, 0.95f);

        Assert.AreEqual(2, _hands.Cup.Added.Count, "nothing should have gone in");
        StringAssert.DoesNotContain("foam", CafeMessage.Current);
    }

    [Test]
    public void ReleaseInSweetBand_OnEmptyCup_AddsSteamedMilkAndSaysPerfect()
    {
        _wand.Begin(_hands);
        _wand.End(_hands, (_wand.SweetStart + _wand.SweetEnd) * 0.5f);

        CollectionAssert.AreEqual(new[] { Ingredient.SteamedMilk }, _hands.Cup.Added);
        StringAssert.Contains("perfect", CafeMessage.Current);
    }
}
