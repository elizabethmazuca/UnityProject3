using UnityEngine;
using UnityEngine.UI;

public class HeartsUI : MonoBehaviour
{
    [SerializeField] private Image[] hearts;

    public void SetHearts(int current, int max)
    {
        var n = Mathf.Min(max, hearts.Length);
        for (int i = 0; i < n; i++)
        {
            if (!hearts[i]) continue;
            hearts[i].enabled = i < current;
        }
    }
}
