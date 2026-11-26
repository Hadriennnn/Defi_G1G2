using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/*
 * RÉSUMÉ : Gère l'affichage et le clic d'un cercle de socket dans l'onglet d'inspection de tour.
 */
public class GemSlotUI : MonoBehaviour
{
    [Header("Composants Visuels")]
    [SerializeField] private Button slotButton;
    [Tooltip("L'image de bordure/fond du cercle")]
    [SerializeField] private Image borderImage;
    [Tooltip("L'image qui affiche l'icône de la gemme équipée")]
    [SerializeField] private Image gemIconImage;
    [Tooltip("Texte affiché quand le socket est libre, ou le nom de la gemme si elle n'a pas encore d'icône")]
    [SerializeField] private TextMeshProUGUI fallbackLabel;

    [Header("Couleurs d'État")]
    [SerializeField] private Color emptyBorderColor = new Color(0.45f, 0.45f, 0.45f);
    [SerializeField] private Color coreBorderColor = new Color(1f, 0.78f, 0.2f);      // Doré pour un Noyau
    [SerializeField] private Color augmentBorderColor = new Color(0.3f, 0.75f, 1f);  // Bleu pour un Amplificateur
    [SerializeField] private Color selectedBorderColor = Color.white;

    private int slotIndex;
    private bool isFilled;
    private Action<int> onSlotClicked;

    void Awake()
    {
        if (slotButton == null) slotButton = GetComponent<Button>();
        if (slotButton != null)
        {
            slotButton.onClick.AddListener(HandleClick);
        }
    }

    public void SetupEmpty(int index, Action<int> clickCallback)
    {
        slotIndex = index;
        isFilled = false;
        onSlotClicked = clickCallback;

        if (borderImage != null) borderImage.color = emptyBorderColor;

        if (gemIconImage != null)
        {
            gemIconImage.sprite = null;
            gemIconImage.enabled = false;
        }

        if (fallbackLabel != null)
        {
            fallbackLabel.text = "Libre";
            fallbackLabel.gameObject.SetActive(true);
        }

        if (slotButton != null) slotButton.interactable = false;
    }

    public void SetupFilled(int index, EquippedGemEntry entry, bool isSelected, Action<int> clickCallback)
    {
        slotIndex = index;
        isFilled = true;
        onSlotClicked = clickCallback;

        if (borderImage != null)
        {
            if (isSelected)
            {
                borderImage.color = selectedBorderColor;
            }
            else
            {
                borderImage.color = (entry.Effect.Category == GemCategory.Noyau)
                    ? coreBorderColor
                    : augmentBorderColor;
            }
        }

        bool hasIcon = entry.CardData != null && entry.CardData.icon != null;

        if (gemIconImage != null)
        {
            gemIconImage.sprite = hasIcon ? entry.CardData.icon : null;
            gemIconImage.enabled = hasIcon;
        }

        if (fallbackLabel != null)
        {
            fallbackLabel.text = entry.CardData != null ? entry.CardData.nomCarte : entry.Effect.GemId;
            fallbackLabel.gameObject.SetActive(!hasIcon);
        }

        if (slotButton != null) slotButton.interactable = true;
    }

    private void HandleClick()
    {
        if (isFilled)
        {
            onSlotClicked?.Invoke(slotIndex);
        }
    }
}