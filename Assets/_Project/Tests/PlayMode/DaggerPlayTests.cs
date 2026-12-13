using System.Collections;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class DaggerPlayTests
{
    [UnityTest]
    public IEnumerator Run_ComboDodgeAndTransform()
    {
        float oldDelta = Time.captureDeltaTime;
        var original = InputSystem.settings;
        var settings = Object.Instantiate(original);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            Time.captureDeltaTime = 1f / 60;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return null;
            var player = Object.FindFirstObjectByType<Player>();
            Assert.IsNotNull(player);
            var body = player.transform.Find("Body").GetComponent<SpriteRenderer>();
            yield return new WaitForSeconds(1);
            Assert.IsNotEmpty(Enemy.Alive);

            // 고정 표적 하나로 각 타격이 한 번씩만 적용되는지 확인한다.
            var target = Object.Instantiate(Enemy.Alive[0]);
            target.enabled = false;
            target.Init(player, 100, 0);
            var start = player.transform.position;
            target.transform.position = start + Vector3.right * 1.2f;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            int hits = 0;
            for (int frame = 0; frame < 150 && hits < 5; frame++)
            {
                yield return null;
                if (target.Hp >= 100 - 10 * hits) continue;
                hits++;
                Assert.AreEqual(100 - 10 * hits, target.Hp);
                Assert.AreEqual("Dagger_E", body.sprite.texture.name);
            }
            Assert.AreEqual(5, hits, $"pos={player.transform.position} frame={body.sprite.texture.name} target={target.transform.position} pressed={keyboard.aKey.isPressed}");
            Assert.AreEqual(0.26f + 44f / 32f, player.transform.position.x - start.x, 0.001f);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
            yield return null;
            yield return null;
            Assert.Less(body.color.a, 1);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(3f + 0.26f + 44f / 32f, player.transform.position.x - start.x, 0.001f);
            Assert.AreEqual("Walk_E_08", body.sprite.texture.name);
            Assert.AreEqual(50, target.Hp);

            // 대각선으로 한 번만 입력한 뒤 도중에 변신하면 예약이나 단검 그림이 남지 않는다.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow, Key.LeftArrow, Key.A));
            yield return null;
            yield return null;
            Assert.AreEqual("Dagger_NW", body.sprite.texture.name);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            var taleHero = ScriptableObject.CreateInstance<CharacterData>();
            Assert.IsTrue(player.Slots.Join(taleHero));
            Assert.IsTrue(player.SelectSlot(0));
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(player.Transformed);
            Assert.IsFalse(body.sprite.texture.name.StartsWith("Dagger_"));

            target.transform.position = player.transform.position + new Vector3(-0.6f, 0.6f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Assert.AreEqual(40, target.Hp);
            Assert.IsTrue(player.SelectSlot(0));
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(player.Transformed);
            Assert.AreEqual("Walk_NW_08", body.sprite.texture.name);
            Object.Destroy(taleHero);
        }
        finally
        {
            Time.captureDeltaTime = oldDelta;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = original;
            Object.Destroy(settings);
        }
    }
}
