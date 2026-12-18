using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class HelpNotificationItemView : MonoBehaviour
    {
        [Header("Visual Slots")]
        [SerializeField] private Image avatarImage;
        [SerializeField] private Image avatarBgImage;
        [SerializeField] private TMP_Text messageText;

        [Header("Buttons")]
        [SerializeField] private Button acceptButton;
        [SerializeField] private Button rejectButton;
        [SerializeField] private Button dismissButton;

        public Button AcceptButton => acceptButton;
        public Button RejectButton => rejectButton;
        public Button DismissButton => dismissButton;

        public void Bind(Sprite avatar, Color bgColor, string message)
        {
            if (avatarImage != null && avatar != null)
            {
                avatarImage.sprite = avatar;
            }

            if (avatarBgImage != null)
            {
                avatarBgImage.color = bgColor;
            }

            if (messageText != null)
            {
                messageText.text = message;
            }
        }
    }
}
