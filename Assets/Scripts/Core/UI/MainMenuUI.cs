using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/*
 * RÉSUMÉ : Contrôleur de l'interface du Menu Principal.
 * Gère les actions des boutons (Jouer, Quitter) et la navigation scalable entre le panneau principal
 * et de futurs sous-panneaux (Options, Crédits, Commandes...) sans avoir besoin de modifier le code.
 */
public class MainMenuUI : MonoBehaviour
{
    [Header("Panneaux du Menu")]
    [Tooltip("Le panneau principal contenant le titre et les boutons Jouer / Options / Quitter.")]
    [SerializeField] private GameObject mainPanel;

    [Tooltip("Liste des futurs sous-panneaux (Options, Crédits, Règles...). Peut rester vide pour l'instant.")]
    [SerializeField] private List<GameObject> subPanels = new List<GameObject>();

    private bool isSubPanelOpen = false;

    void Start()
    {
        // Sécurité : on s'assure que le curseur est libre et visible dans le menu
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // On démarre toujours proprement sur le panneau principal
        ShowMainPanel();
    }

    void Update()
    {
        // Permet de revenir au menu principal avec la touche Échap si un sous-panneau est ouvert
        if (isSubPanelOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ShowMainPanel();
        }
    }

    // --- ACTIONS DES BOUTONS PRINCIPAUX ---

    public void OnPlayClicked()
    {
        SceneLoader.LoadGameplay();
    }

    public void OnQuitClicked()
    {
        SceneLoader.QuitGame();
    }

    // --- NAVIGATION SCALABLE ENTRE PANNEAUX ---

    public void ShowMainPanel()
    {
        HideAllSubPanels();

        if (mainPanel != null)
        {
            mainPanel.SetActive(true);
        }

        isSubPanelOpen = false;
    }

    public void OpenSubPanel(GameObject panelToOpen)
    {
        if (panelToOpen == null)
        {
            Debug.LogWarning("[MainMenuUI] Tentative d'ouverture d'un sous-panneau null.");
            return;
        }

        if (mainPanel != null)
        {
            mainPanel.SetActive(false);
        }

        HideAllSubPanels();

        // Si le panneau n'était pas encore référencé dans la liste, on l'ajoute par sécurité
        if (!subPanels.Contains(panelToOpen))
        {
            subPanels.Add(panelToOpen);
        }

        panelToOpen.SetActive(true);
        isSubPanelOpen = true;
    }

    private void HideAllSubPanels()
    {
        foreach (GameObject panel in subPanels)
        {
            if (panel != null)
            {
                panel.SetActive(false);
            }
        }
    }
}