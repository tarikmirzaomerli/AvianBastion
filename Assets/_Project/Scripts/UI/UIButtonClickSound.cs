using AvianBastion.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AvianBastion.UI
{
    /// <summary>
    /// Lightweight UI click sound trigger immune to Button.onClick.RemoveAllListeners()
    /// and functional even when Time.timeScale == 0 (modals/menus).
    /// </summary>
    public class UIButtonClickSound : MonoBehaviour, IPointerClickHandler, ISubmitHandler
    {
        private Button _cachedButton;

        private void Awake()
        {
            _cachedButton = GetComponent<Button>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            TriggerClickSound();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            TriggerClickSound();
        }

        private void TriggerClickSound()
        {
            if (_cachedButton == null) _cachedButton = GetComponent<Button>();
            if (_cachedButton != null && !_cachedButton.interactable) return;

            SoundManager.PlayButtonClick();
        }
    }
}
