using System;
using System.IO;
using DongHwa.Common;
using NUnit.Framework;
using UnityEngine;

public class SaveStoreTests
{
    string directory;
    string Main => Path.Combine(directory, "save.json");
    SaveStore store;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Application.temporaryCachePath, "DongHwa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        store = new SaveStore(directory);
    }

    [TearDown]
    public void TearDown() => Directory.Delete(directory, true);

    [Test]
    public void Clear_WritesVersionAndKeepsLastCommittedCopy()
    {
        Assert.IsNull(store.Load());
        for (int i = 1; i <= 3; i++)
        {
            Assert.IsTrue(store.RecordClear());
            var data = store.Load();
            Assert.AreEqual(i, data.zoneClears);
            Assert.AreEqual(SaveStore.CurrentVersion, data.version);
            Assert.Greater(data.savedAtUtcTicks, 0);
            Assert.IsFalse(File.Exists(Main + ".tmp"));
        }
        Assert.AreEqual(2, JsonUtility.FromJson<SaveData>(File.ReadAllText(Main + ".bak")).zoneClears);
    }

    [Test]
    public void LegacySave_UpgradesOnNextClear()
    {
        File.WriteAllText(Main, "{\"zoneClears\":7,\"savedAtUtcTicks\":123}");
        Assert.IsTrue(store.RecordClear());
        Assert.AreEqual(8, store.Load().zoneClears);
        Assert.AreEqual(SaveStore.CurrentVersion, store.Load().version);
    }

    [TestCase("{")]
    [TestCase("{}")]
    [TestCase("{\"zoneClears\":-1,\"savedAtUtcTicks\":1}")]
    [TestCase("{\"savedAtUtcTicks\":1}")]
    public void InvalidMain_RecoversBackupWithoutReplacingItWithBadData(string invalid)
    {
        Assert.IsTrue(store.RecordClear());
        Assert.IsTrue(store.RecordClear());
        File.WriteAllText(Main, invalid);
        Assert.AreEqual(1, store.Load().zoneClears);
        Assert.IsTrue(store.RecordClear());
        Assert.AreEqual(2, store.Load().zoneClears);
        Assert.AreEqual(invalid, File.ReadAllText(Main + ".corrupt"));
        Assert.AreEqual(1, JsonUtility.FromJson<SaveData>(File.ReadAllText(Main + ".bak")).zoneClears);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void MissingOrDamagedMain_PrefersTempOverBackup(bool damaged)
    {
        Assert.IsTrue(store.RecordClear());
        Assert.IsTrue(store.RecordClear());
        File.Move(Main, Main + ".tmp");
        if (damaged) File.WriteAllText(Main, "{");
        Assert.AreEqual(2, store.Load().zoneClears);
        Assert.IsTrue(store.RecordClear());
        Assert.AreEqual(3, store.Load().zoneClears);
        Assert.AreEqual(2, JsonUtility.FromJson<SaveData>(File.ReadAllText(Main + ".bak")).zoneClears);
    }

    [Test]
    public void FutureVersion_IsNeverDowngraded()
    {
        const string future = "{\"version\":99,\"zoneClears\":7,\"savedAtUtcTicks\":1}";
        File.WriteAllText(Main, future);
        Assert.IsFalse(store.RecordClear());
        Assert.AreEqual(future, File.ReadAllText(Main));
    }

    [Test]
    public void BlockedTemp_DoesNotLoseCommittedData()
    {
        Assert.IsTrue(store.RecordClear());
        Directory.CreateDirectory(Main + ".tmp");
        Assert.IsFalse(store.RecordClear());
        Assert.AreEqual(1, store.Load().zoneClears);
    }

    [Test]
    public void CannotArchiveDamagedMain_DoesNotThrowOrLoseRecoveredTemp()
    {
        Assert.IsTrue(store.RecordClear());
        File.Move(Main, Main + ".tmp");
        File.WriteAllText(Main, "{");
        Directory.CreateDirectory(Main + ".corrupt");
        Assert.AreEqual(1, store.Load().zoneClears);
        Assert.IsFalse(store.RecordClear());
        Assert.AreEqual(1, store.Load().zoneClears);
    }

    [Test]
    public void DamagedMainAndTemp_FallBackToBackup()
    {
        Assert.IsTrue(store.RecordClear());
        Assert.IsTrue(store.RecordClear());
        File.WriteAllText(Main, "{}");
        File.WriteAllText(Main + ".tmp", "{");
        Assert.AreEqual(1, store.Load().zoneClears);
        Assert.IsTrue(store.RecordClear());
        Assert.AreEqual(2, store.Load().zoneClears);
    }

    [Test]
    public void Delete_RemovesAllRecoveryCandidates()
    {
        Assert.IsTrue(store.RecordClear());
        Assert.IsTrue(store.RecordClear());
        File.Copy(Main, Main + ".tmp");
        store.Delete();
        Assert.IsNull(store.Load());
    }
}
