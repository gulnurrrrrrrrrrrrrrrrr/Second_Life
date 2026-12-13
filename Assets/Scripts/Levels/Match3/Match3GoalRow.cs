using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.Levels.Match3
{
    /// <summary>One line in the goal panel: tile icon + remaining count.</summary>
    public class Match3GoalRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text countLabel;

        private Color normalColor;
        private int lastCount = -1;

        private int normalSize;

        private void Awake()
        {
            normalColor = countLabel.color;
            normalSize = countLabel.fontSize;
        }

        public void Setup(Sprite sprite) => icon.sprite = sprite;

        public void SetRemaining(int remaining)
        {
            SecondLife.UI.Words.Apply(countLabel, remaining > 0 ? remaining.ToString() : SecondLife.UI.Words.Pick("Done!", "Готово!", "Дайын!"));
            countLabel.color = remaining > 0 ? normalColor : UI.RestorationStyle.SuccessText;
            countLabel.fontSize = remaining > 0 ? normalSize : Mathf.RoundToInt(normalSize * 0.7f);
            if (lastCount >= 0 && remaining < lastCount) StartCoroutine(Pulse());
            lastCount = remaining;
        }

        private System.Collections.IEnumerator Pulse()
        {
            for (float t = 0; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                float s = 1f + 0.25f * Mathf.Sin(t / 0.2f * Mathf.PI);
                icon.rectTransform.localScale = new Vector3(s, s, 1);
                yield return null;
            }
            icon.rectTransform.localScale = Vector3.one;
        }
    }
}
