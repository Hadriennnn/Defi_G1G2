using UnityEngine;
using TMPro;

/*
 * RÉSUMÉ : Contrôleur de l'écran de fin de partie (Défaite / future Victoire).
 * IMPORTANT : Ce script doit être placé sur un GameObject TOUJOURS ACTIF (pas directement sur Panel_GameOver),
 * afin qu'il puisse écouter GameEvents.OnGameOver pendant toute la partie.
 */
public class EndScreenUI : MonoBehaviour
{
    [Header("Panneau de Fin")]
    [Tooltip("Le panneau UI (ex: Panel_GameOver) à afficher à la fin de la partie.")]
    [SerializeField] private GameObject endScreenPanel;

    [Header("Textes (TextMeshPro)")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI statsText;

    [Header("Apparence Défaite / Victoire (Scalable)")]
    [SerializeField] private string defeatTitle = "DÉFAITE";
    [SerializeField] private Color defeatColor = new Color(0.9f, 0.25f, 0.25f);

    [SerializeField] private string victoryTitle = "VICTOIRE";
    [SerializeField] private Color victoryColor = new Color(0.25f, 0.85f, 0.4f);

    private int currentWave = 1;

    void Awake()
    {
        if (endScreenPanel == gameObject)
        {
            Debug.LogError("[EndScreenUI] Ne place pas ce script directement sur Panel_GameOver ! Place-le sur un GameObject parent toujours actif (ex: EndScreenManager).");
            return;
        }

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(false);
        }
    }

    void OnEnable()
    {
        GameEvents.OnGameOver += HandleDefeat;
        GameEvents.OnWaveNumberChanged += HandleWaveChanged;
    }

    void OnDisable()
    {
        GameEvents.OnGameOver -= HandleDefeat;
        GameEvents.OnWaveNumberChanged -= HandleWaveChanged;
    }

    private void HandleWaveChanged(int waveNumber)
    {
        currentWave = waveNumber;
    }

    private void HandleDefeat()
    {
        ShowEndScreen(isVictory: false);
    }

    public void ShowEndScreen(bool isVictory)
    {
        // On libère et affiche le curseur par sécurité
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (titleText != null)
        {
            titleText.text = isVictory ? victoryTitle : defeatTitle;
            titleText.color = isVictory ? victoryColor : defeatColor;
        }

        if (statsText != null)
        {
            statsText.text = $"Vague atteinte : {currentWave}";
        }

        if (endScreenPanel != null)
        {
            endScreenPanel.SetActive(true);
        }
    }

    // --- ACTIONS DES BOUTONS DE L'ÉCRAN DE FIN ---

    public void OnReplayClicked()
    {
        SceneLoader.ReloadCurrentScene();
    }

    public void OnMainMenuClicked()
    {
        SceneLoader.LoadMainMenu();
    }

    public void OnQuitClicked()
    {
        SceneLoader.QuitGame();
    }
}