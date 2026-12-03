using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

[TestFixture]
public class AssetManagerTests
{
    private GameObject _host;
    private AssetManager _testManager;
    private object _loaded;

    [SetUp]
    public void Setup()
    {
        _host = new GameObject("AssetManagerTestHost");
        _testManager = _host.AddComponent<AssetManager>();
        _loaded = null;
    }

    [TearDown]
    public void TearDown()
    {
        if (_loaded is GameObject loadedObject)
            Object.DestroyImmediate(loadedObject);
        Object.DestroyImmediate(_host);
    }

    [Test]
    public void GetAsset_ShouldReturnNull_ForAssetNeverLoaded()
    {
        LogAssert.Expect(LogType.Error, "Asset not found: NON_EXISTENT_ASSET");

        Assert.IsNull(_testManager.GetAsset("NON_EXISTENT_ASSET"));
    }

    [Test]
    public void LoadAsset_ShouldReturnSameAsset_OnDuplicateCall()
    {
        const string assetKey = "DUPLICATE_TEST_ASSET";

        _loaded = _testManager.LoadAsset(assetKey);
        object secondAsset = _testManager.LoadAsset(assetKey);

        Assert.IsNotNull(_loaded);
        Assert.AreSame(_loaded, secondAsset, "Expected cached asset object to be the same instance.");
        Assert.AreSame(_loaded, _testManager.GetAsset(assetKey));
    }
}
