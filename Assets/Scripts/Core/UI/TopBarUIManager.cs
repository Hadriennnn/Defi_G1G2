using UnityEngine;
using TMPro; 

public class TopBarUIManager : MonoBehaviour
{
    [Header("Références Textes (TextMeshPro)")]
    public TextMeshProUGUI waveText;
    public TextMeshProUGUI energyText;
    public TextMeshProUGUI baseHealthText;
    public TextMeshProUGUI goldText;
    public TextMeshProUGUI phaseText; 

    void OnEnable()
    {
        GameEvents.OnWaveNumberChanged += UpdateWaveText; 
        GameEvents.OnBaseHealthChanged += UpdateBaseHealthText;
        GameEvents.OnGoldChanged += UpdateGoldText;
        GameEvents.OnGameStateChanged += UpdatePhaseText; 
    }

    void OnDisable()
    {
        GameEvents.OnWaveNumberChanged -= UpdateWaveText;
        GameEvents.OnBaseHealthChanged -= UpdateBaseHealthText;
        GameEvents.OnGoldChanged -= UpdateGoldText;
        GameEvents.OnGameStateChanged -= UpdatePhaseText; 

        if (EnergyManager.Instance != null)
        {
            EnergyManager.Instance.OnEnergyChanged -= UpdateEnergyText;
        }
    }

    public void Init()
    {
        if (EnergyManager.Instance != null)
        {
            EnergyManager.Instance.OnEnergyChanged += UpdateEnergyText;
        }

        if (BaseManager.Instance != null)
        {
            UpdateBaseHealthText(BaseManager.Instance.CurrentHealth, BaseManager.Instance.MaxHealth);
        }

        if (GoldManager.Instance != null)
        {
            UpdateGoldText(GoldManager.Instance.CurrentGold);
        }

        if (GameManager.Instance != null)
        {
            UpdatePhaseText(GameManager.Instance.CurrentState);
        }

        if (waveText != null) waveText.text = "Vague : 1";
    }

    private void UpdatePhaseText(GameState state)
    {
        if (phaseText != null)
        {
            switch (state)
            {
                case GameState.PreparationPhase:
                    phaseText.text = "Phase de Préparation";
                    break;
                case GameState.ActionPhase:
                    phaseText.text = "Phase d'Action";
                    break;
                case GameState.GameOver:
                    phaseText.text = "Fin de Partie";
                    break;
            }
        }
    }

    private void UpdateWaveText(int waveNumber)
    {
        if (waveText != null) waveText.text = $"Vague : {waveNumber}";
    }

    private void UpdateEnergyText(int currentEnergy, int maxEnergy)
    {
        if (energyText != null) energyText.text = $"Énergie : {currentEnergy} / {maxEnergy}";
    }

    private void UpdateBaseHealthText(int currentHealth, int maxHealth)
    {
        if (baseHealthText != null) baseHealthText.text = $"Base : {currentHealth} / {maxHealth} PV";
    }

    private void UpdateGoldText(int currentGold)
    {
        if (goldText != null) goldText.text = $"Gold : {currentGold}";
    }

    // --- ACTIONS DES BOUTONS DE NAVIGATION EN GAMEPLAY ---

    // À relier si bouton qui renvoie vers l'écran titre
    public void OnReturnToMenuClicked()
    {
        SceneLoader.LoadMainMenu();
    }

    // À relier si bouton qui ferme complètement l'application
    public void OnQuitGameClicked()
    {
        SceneLoader.QuitGame();
    }
}