using SecondLife.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace SecondLife.UI
{
    /// <summary>Plays the UI click sound (SFX mixer group) whenever this button is pressed.</summary>
    [RequireComponent(typeof(Button))]
    public class UIClickSound : MonoBehaviour
    {
        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => AudioManager.Instance?.PlayUIClick());
        }
    }
}
