using TMPro;
using UnityEngine;

namespace Forest.Board
{
    [DisallowMultipleComponent]
    public sealed class LetterTileView : MonoBehaviour
    {
        [SerializeField] private TMP_Text letterText;
        [SerializeField] private TMP_Text weightText;

        public char Letter { get; private set; } = ' ';
        public int Weight => TileValues.GetLetterScore(Letter);

        public void SetLetter(char letter)
        {
            if (letterText == null)
            {
                Transform letterTf = transform.Find("Letter");
                if (letterTf != null) letterText = letterTf.GetComponent<TMP_Text>();
            }
            if (weightText == null)
            {
                Transform weightTf = transform.Find("Weight") ?? transform.Find("Number");
                if (weightTf != null) weightText = weightTf.GetComponent<TMP_Text>();
            }

            Letter = char.ToUpperInvariant(letter);
            if (Letter < 'A' || Letter > 'Z') Letter = ' ';

            if (letterText != null) letterText.text = Letter == ' ' ? string.Empty : Letter.ToString();
            if (weightText != null) weightText.text = Letter == ' ' ? string.Empty : Weight.ToString();
        }

        public void Clear()
        {
            SetLetter(' ');
        }

        public void SetFaceVisible(bool isVisible)
        {
            if (letterText != null) letterText.gameObject.SetActive(isVisible);
            if (weightText != null) weightText.gameObject.SetActive(isVisible);
        }
    }
}
