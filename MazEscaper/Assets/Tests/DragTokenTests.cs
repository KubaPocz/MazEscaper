using System.Collections.Generic;
using NUnit.Framework;
using UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Tests
{
    // Przeciąganie: element upuszczony na pole wraca na swoje miejsce, zanim właściciel dowie się o upuszczeniu.
    public class DragTokenTests
    {
        private class Token : DragToken
        {
            public int Clicks;
            public int Ends;

            public void Allow()
            {
                SetDragState(true, false);
            }

            protected override void OnDragStarted() { }
            protected override void OnDragEnded() => Ends++;
            protected override void OnClicked() => Clicks++;
        }

        private class Zone : DropZone<Token> { }

        private readonly List<GameObject> created = new List<GameObject>();
        private EventSystem events;
        private Token token;
        private Zone zone;
        private Transform home;

        [SetUp]
        public void Build()
        {
            events = Make("events", null).AddComponent<EventSystem>();
            Transform canvas = Make("canvas", null).AddComponent<Canvas>().transform;
            home = Make("home", canvas).transform;
            zone = Make("zone", canvas).AddComponent<Zone>();
            GameObject body = Make("token", home);
            var group = body.AddComponent<CanvasGroup>();
            token = body.AddComponent<Token>();
            var fields = new SerializedObject(token);
            fields.FindProperty("canvasGroup").objectReferenceValue = group;
            fields.ApplyModifiedPropertiesWithoutUndo();
            token.Allow();
        }

        [TearDown]
        public void Clean()
        {
            foreach (GameObject item in created)
                Object.DestroyImmediate(item);
            created.Clear();
        }

        private GameObject Make(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            created.Add(item);
            return item;
        }

        private PointerEventData Pointer(Vector2 at)
        {
            return new PointerEventData(events) { position = at, button = PointerEventData.InputButton.Left, pointerDrag = token.gameObject };
        }

        [Test]
        public void HiddenOnDrop_IsBackHome()
        {
            PointerEventData pointer = Pointer(Vector2.zero);
            token.OnBeginDrag(pointer);
            Assert.AreNotEqual(home, token.transform.parent);
            zone.Dropped += dropped => dropped.gameObject.SetActive(false);
            zone.OnDrop(pointer);
            Assert.AreEqual(home, token.transform.parent);
            Assert.IsFalse(token.IsDragging);
            token.OnEndDrag(pointer);
            Assert.AreEqual(1, token.Ends);
            Assert.AreEqual(0, token.Clicks);
        }

        [Test]
        public void MovedByOwnerOnDrop_StaysThere()
        {
            PointerEventData pointer = Pointer(Vector2.zero);
            token.OnBeginDrag(pointer);
            zone.Dropped += dropped => dropped.transform.SetParent(zone.transform, false);
            zone.OnDrop(pointer);
            token.OnEndDrag(pointer);
            Assert.AreEqual(zone.transform, token.transform.parent);
        }

        [Test]
        public void ReleasedNearHome_IsClick_FarAway_IsNot()
        {
            token.OnBeginDrag(Pointer(Vector2.zero));
            token.OnEndDrag(Pointer((Vector2)token.transform.position + Vector2.one));
            Assert.AreEqual(1, token.Clicks);
            token.OnBeginDrag(Pointer(Vector2.zero));
            token.OnEndDrag(Pointer(new Vector2(9000, 9000)));
            Assert.AreEqual(1, token.Clicks);
            Assert.AreEqual(home, token.transform.parent);
        }
    }
}
