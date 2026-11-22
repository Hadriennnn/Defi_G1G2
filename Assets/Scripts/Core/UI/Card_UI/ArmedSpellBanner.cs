using UnityEngine;
using TMPro;

public class ArmedSpellBanner : MonoBehaviour
{
    public TextMeshProUGUI spellNameText;
    private CardInstance mySpellInstance;

    public void Setup(CardInstance spellInstance)
    {
        mySpellInstance = spellInstance;
        if (spellNameText != null && spellInstance != null && spellInstance.Data != null)
        {
            spellNameText.text = spellInstance.Data.nomCarte;
        }
    }

    // À RELIER AU BOUTON 'X' DANS UNITY
    public void OnCancelClicked()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.PreparationPhase)
        {
            DeckManager.Instance.UnarmSpell(mySpellInstance);
        }
    }
}