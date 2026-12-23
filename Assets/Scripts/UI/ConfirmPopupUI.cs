using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Reusable Yes/No confirmation modal built for the provided popup.png and Yes_No_Btn.png assets.
    /// </summary>
    public class ConfirmPopupUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onConfirm;

        private void Awake()
        {
            if (yesButton != null) yesButton.onClick.AddListener(HandleConfirm);
            if (noButton != null) noButton.onClick.AddListener(Hide);
            Hide();
        }

        public void Show(string message, Action onConfirm)
        {
            _onConfirm = onConfirm;
            if (messageText != null) messageText.text = message;
            if (panelRoot != null) panelRoot.SetActive(true);
        }

        private void HandleConfirm()
        {
            Action callback = _onConfirm;
            Hide();
            callback?.Invoke();
        }

        public void Hide()
        {
            _onConfirm = null;
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}
