using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jedno zagrożenie po drodze: zielony znak i kto je rozwiąże albo żółty i czego brakuje.
    /// Zmienia: tylko własne UI. Używane przez: ExpeditionPlanView.
    /// </summary>
    public class HazardRowView : MonoBehaviour
    {
        [SerializeField] private GameObject solvedMark;
        [SerializeField] private GameObject openMark;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text answerText;

        public void Show(HazardAnswer answer)
        {
            bool solved = answer.By != null;
            solvedMark.SetActive(solved);
            openMark.SetActive(!solved);
            nameText.text = answer.Hazard.Name;
            answerText.text = solved ? answer.By : answer.Missing;
            answerText.color = solved ? UiColors.Good : UiColors.Warning;
        }
    }
}
