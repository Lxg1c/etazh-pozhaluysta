using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Etazh.Prototype.Tests
{
    public sealed class PrototypeSceneTests
    {
        [UnityTest]
        public IEnumerator ApproachShowsBeforeAutoboardingAndUpdatesBothCapacityIndicators()
        {
            yield return OpenScene();
            VisualElement root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;

            for (int floor = 1; floor <= ShiftRules.FloorCount; floor++)
                Assert.That(root.Q<Button>($"select-{floor}"), Is.Not.Null);

            Submit(root.Q<Button>("start-shift"));
            Label clock = root.Q<Label>("clock");
            Assert.That(clock.text, Is.EqualTo("05:00"));
            var clockLabels = clock.parent.Query<Label>().ToList();
            Assert.That(clockLabels.FindAll(label => label.text.Contains(":")).Count, Is.EqualTo(1));

            Assert.That(root.Q<Label>("waiting-1").text, Is.EqualTo("Подходит"));
            Assert.That(root.Q<VisualElement>("approach-1").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(root.Q<Button>("select-5").ClassListContains("destination"), Is.False);

            float deadline = Time.realtimeSinceStartup + 5f;
            while (!root.Q<Button>("select-5").ClassListContains("destination") && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(root.Q<Button>("select-5").ClassListContains("destination"), Is.True);
            Assert.That(clock.text, Does.StartWith("04:"));
            Assert.That(root.Q<Label>("cabin-routes").text, Is.EqualTo("→ 5"));
            Assert.That(root.Q<Label>("capacity-weight").text, Is.EqualTo("Вес 50 / 400 кг"));
            Assert.That(root.Q<Label>("capacity-space").text, Is.EqualTo("Место 1 / 4"));
            Assert.That(root.Q<Label>("satisfaction").text, Is.EqualTo("50%"));
            Assert.That(root.Q<VisualElement>("satisfaction-pointer").style.left.value.value, Is.EqualTo(50));

            deadline = Time.realtimeSinceStartup + 3f;
            Button destination = root.Q<Button>("select-5");
            while (!destination.enabledInHierarchy && Time.realtimeSinceStartup < deadline)
                yield return null;

            Submit(destination);
            deadline = Time.realtimeSinceStartup + 8f;
            while (root.Q<Label>("satisfaction").text == "50%" && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(root.Q<Label>("satisfaction").text, Is.EqualTo("53%"));
            Assert.That(root.Q<VisualElement>("satisfaction-pointer").style.left.value.value, Is.EqualTo(53));
        }

        [UnityTest]
        public IEnumerator PopulatedRouteShowsIntermediateStopAndKeepsTheFinalStop()
        {
            yield return OpenScene();
            VisualElement root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            Button destination = root.Q<Button>("select-5");
            Button intermediate = root.Q<Button>("select-3");
            Label status = root.Q<Label>("lift-status");
            Font font = root.Q(className: "screen").style.unityFontDefinition.value.font;
            Assert.That(font.HasCharacter('Ж'), Is.True);
            Assert.That(font.HasCharacter('→'), Is.True);

            Submit(root.Q<Button>("start-shift"));
            Submit(destination);
            Submit(intermediate);
            Assert.That(intermediate.ClassListContains("selected"), Is.True);
            Assert.That(destination.ClassListContains("queued"), Is.True);
            Assert.That(status.text, Is.EqualTo("Маршрут 3 → 5"));

            float deadline = Time.realtimeSinceStartup + 4f;
            while (status.text != "Двери открыты · далее 5" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(status.text, Is.EqualTo("Двери открыты · далее 5"));

            deadline = Time.realtimeSinceStartup + 2f;
            while (!destination.ClassListContains("selected") && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(destination.ClassListContains("selected"), Is.True);
        }

        [UnityTest]
        public IEnumerator CrowdedArtHudKeepsPassengerCardsInsideTheirFloorRow()
        {
            yield return OpenScene("ElevatorGame");
            VisualElement root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            Submit(root.Q<Button>("main-menu-start"));
            var model = new ShiftModel(new PassengerCall[]
            {
                new(0, 1, 4),
                new(0, 4, 1, 50, 1, PassengerKind.PartyGuest),
                new(0, 4, 1, 150, 2),
                new(0, 4, 2, 100, 1),
                new(0, 4, 5, 150, 2),
                new(0, 4, 2),
                new(0, 4, 3)
            });
            var controller = UnityEngine.Object.FindFirstObjectByType<PrototypeController>();
            typeof(PrototypeController).GetField("_model", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(controller, model);
            VisualElement hud = root.Q(className: "art-screen");
            hud.style.width = 900;
            hud.style.height = 506;

            Label queue = root.Q<Label>("waiting-4");
            VisualElement cards = root.Q("waiting-people-4");
            float deadline = Time.realtimeSinceStartup + 2f;
            while ((queue.text != "Ждут 6" || cards.worldBound.width <= 0) && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;

            Assert.That(queue.text, Is.EqualTo("Ждут 6"));
            Assert.That(cards.childCount, Is.EqualTo(4));
            Rect row = root.Q<Button>("select-4").worldBound;
            for (int index = 0; index < cards.childCount; index++)
            {
                Rect card = cards[index].worldBound;
                Assert.That(card.width, Is.GreaterThan(0));
                Assert.That(card.height, Is.GreaterThan(0));
                Assert.That(card.xMin, Is.GreaterThanOrEqualTo(row.xMin));
                Assert.That(card.xMax, Is.LessThanOrEqualTo(row.xMax));
                Assert.That(card.yMin, Is.GreaterThanOrEqualTo(row.yMin));
                Assert.That(card.yMax, Is.LessThanOrEqualTo(row.yMax));
                for (int previous = 0; previous < index; previous++)
                    Assert.That(card.Overlaps(cards[previous].worldBound), Is.False);
            }
        }

        [UnityTest]
        public IEnumerator ArtCabinTracksTheRouteInTheShaftBesideTheBuilding()
        {
            yield return OpenScene("ElevatorGame");
            VisualElement root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            VisualElement picture = root.Q("art-viewport");
            VisualElement shaft = root.Q("art-position-shaft");
            VisualElement cabin = root.Q("art-lift-marker");
            VisualElement landingLight = root.Q("art-landing-light");
            Label direction = root.Q<Label>("art-lift-direction");
            ElevatorArtwork artwork = UnityEngine.Object.FindFirstObjectByType<ElevatorArtwork>();
            const BindingFlags artworkFields = BindingFlags.Instance | BindingFlags.NonPublic;
            var landingDoors = (SpriteRenderer[])typeof(ElevatorArtwork).GetField("_doors", artworkFields).GetValue(artwork);
            var landingFrames = (Sprite[])typeof(ElevatorArtwork).GetField("_doorFrames", artworkFields).GetValue(artwork);
            Button first = root.Q<Button>("select-1");
            Button fifth = root.Q<Button>("select-5");
            Submit(root.Q<Button>("main-menu-start"));
            VisualElement hud = root.Q(className: "art-screen");
            hud.style.width = 900;
            hud.style.height = 506;
            yield return null;
            yield return null;

            Assert.That(cabin.parent, Is.SameAs(shaft));
            Assert.That(shaft.worldBound.xMin, Is.GreaterThan(picture.worldBound.xMax));
            Assert.That(fifth.worldBound.xMin, Is.GreaterThan(shaft.worldBound.xMax));
            Assert.That(cabin.worldBound.center.y, Is.EqualTo(first.worldBound.center.y).Within(5));
            Texture2D closedCabin = cabin.style.backgroundImage.value.texture;
            Assert.That(closedCabin.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(landingLight.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            float startTop = cabin.style.top.value.value;
            Submit(fifth);

            float deadline = Time.realtimeSinceStartup + 1f;
            while (cabin.style.top.value.value >= startTop && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(cabin.style.top.value.value, Is.LessThan(startTop));
            Assert.That(direction.text, Is.EqualTo("▲"));
            Assert.That(cabin.style.backgroundImage.value.texture, Is.SameAs(closedCabin));
            Assert.That(landingLight.style.display.value, Is.EqualTo(DisplayStyle.None));

            deadline = Time.realtimeSinceStartup + 7f;
            while (direction.text.Length > 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(direction.text, Is.Empty);
            yield return null;
            Assert.That(cabin.worldBound.center.y, Is.EqualTo(fifth.worldBound.center.y).Within(5));
            Assert.That(landingLight.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(landingLight.worldBound.center.y, Is.EqualTo(cabin.worldBound.center.y).Within(1));

            SpriteRenderer destinationDoors = landingDoors[4];
            bool sawFullyOpen = false;
            deadline = Time.realtimeSinceStartup + 2f;
            do
            {
                Assert.That(cabin.style.backgroundImage.value.texture, Is.SameAs(closedCabin));
                if (destinationDoors.sprite == landingFrames[^1])
                    sawFullyOpen = true;
                if (destinationDoors.sprite == landingFrames[0] && sawFullyOpen)
                    break;
                yield return null;
            } while (Time.realtimeSinceStartup < deadline);

            Assert.That(sawFullyOpen, Is.True);
            Assert.That(destinationDoors.sprite, Is.SameAs(landingFrames[0]));
        }

        [UnityTest]
        public IEnumerator PauseCanCancelExitOrReturnToMenuAndStartFresh()
        {
            yield return OpenScene("ElevatorGame");
            VisualElement root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            VisualElement menu = root.Q("main-menu");
            VisualElement pause = root.Q("shift-pause");
            VisualElement confirmation = root.Q("confirm-return-panel");
            Button start = root.Q<Button>("main-menu-start");
            Button openPause = root.Q<Button>("pause-shift");
            Button requestReturn = root.Q<Button>("pause-return-to-menu");
            Button fifthFloor = root.Q<Button>("select-5");
            Button thirdFloor = root.Q<Button>("select-3");

            Submit(start);
            Submit(fifthFloor);
            Submit(openPause);
            Submit(requestReturn);
            Assert.That(confirmation.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Submit(root.Q<Button>("cancel-return-to-menu"));
            Assert.That(confirmation.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(pause.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(fifthFloor.ClassListContains("selected"), Is.True);
            Assert.That(thirdFloor.enabledInHierarchy, Is.False);
            Submit(root.Q<Button>("resume-shift"));
            Assert.That(pause.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(thirdFloor.enabledInHierarchy, Is.True);

            Submit(openPause);
            Submit(requestReturn);
            Submit(root.Q<Button>("confirm-return-to-menu"));
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(pause.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(root.Q(className: "art-screen").style.display.value, Is.EqualTo(DisplayStyle.None));

            Submit(start);
            Assert.That(menu.style.display.value, Is.EqualTo(DisplayStyle.None));
            Label clock = root.Q<Label>("clock");
            Assert.That(clock.text, Is.EqualTo("05:00"));
            Assert.That(root.Q<Label>("capacity-space").text, Is.EqualTo("МЕСТО 0 / 4"));
            Assert.That(fifthFloor.ClassListContains("selected"), Is.False);
            float deadline = Time.realtimeSinceStartup + 3f;
            while (clock.text == "05:00" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(clock.text, Does.StartWith("04:"));
        }

        [UnityTest]
        public IEnumerator KeyboardSelectsSameStopAsItsPanelButton()
        {
            InputSettings settings = InputSystem.settings;
            InputSettings.EditorInputBehaviorInPlayMode oldRouting = settings.editorInputBehaviorInPlayMode;
            InputSettings.BackgroundBehavior oldFocus = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return OpenScene();
                VisualElement root = UnityEngine.Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
                Submit(root.Q<Button>("start-shift"));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                InputSystem.Update();
                float deadline = Time.realtimeSinceStartup + 2f;
                while (!root.Q<Button>("select-2").ClassListContains("selected") && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(root.Q<Button>("select-2").ClassListContains("selected"), Is.True);
                Assert.That(root.Q<Label>("lift-status").text, Is.EqualTo("Едет на 2-й этаж"));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode = oldRouting;
                settings.backgroundBehavior = oldFocus;
            }
        }

        private static IEnumerator OpenScene(string name = "ElevatorPrototype")
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(name);
            Assert.That(load, Is.Not.Null);
            yield return load;
            yield return null;
        }

        private static void Submit(Button button)
        {
            Assert.That(button.enabledInHierarchy, Is.True);
            using NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled();
            submit.target = button;
            button.SendEvent(submit);
        }
    }
}
