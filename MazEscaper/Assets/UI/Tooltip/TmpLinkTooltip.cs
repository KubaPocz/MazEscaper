using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: podpowiedź nad linkiem w tekście TMP (np. ikonka statusu): okienko wyśrodkowane nad linkiem,
    /// treść z LinkTooltips. Na czas pokazywania wycisza TooltipTrigger rodzica (np. podpowiedź osadnika).
    /// Tekst musi mieć Raycast Target. Zmienia: tylko okienko podpowiedzi.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TmpLinkTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
    {
        private TMP_Text text;
        private TooltipTrigger owner;
        private Camera eventCamera;
        private int shownLink = -1;

        private void Awake()
        {
            text = GetComponent<TMP_Text>();
            owner = GetComponentInParent<TooltipTrigger>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            eventCamera = eventData.enterEventCamera;
            UpdateLink(eventData.position);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            UpdateLink(eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Clear(eventData.position);
        }

        private void OnDisable()
        {
            Clear(Vector2.zero);
        }

        private void UpdateLink(Vector2 pointer)
        {
            int link = TMP_TextUtilities.FindIntersectingLink(text, pointer, eventCamera);
            if (link == shownLink)
                return;
            string content = link >= 0 ? LinkTooltips.Resolve(text.textInfo.linkInfo[link].GetLinkID()) : null;
            if (string.IsNullOrEmpty(content) || TooltipView.Current == null)
            {
                Clear(pointer);
                return;
            }
            if (owner != null)
                owner.SetSuppressed(true, pointer);
            LinkBounds(link, out Vector2 top, out Vector2 bottom);
            TooltipView.Current.ShowAbove(content, top, bottom);
            shownLink = link;
        }

        private void Clear(Vector2 pointer)
        {
            if (shownLink < 0)
                return;
            shownLink = -1;
            if (TooltipView.Current != null)
                TooltipView.Current.Hide();
            if (owner != null)
                owner.SetSuppressed(false, pointer);
        }

        // Środek górnej i dolnej krawędzi linku na ekranie (pierwsza linia linku).
        private void LinkBounds(int link, out Vector2 top, out Vector2 bottom)
        {
            TMP_LinkInfo info = text.textInfo.linkInfo[link];
            TMP_CharacterInfo first = text.textInfo.characterInfo[info.linkTextfirstCharacterIndex];
            float minX = first.bottomLeft.x, maxX = first.topRight.x, maxY = first.topRight.y, minY = first.bottomLeft.y;
            for (int i = 1; i < info.linkTextLength; i++)
            {
                TMP_CharacterInfo c = text.textInfo.characterInfo[info.linkTextfirstCharacterIndex + i];
                if (c.lineNumber != first.lineNumber)
                    break;
                minX = Mathf.Min(minX, c.bottomLeft.x);
                maxX = Mathf.Max(maxX, c.topRight.x);
                maxY = Mathf.Max(maxY, c.topRight.y);
                minY = Mathf.Min(minY, c.bottomLeft.y);
            }
            float midX = (minX + maxX) / 2f;
            top = RectTransformUtility.WorldToScreenPoint(eventCamera, text.transform.TransformPoint(new Vector3(midX, maxY)));
            bottom = RectTransformUtility.WorldToScreenPoint(eventCamera, text.transform.TransformPoint(new Vector3(midX, minY)));
        }
    }
}
